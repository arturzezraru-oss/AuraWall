using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AuraWall
{
    public class WallpaperHostForm : Form
    {
        public Screen TargetScreen { get; private set; }
        public int MonitorIndex { get; private set; }
        public WallpaperItem CurrentWallpaper { get; private set; }

        private WebView2 _webView;
        private bool _isReady;
        private bool _isPaused;
        private bool _isMuted;
        private int _fpsLimit = 60;
        private ClockSettings _clockSettings;
        private string _transitionStyle = "cinematic";
        private string _transitionScriptId;
        private int _loadSeq;
        private int _crashCount;
        private DateTime _lastCrashUtc = DateTime.MinValue;
        private bool _sendingAudio;
        private bool _sendingMouse;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private bool IsWebViewUsable
        {
            get { return _isReady && !IsDisposed && _webView != null && !_webView.IsDisposed && _webView.CoreWebView2 != null; }
        }

        public WallpaperHostForm(Screen screen, int monitorIndex)
        {
            TargetScreen = screen;
            MonitorIndex = monitorIndex;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(5, 8, 17);
            Bounds = screen.Bounds;

            _webView = new WebView2();
            ((ISupportInitialize)_webView).BeginInit();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = Color.FromArgb(5, 8, 17);
            Controls.Add(_webView);
            ((ISupportInitialize)_webView).EndInit();
        }

        public async void InitializeAsync(CoreWebView2Environment env, WallpaperItem initialWallpaper, bool paused, bool muted, int fpsLimit, ClockSettings clock, string transitionStyle)
        {
            _isPaused = paused;
            _isMuted = muted;
            _fpsLimit = fpsLimit;
            _clockSettings = clock;
            _transitionStyle = string.IsNullOrWhiteSpace(transitionStyle) ? "cinematic" : transitionStyle;
            CurrentWallpaper = initialWallpaper;

            try
            {
                // Attach to Progman/WorkerW BEFORE WebView2 creates its DirectComposition visual tree
                string attachMode = Win32Desktop.AttachToDesktop(this.Handle, TargetScreen.Bounds);
                Program.LogError("Monitor " + MonitorIndex + " attached via " + attachMode + " bounds=" + TargetScreen.Bounds);

                Exception lastErr = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    if (IsDisposed || _webView.IsDisposed) return;
                    bool failed = false;
                    try
                    {
                        await _webView.EnsureCoreWebView2Async(env);
                        lastErr = null;
                        break;
                    }
                    catch (Exception initEx)
                    {
                        lastErr = initEx;
                        failed = true;
                    }
                    if (failed)
                    {
                        if (IsDisposed || _webView.IsDisposed) return;
                        await System.Threading.Tasks.Task.Delay(260);
                    }
                }
                if (lastErr != null) throw lastErr;
                if (IsDisposed || _webView.IsDisposed || _webView.CoreWebView2 == null) return;

                _webView.Bounds = new Rectangle(0, 0, TargetScreen.Bounds.Width, TargetScreen.Bounds.Height);
                _webView.Visible = true;

                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                _webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

                await RegisterTransitionScriptAsync(_transitionStyle);

                _webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
                _webView.CoreWebView2.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs args)
                {
                    Program.LogError("WallpaperHostForm ProcessFailed: " + args.ProcessFailedKind);
                    if (!IsWebViewUsable) return;
                    DateTime now = DateTime.UtcNow;
                    if ((now - _lastCrashUtc).TotalSeconds > 25) _crashCount = 0;
                    _lastCrashUtc = now;
                    _crashCount++;

                    if (_crashCount <= 3 && CurrentWallpaper != null)
                    {
                        BeginInvoke(new Action(delegate { LoadWallpaper(CurrentWallpaper); }));
                    }
                    else
                    {
                        Program.LogError("WallpaperHostForm crash-loop guard triggered; switching to safe fallback.");
                        BeginInvoke(new Action(delegate
                        {
                            try
                            {
                                _webView.CoreWebView2.NavigateToString(
                                    "<html><body style='margin:0;background:radial-gradient(circle at 30% 30%,#0c1b33,#03050c);color:#38bdf8;font-family:Segoe UI;display:flex;align-items:flex-end;justify-content:flex-end;padding:28px;font-size:13px;opacity:0.75;'>AuraWall Safe Mode — рендер восстановлен после сбоя обоев</body></html>");
                            }
                            catch { }
                        }));
                    }
                };
                _isReady = true;

                if (CurrentWallpaper != null)
                {
                    LoadWallpaper(CurrentWallpaper);
                }
            }
            catch (Exception ex)
            {
                Program.LogError("WallpaperHostForm.InitializeAsync: " + ex);
            }
        }

        private async void CoreWebView2_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!_isReady || CurrentWallpaper == null) return;
            try
            {
                await _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraUpdateParams){ window.__auraUpdateParams(" + _json.Serialize(CurrentWallpaper.Params) + "); }" +
                    "if(window.__auraState){ window.__auraState(" + _json.Serialize(new { paused = _isPaused, muted = _isMuted, fpsLimit = _fpsLimit }) + "); }" +
                    (_clockSettings != null ? "if(window.__auraUpdateClock){ window.__auraUpdateClock(" + _json.Serialize(_clockSettings) + "); }" : "")
                );
            }
            catch (Exception ex)
            {
                Program.LogError("WallpaperHostForm.NavigationCompleted: " + ex);
            }
        }

        public async void SetTransitionStyle(string style)
        {
            _transitionStyle = string.IsNullOrWhiteSpace(style) ? "cinematic" : style;
            if (!IsWebViewUsable) return;
            try
            {
                await RegisterTransitionScriptAsync(_transitionStyle);
            }
            catch { }
        }

        private async System.Threading.Tasks.Task RegisterTransitionScriptAsync(string style)
        {
            if (_webView == null || _webView.IsDisposed || _webView.CoreWebView2 == null) return;
            try
            {
                if (!string.IsNullOrEmpty(_transitionScriptId))
                {
                    _webView.CoreWebView2.RemoveScriptToExecuteOnDocumentCreated(_transitionScriptId);
                    _transitionScriptId = null;
                }
                string script = BuildTransitionScript(style);
                _transitionScriptId = await _webView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(script);
            }
            catch (Exception ex)
            {
                Program.LogError("RegisterTransitionScriptAsync: " + ex);
            }
        }

        private static string BuildTransitionScript(string style)
        {
            string s = string.IsNullOrWhiteSpace(style) ? "cinematic" : style.Trim().ToLowerInvariant();
            if (s == "none")
            {
                return "window.__auraExitTransition = function(){};";
            }

            // GPU-only entrance & exit transition injected before first frame of ANY wallpaper (video, image, WebGL, scene, URL)
            return
                "(function(){" +
                "var MODE='" + s + "';" +
                "window.__auraExitTransition=function(){" +
                "  try{" +
                "    var ov=document.getElementById('__auraTransExit');" +
                "    if(!ov){" +
                "      ov=document.createElement('div');" +
                "      ov.id='__auraTransExit';" +
                "      ov.style.cssText='position:fixed;inset:0;z-index:2147483647;background:#03050c;opacity:0;pointer-events:none;transition:opacity 180ms cubic-bezier(0.4,0,1,1);will-change:opacity;';" +
                "      (document.body||document.documentElement).appendChild(ov);" +
                "      ov.offsetHeight;" +
                "    }" +
                "    ov.style.opacity='1';" +
                "  }catch(e){}" +
                "};" +
                "var st=document.createElement('style');" +
                "st.id='__auraTransStyle';" +
                "st.textContent=" +
                "'html{background:#03050c !important;overflow:hidden !important;}'+" +
                "'@keyframes __awFadeIn{0%{opacity:0;transform:scale(1.03);}100%{opacity:1;transform:scale(1);}}'+" +
                "'@keyframes __awCinIn{0%{opacity:0;transform:scale(1.055);filter:blur(14px) brightness(0.65);}65%{filter:blur(2px) brightness(1.04);}100%{opacity:1;transform:scale(1);filter:blur(0px) brightness(1);}}'+" +
                "'@keyframes __awIrisIn{0%{opacity:0.25;clip-path:circle(0% at 50% 50%);transform:scale(1.05);}100%{opacity:1;clip-path:circle(150% at 50% 50%);transform:scale(1);}}'+" +
                "'@keyframes __awSweepIn{0%{opacity:0.2;clip-path:inset(0 100% 0 0);transform:scale(1.02);}100%{opacity:1;clip-path:inset(0 0 0 0);transform:scale(1);}}'+" +
                "'@keyframes __awLightBeam{0%{transform:translate3d(-130%,0,0) skewX(-20deg);opacity:0;}18%{opacity:0.85;}82%{opacity:0.55;}100%{transform:translate3d(230%,0,0) skewX(-20deg);opacity:0;}}'+" +
                "'@keyframes __awIrisRing{0%{transform:translate(-50%,-50%) scale(0.05);opacity:0.95;}100%{transform:translate(-50%,-50%) scale(2.4);opacity:0;}}'+" +
                "'@keyframes __awVeilOut{0%{opacity:1;}100%{opacity:0;}}';" +
                "document.documentElement.appendChild(st);" +
                "var veil=document.createElement('div');" +
                "veil.id='__auraTransVeil';" +
                "veil.style.cssText='position:fixed;inset:0;z-index:2147483646;background:#03050c;pointer-events:none;will-change:opacity;';" +
                "document.documentElement.appendChild(veil);" +
                "var revealed=false;" +
                "function runReveal(){" +
                "  if(revealed)return; revealed=true;" +
                "  var body=document.body;" +
                "  if(body){" +
                "    body.style.willChange='transform,opacity,filter';" +
                "    if(MODE==='cinematic') body.style.animation='__awCinIn 860ms cubic-bezier(0.16,1,0.3,1) both';" +
                "    else if(MODE==='iris') body.style.animation='__awIrisIn 840ms cubic-bezier(0.16,1,0.3,1) both';" +
                "    else if(MODE==='sweep') body.style.animation='__awSweepIn 780ms cubic-bezier(0.16,1,0.3,1) both';" +
                "    else body.style.animation='__awFadeIn 680ms cubic-bezier(0.16,1,0.3,1) both';" +
                "  }" +
                "  veil.style.animation='__awVeilOut 380ms cubic-bezier(0.16,1,0.3,1) both';" +
                "  var fx=null;" +
                "  if(MODE==='cinematic' || MODE==='sweep'){" +
                "    fx=document.createElement('div');" +
                "    fx.style.cssText='position:fixed;top:-15%;bottom:-15%;left:0;width:36%;z-index:2147483647;pointer-events:none;background:linear-gradient(90deg,transparent,rgba(56,189,248,0.28),rgba(224,242,254,0.48),rgba(56,189,248,0.18),transparent);filter:blur(10px);will-change:transform,opacity;animation:__awLightBeam 880ms cubic-bezier(0.16,1,0.3,1) both;';" +
                "    document.documentElement.appendChild(fx);" +
                "  } else if(MODE==='iris'){" +
                "    fx=document.createElement('div');" +
                "    fx.style.cssText='position:fixed;left:50%;top:50%;width:90vmax;height:90vmax;border-radius:50%;z-index:2147483647;pointer-events:none;border:2px solid rgba(56,189,248,0.75);box-shadow:0 0 60px rgba(56,189,248,0.45),inset 0 0 40px rgba(224,242,254,0.28);will-change:transform,opacity;animation:__awIrisRing 820ms cubic-bezier(0.16,1,0.3,1) both;';" +
                "    document.documentElement.appendChild(fx);" +
                "  }" +
                "  setTimeout(function(){" +
                "    try{ if(veil&&veil.parentNode) veil.parentNode.removeChild(veil); }catch(e){}" +
                "    try{ if(fx&&fx.parentNode) fx.parentNode.removeChild(fx); }catch(e){}" +
                "    try{ if(body){ body.style.animation=''; body.style.willChange=''; } }catch(e){}" +
                "    try{ if(st&&st.parentNode) st.parentNode.removeChild(st); }catch(e){}" +
                "  }, 940);" +
                "}" +
                "function waitReady(){" +
                "  var vid=document.querySelector('video');" +
                "  if(vid && vid.readyState < 2){" +
                "    var done=function(){ vid.removeEventListener('loadeddata',done); vid.removeEventListener('playing',done); requestAnimationFrame(runReveal); };" +
                "    vid.addEventListener('loadeddata',done);" +
                "    vid.addEventListener('playing',done);" +
                "    setTimeout(done, 360);" +
                "  } else {" +
                "    requestAnimationFrame(runReveal);" +
                "  }" +
                "}" +
                "if(document.readyState==='loading') document.addEventListener('DOMContentLoaded', waitReady);" +
                "else waitReady();" +
                "setTimeout(runReveal, 520);" +
                "})();";
        }

        public async void LoadWallpaper(WallpaperItem item)
        {
            CurrentWallpaper = item;
            if (!IsWebViewUsable || item == null) return;

            int seq = ++_loadSeq;
            try
            {
                if (_transitionStyle != "none")
                {
                    try { var _t1 = _webView.CoreWebView2.ExecuteScriptAsync("if(window.__auraExitTransition) window.__auraExitTransition();"); } catch { }
                    await System.Threading.Tasks.Task.Delay(150);
                    if (seq != _loadSeq || !IsWebViewUsable) return;
                }

                try { var _t2 = _webView.CoreWebView2.ExecuteScriptAsync("if(window.__auraDispose) window.__auraDispose();"); } catch { }

                if (item.Type == "url")
                {
                    _webView.CoreWebView2.Navigate(item.EntryPath);
                }
                else if (item.Type == "video" || item.Type == "image")
                {
                    if (File.Exists(item.EntryPath))
                    {
                        string mediaDir = Path.GetDirectoryName(item.EntryPath);
                        string fileName = Path.GetFileName(item.EntryPath);
                        string mediaUri;
                        if (!string.IsNullOrEmpty(mediaDir) && Directory.Exists(mediaDir))
                        {
                            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                                "aurawall.media",
                                mediaDir,
                                CoreWebView2HostResourceAccessKind.Allow);
                            mediaUri = "https://aurawall.media/" + Uri.EscapeDataString(fileName);
                        }
                        else
                        {
                            mediaUri = new Uri(item.EntryPath).AbsoluteUri;
                        }
                        string html = PresetGenerator.GenerateMediaWrapperHtml(mediaUri, item.Type == "video");
                        _webView.CoreWebView2.NavigateToString(html);
                    }
                    else
                    {
                        _webView.CoreWebView2.NavigateToString(
                            "<html><body style='margin:0;background:radial-gradient(circle at 30% 30%,#0b192c,#050811);color:#64748b;font-family:Segoe UI;display:flex;align-items:flex-end;justify-content:flex-end;padding:24px;'>Файл обоев не найден (Safe Fallback)</body></html>");
                    }
                }
                else if (!string.IsNullOrEmpty(item.EntryPath) && File.Exists(item.EntryPath))
                {
                    // Serve built-in presets & scenes via Virtual Host HTTPS (avoids WebView2 NavigateToString -> file:/// navigation blocks!)
                    string sceneDir = Path.GetDirectoryName(item.EntryPath);
                    string sceneFile = Path.GetFileName(item.EntryPath);
                    if (!string.IsNullOrEmpty(sceneDir) && Directory.Exists(sceneDir))
                    {
                        _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                            "aurawall.scene",
                            sceneDir,
                            CoreWebView2HostResourceAccessKind.Allow);
                        _webView.CoreWebView2.Navigate("https://aurawall.scene/" + Uri.EscapeDataString(sceneFile) + "?t=" + DateTime.UtcNow.Ticks);
                    }
                    else
                    {
                        _webView.CoreWebView2.NavigateToString(File.ReadAllText(item.EntryPath, Encoding.UTF8));
                    }
                }
                else
                {
                    Program.LogError("LoadWallpaper: EntryPath missing for " + item.Id + " (" + item.EntryPath + ")");
                }
            }
            catch (Exception ex)
            {
                Program.LogError("WallpaperHostForm.LoadWallpaper: " + ex);
            }
        }

        public void UpdateClock(ClockSettings clock)
        {
            _clockSettings = clock;
            if (!IsWebViewUsable || clock == null) return;
            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraUpdateClock) window.__auraUpdateClock(" + _json.Serialize(clock) + ");");
            }
            catch { }
        }

        public void UpdateParams(Dictionary<string, object> p)
        {
            if (!IsWebViewUsable || p == null) return;
            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraUpdateParams) window.__auraUpdateParams(" + _json.Serialize(p) + ");");
            }
            catch { }
        }

        public void UpdateState(bool paused, bool muted, int fpsLimit)
        {
            _isPaused = paused;
            _isMuted = muted;
            _fpsLimit = fpsLimit;
            if (!IsWebViewUsable) return;
            try
            {
                _webView.CoreWebView2.IsMuted = muted;
                _webView.CoreWebView2.MemoryUsageTargetLevel = paused
                    ? CoreWebView2MemoryUsageTargetLevel.Low
                    : CoreWebView2MemoryUsageTargetLevel.Normal;
                _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraState) window.__auraState(" + _json.Serialize(new { paused = paused, muted = muted, fpsLimit = fpsLimit }) + ");");
            }
            catch { }
        }

        public void PushSysStats(string statsJson)
        {
            if (!IsWebViewUsable || _isPaused) return;
            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraSysStats) window.__auraSysStats(" + statsJson + ");");
            }
            catch { }
        }

        public void PushMediaAndWeather(string json)
        {
            if (!IsWebViewUsable || _isPaused) return;
            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraMediaWeather) window.__auraMediaWeather(" + json + ");");
            }
            catch { }
        }

        public async void PushAudio(string audioJson)
        {
            if (!IsWebViewUsable || _isPaused || _sendingAudio) return;
            _sendingAudio = true;
            try
            {
                await _webView.CoreWebView2.ExecuteScriptAsync(
                    "if(window.__auraAudioData) window.__auraAudioData(" + audioJson + ");");
            }
            catch { }
            finally { _sendingAudio = false; }
        }

        public async void PushMouse(double nx, double ny, bool down)
        {
            if (!IsWebViewUsable || _isPaused || _sendingMouse) return;
            _sendingMouse = true;
            try
            {
                await _webView.CoreWebView2.ExecuteScriptAsync(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "if(window.__auraMouse) window.__auraMouse({0:F4},{1:F4},{2});",
                        nx, ny, down ? "true" : "false"));
            }
            catch { }
            finally { _sendingMouse = false; }
        }

        public async System.Threading.Tasks.Task<string> CaptureSnapshotAsync()
        {
            if (!IsWebViewUsable) return null;
            try
            {
                string picDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "AuraWall");
                if (!Directory.Exists(picDir)) Directory.CreateDirectory(picDir);
                string outFile = Path.Combine(picDir, "AuraWall_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                using (FileStream fs = File.Create(outFile))
                {
                    await _webView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
                }
                return outFile;
            }
            catch { return null; }
        }

        public bool IsAttachedHealthy()
        {
            return !IsDisposed && IsHandleCreated && Win32Desktop.IsDesktopAttachmentHealthy(this.Handle);
        }

        public void Reattach()
        {
            if (!IsDisposed)
            {
                Win32Desktop.AttachToDesktop(this.Handle, TargetScreen.Bounds);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isReady = false;
            try
            {
                if (_webView != null && !_webView.IsDisposed)
                {
                    if (_webView.CoreWebView2 != null)
                        _webView.CoreWebView2.ExecuteScriptAsync("if(window.__auraDispose) window.__auraDispose();");
                    _webView.Dispose();
                }
            }
            catch { }
            base.OnFormClosing(e);
        }
    }
}
