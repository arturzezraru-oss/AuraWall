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

        public async void InitializeAsync(CoreWebView2Environment env, WallpaperItem initialWallpaper, bool paused, bool muted, int fpsLimit, ClockSettings clock)
        {
            _isPaused = paused;
            _isMuted = muted;
            _fpsLimit = fpsLimit;
            _clockSettings = clock;
            CurrentWallpaper = initialWallpaper;

            try
            {
                // Attach to Progman/WorkerW BEFORE WebView2 creates its DirectComposition visual tree
                string attachMode = Win32Desktop.AttachToDesktop(this.Handle, TargetScreen.Bounds);
                Program.LogError("Monitor " + MonitorIndex + " attached via " + attachMode + " bounds=" + TargetScreen.Bounds);

                await _webView.EnsureCoreWebView2Async(env);
                if (IsDisposed || _webView.IsDisposed || _webView.CoreWebView2 == null) return;

                _webView.Bounds = new Rectangle(0, 0, TargetScreen.Bounds.Width, TargetScreen.Bounds.Height);
                _webView.Visible = true;

                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                _webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

                _webView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
                _webView.CoreWebView2.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs args)
                {
                    Program.LogError("WallpaperHostForm ProcessFailed: " + args.ProcessFailedKind);
                    if (IsWebViewUsable && CurrentWallpaper != null)
                    {
                        BeginInvoke(new Action(delegate { LoadWallpaper(CurrentWallpaper); }));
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

        public void LoadWallpaper(WallpaperItem item)
        {
            CurrentWallpaper = item;
            if (!IsWebViewUsable || item == null) return;

            try
            {
                _webView.CoreWebView2.ExecuteScriptAsync("if(window.__auraDispose) window.__auraDispose();");

                if (item.Type == "url")
                {
                    _webView.CoreWebView2.Navigate(item.EntryPath);
                }
                else if (item.Type == "video" || item.Type == "image")
                {
                    if (File.Exists(item.EntryPath))
                    {
                        string mediaUri = new Uri(item.EntryPath).AbsoluteUri;
                        string html = PresetGenerator.GenerateMediaWrapperHtml(mediaUri, item.Type == "video");
                        string cacheFile = Path.Combine(ConfigStore.DataDir, "media_host_" + MonitorIndex + ".html");
                        File.WriteAllText(cacheFile, html, Encoding.UTF8);
                        _webView.CoreWebView2.Navigate(new Uri(cacheFile).AbsoluteUri + "?t=" + DateTime.UtcNow.Ticks);
                    }
                    else
                    {
                        _webView.CoreWebView2.NavigateToString(
                            "<html><body style='margin:0;background:radial-gradient(circle at 30% 30%,#0b192c,#050811);color:#64748b;font-family:Segoe UI;display:flex;align-items:flex-end;justify-content:flex-end;padding:24px;'>Файл обоев не найден (Safe Fallback)</body></html>");
                    }
                }
                else if (!string.IsNullOrEmpty(item.EntryPath) && File.Exists(item.EntryPath))
                {
                    _webView.CoreWebView2.Navigate(new Uri(item.EntryPath).AbsoluteUri + "?t=" + DateTime.UtcNow.Ticks);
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
