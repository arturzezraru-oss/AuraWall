using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AuraWall
{
    public class MainForm : Form
    {
        private readonly WallpaperEngine _engine;
        private readonly EngineManager _engineMgr;
        private readonly ConverterService _converter;
        private readonly LocalAiToolsService _localAi;
        private readonly CursorManagerService _cursorMgr;
        private RadialMenuForm _radialMenu;
        private WebView2 _webView;
        private BootOverlayControl _bootOverlay;
        private WebCatalogForm _catalogForm;
        private CoreWebView2Environment _uiEnv;
        private bool _uiReady;
        private string _activeUiTab = "library";
        private bool _uiHibernated;
        private bool _allowExit;
        private bool _initStarted;
        private bool _userRequestedShow;
        private bool _lastUiHidden;
        private int _telemetryBusy;
        private int _pushStateSeq;
        private uint _wakeMsg;
        private uint _radialIpcMsg;
        private Timer _watchdogTimer;
        private Timer _telemetryTimer;
        private Timer _hibernateTimer;
        private Action _onThemeChanged;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly object _metaCacheLock = new object();
        private readonly Dictionary<string, CachedFileMeta> _fileMetaCache = new Dictionary<string, CachedFileMeta>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _thumbExtractQueued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly string ThumbCacheDir = Path.Combine(ConfigStore.DataDir, "thumb_cache");
        public bool StartMinimizedOnLaunch { get; set; }

        private sealed class CachedFileMeta
        {
            public string SizeLabel;
            public string PreviewUrl;
            public DateTime CachedUtc;
        }

        public MainForm(WallpaperEngine engine)
        {
            _engine = engine;
            _engineMgr = new EngineManager();
            _converter = new ConverterService(_engineMgr);
            _localAi = new LocalAiToolsService(_engineMgr);
            _cursorMgr = new CursorManagerService();
            _localAi.OnProgress += delegate(string key, int pct, string detail)
            {
                if (!IsDisposed && IsHandleCreated)
                    try { BeginInvoke((Action)delegate { SendToUi(new { type = "localAiProgress", key = key, pct = pct, detail = detail }); }); } catch { }
            };
            _engineMgr.OnEnginesChanged += delegate(List<EngineStatusInfo> list)
            {
                if (!IsDisposed && IsHandleCreated)
                    try { BeginInvoke((Action)delegate { SendToUi(new { type = "converterEngines", engines = list, totalFormats = ConversionGraph.TotalKnownFormats }); }); } catch { }
            };
            _converter.OnQueueChanged += delegate(List<ConvertJobItem> jobs)
            {
                if (!IsDisposed && IsHandleCreated)
                    try { BeginInvoke((Action)delegate { SendToUi(new { type = "converterQueue", jobs = jobs }); }); } catch { }
            };
            _radialMenu = new RadialMenuForm(_converter, delegate(List<string> rFiles)
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke((Action)delegate
                        {
                            _engine.RequestShowMainWindow();
                            SendToUi(new { type = "switchTab", tab = "converter" });
                            if (rFiles != null && rFiles.Count > 0) PushConverterInspection(rFiles);
                        });
                    }
                    catch { }
                }
            });
            DesktopShellService.GlobalIsRadialMenuOpen = delegate { return _radialMenu != null && _radialMenu.IsRadialVisible; };
            DesktopShellService.GlobalFlipRadialConverter = delegate
            {
                if (!IsDisposed && IsHandleCreated && _radialMenu != null)
                    try { BeginInvoke((Action)delegate { _radialMenu.TriggerFlipFromHook(); }); } catch { }
            };
            DesktopShellService.GlobalOpenRadialConverter = delegate(bool duringDrag)
            {
                if (!IsDisposed && IsHandleCreated)
                    try { BeginInvoke((Action)delegate { OpenRadialConverterNearCursor(null, duringDrag); }); } catch { }
            };
            Text = "AuraWall — Live Wallpaper Studio";
            FormBorderStyle = FormBorderStyle.Sizable;
            ControlBox = true;
            Size = new Size(1280, 820);
            MinimumSize = new Size(980, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(5, 8, 17);
            AllowDrop = true;

            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _webView = new WebView2();
            ((ISupportInitialize)_webView).BeginInit();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = Color.FromArgb(5, 8, 17);
            Controls.Add(_webView);
            ((ISupportInitialize)_webView).EndInit();

            // Instant 0ms native GDI+ loading animation while WebView2 initializes
            _bootOverlay = new BootOverlayControl();
            _bootOverlay.Dock = DockStyle.Fill;
            Controls.Add(_bootOverlay);
            _bootOverlay.BringToFront();

            _engine.OnStateChanged += delegate { PushFullState(); };
            _engine.OnExitRequested += delegate { ForceExit(); };
            _onThemeChanged = delegate
            {
                if (IsDisposed || !_uiReady) return;
                try
                {
                    if (InvokeRequired)
                        BeginInvoke(new Action(PushThemeToUi));
                    else
                        PushThemeToUi();
                }
                catch { }
            };
            AuraTheme.ThemeChanged += _onThemeChanged;
            _engine.EnsureTray();

            this.HandleCreated += delegate
            {
                Win32Desktop.EnableDarkTitleBar(this.Handle);
                Win32Desktop.EnableRoundedCorners(this.Handle);
                _wakeMsg = Win32Desktop.RegisterWindowMessage("AuraWall_ShowMainWindow_V1");
            _radialIpcMsg = Win32Desktop.RegisterWindowMessage("AuraWall_OpenRadial_V1");
                SyncGlobalHotkeys();
            };
            this.Load += MainForm_Shown;
            this.Shown += MainForm_Shown;
            this.FormClosing += MainForm_FormClosing;
            this.VisibleChanged += MainForm_VisibilityOrResize;
            this.Resize += MainForm_VisibilityOrResize;
            this.DragEnter += MainForm_DragEnter;
            this.DragDrop += MainForm_DragDrop;
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    if (_activeUiTab == "converter")
                    {
                        PushConverterInspection(new List<string>(files));
                        return;
                    }
                    WallpaperItem last = null;
                    foreach (string f in files)
                    {
                        last = _engine.ImportLocalFile(f);
                    }
                    if (last != null) _engine.ApplyWallpaper(last.Id, -1);
                }
            }
            catch { }
        }

        private void MainForm_VisibilityOrResize(object sender, EventArgs e)
        {
            bool hidden = !this.Visible || this.WindowState == FormWindowState.Minimized;
            if (!this.Visible && _uiReady && !_uiHibernated && _hibernateTimer != null)
            {
                _hibernateTimer.Stop();
                _hibernateTimer.Start();
            }
            else if (this.Visible && _hibernateTimer != null)
            {
                _hibernateTimer.Stop();
            }

            // Pause telemetry timer completely while Studio window is hidden/minimized
            if (_telemetryTimer != null)
            {
                if (hidden && _telemetryTimer.Enabled) _telemetryTimer.Stop();
                else if (!hidden && !_telemetryTimer.Enabled) _telemetryTimer.Start();
            }

            // Skip redundant COM/IPC calls on every pixel during window border resize
            if (hidden == _lastUiHidden) return;
            _lastUiHidden = hidden;

            if (!_uiReady) return;
            try
            {
                if (_webView != null && !_webView.IsDisposed && _webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.MemoryUsageTargetLevel = hidden
                        ? CoreWebView2MemoryUsageTargetLevel.Low
                        : CoreWebView2MemoryUsageTargetLevel.Normal;
                    if (hidden)
                    {
                        var _ = _webView.CoreWebView2.TrySuspendAsync();
                    }
                    else
                    {
                        _webView.CoreWebView2.Resume();
                    }
                }
            }
            catch { }
            if (hidden)
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { Win32Desktop.TrimMemory(); });
            }
            SendToUi(new { type = "uiVisibility", hidden = hidden });
            if (!hidden) PushThemeToUi();
        }

        private void PushThemeToUi()
        {
            if (!_uiReady || IsDisposed || _webView == null || _webView.IsDisposed) return;
            try
            {
                string uiTheme = (_engine != null && _engine.State != null && _engine.State.Settings != null)
                    ? _engine.State.Settings.UiTheme : AuraTheme.Current.Key;
                string dockAccent = (_engine != null && _engine.State != null && _engine.State.Settings != null &&
                    _engine.State.Settings.DesktopShell != null && _engine.State.Settings.DesktopShell.Dock != null)
                    ? _engine.State.Settings.DesktopShell.Dock.AccentColor : AuraTheme.Current.PrimaryHex;
                SendToUi(new
                {
                    type = "themeChanged",
                    uiTheme = uiTheme,
                    dockAccent = dockAccent,
                    theme = AuraTheme.BuildWebPayload()
                });
            }
            catch { }
        }

        public void BeginBackgroundInit()
        {
            if (!_initStarted && !IsDisposed)
            {
                MainForm_Shown(this, EventArgs.Empty);
            }
        }

        private async void MainForm_Shown(object sender, EventArgs e)
        {
            Win32Desktop.EnableDarkTitleBar(this.Handle);
            if (_initStarted) return;
            _initStarted = true;

            if (StartMinimizedOnLaunch && !_userRequestedShow)
            {
                Hide();
            }

            try
            {
                SetBootStatus("Инициализация среды...", 0.35f);
                // Run heavy disk config + preset check in parallel on background thread while WebView2 boots
                System.Threading.Tasks.Task dataTask = _engine.InitializeDataAsync();

                // Dedicated UI WebView2 profile so it NEVER deadlocks with desktop wallpaper hosts
                string uiUdf = Path.Combine(ConfigStore.DataDir, "WebView2_UI");
                if (!Directory.Exists(uiUdf)) Directory.CreateDirectory(uiUdf);

                CoreWebView2EnvironmentOptions opts = new CoreWebView2EnvironmentOptions(
                    "--allow-file-access-from-files --enable-gpu-rasterization --js-flags=--max-old-space-size=128 --renderer-process-limit=1 --disable-background-networking --disable-component-update --disable-extensions --disable-sync");
                _uiEnv = await CoreWebView2Environment.CreateAsync(null, uiUdf, opts);
                SetBootStatus("Запуск графического ядра...", 0.72f);
                await _webView.EnsureCoreWebView2Async(_uiEnv);

                _hibernateTimer = new Timer { Interval = 8000 };
                _hibernateTimer.Tick += delegate
                {
                    _hibernateTimer.Stop();
                    if (!this.Visible && _uiReady && !_uiHibernated && !_allowExit)
                    {
                        HibernateUiWebView();
                    }
                };

                CoreWebView2Settings uiSettings = _webView.CoreWebView2.Settings;
                uiSettings.AreDefaultContextMenusEnabled = false;
                uiSettings.IsStatusBarEnabled = false;
                uiSettings.IsZoomControlEnabled = false;
                uiSettings.AreBrowserAcceleratorKeysEnabled = false;
                uiSettings.IsGeneralAutofillEnabled = false;
                uiSettings.IsPasswordAutosaveEnabled = false;
                uiSettings.IsPinchZoomEnabled = false;
                uiSettings.IsSwipeNavigationEnabled = false;

                string uiDir = ResolveUiDirectory();
                string indexPath = Path.Combine(uiDir, "index.html");

                _webView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
                _webView.CoreWebView2.ProcessFailed += delegate(object s, CoreWebView2ProcessFailedEventArgs args)
                {
                    Program.LogError("MainForm WebView2 ProcessFailed: " + args.ProcessFailedKind);
                    try { BeginInvoke(new Action(delegate { LoadInlineFallbackUi(); })); } catch { }
                };
                _webView.CoreWebView2.NavigationCompleted += async delegate(object s, CoreWebView2NavigationCompletedEventArgs args)
                {
                    if (args.IsSuccess)
                    {
                        _uiReady = true;
                        if (_watchdogTimer != null) _watchdogTimer.Stop();
                        SetBootStatus("Готово", 1.0f);
                        DismissBootOverlay();
                        await dataTask;
                        SyncGlobalHotkeys();
                        if (StartMinimizedOnLaunch && !_userRequestedShow) Hide();
                        PushFullState();
                    }
                    else
                    {
                        LoadInlineFallbackUi();
                    }
                };

                // Watchdog: if file:/// doesn't complete within 2.5s, load inline HTML directly
                _watchdogTimer = new Timer { Interval = 2500 };
                _watchdogTimer.Tick += delegate
                {
                    _watchdogTimer.Stop();
                    if (!_uiReady && _webView.CoreWebView2 != null)
                    {
                        LoadInlineFallbackUi();
                    }
                };
                _watchdogTimer.Start();

                if (File.Exists(indexPath))
                {
                    _webView.CoreWebView2.Navigate(new Uri(indexPath).AbsoluteUri);
                }
                else
                {
                    LoadInlineFallbackUi();
                }

                // Defer desktop WebView2 hosts until background data + UI boot reveal finish
                await dataTask;
                await System.Threading.Tasks.Task.Delay(100);
                if (!IsDisposed)
                {
                    await _engine.InitEnvironmentAsync();
                    _engine.StartHostsAndTimers();

                    _telemetryTimer = new Timer { Interval = 1000 };
                    _telemetryTimer.Tick += delegate
                    {
                        if (!_uiReady || IsDisposed || !Visible || WindowState == FormWindowState.Minimized) return;
                        if (System.Threading.Interlocked.CompareExchange(ref _telemetryBusy, 1, 0) != 0) return;

                        string cachedTrack = _engine.CurrentTrack ?? "";
                        string cachedSource = _engine.CurrentTrackSource ?? "";
                        bool needTrackScan = string.IsNullOrEmpty(cachedTrack) &&
                            (_engine.State.Settings.Clock == null || !_engine.State.Settings.Clock.NowPlayingEnabled);
                        float peak = _engine.GetAudioPeak();

                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                long mb = 0;
                                using (System.Diagnostics.Process proc = System.Diagnostics.Process.GetCurrentProcess())
                                {
                                    mb = proc.WorkingSet64 / 1048576L;
                                }
                                string npT = cachedTrack;
                                string npS = cachedSource;
                                if (needTrackScan)
                                {
                                    Win32Desktop.GetNowPlayingTrack(out npT, out npS);
                                }
                                if (!IsDisposed && IsHandleCreated && _uiReady && Visible)
                                {
                                    BeginInvoke(new Action(delegate
                                    {
                                        SendToUi(new { type = "telemetry", ramMb = mb, audioPeak = peak, track = npT, trackSource = npS });
                                    }));
                                }
                            }
                            catch { }
                            finally
                            {
                                System.Threading.Interlocked.Exchange(ref _telemetryBusy, 0);
                            }
                        });
                    };
                    if (Visible && WindowState != FormWindowState.Minimized)
                    {
                        _telemetryTimer.Start();
                    }

                    // Silent background check for GitHub Releases updates (auto-updates if enabled!)
                    RunStartupAutoUpdateCheckAsync();
                }
            }
            catch (Exception ex)
            {
                Program.LogError("MainForm_Shown: " + ex);
                MessageBox.Show("WebView2 UI error: " + ex.Message, "AuraWall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ResolveUiDirectory()
        {
            string localUi = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
            if (Directory.Exists(localUi) && File.Exists(Path.Combine(localUi, "index.html")))
                return localUi;

            string parentUi = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\ui"));
            if (Directory.Exists(parentUi) && File.Exists(Path.Combine(parentUi, "index.html")))
                return parentUi;

            string appDataUi = Path.Combine(ConfigStore.DataDir, "ui");
            if (!Directory.Exists(appDataUi)) Directory.CreateDirectory(appDataUi);
            ExtractUiResource("ui.index.html", Path.Combine(appDataUi, "index.html"));
            ExtractUiResource("ui.styles.css", Path.Combine(appDataUi, "styles.css"));
            ExtractUiResource("ui.i18n_extra.js", Path.Combine(appDataUi, "i18n_extra.js"));
            ExtractUiResource("ui.app.js", Path.Combine(appDataUi, "app.js"));
            return appDataUi;
        }

        private void LoadInlineFallbackUi()
        {
            try
            {
                string html = ReadEmbeddedText("ui.index.html");
                string css = ReadEmbeddedText("ui.styles.css");
                string i18nExtra = ReadEmbeddedText("ui.i18n_extra.js");
                string js = ReadEmbeddedText("ui.app.js");
                if (string.IsNullOrEmpty(html)) return;
                html = html.Replace("<link rel=\"stylesheet\" href=\"styles.css\" />", "<style>" + css + "</style>");
                html = html.Replace("<script src=\"i18n_extra.js\"></script>", "<script>" + i18nExtra + "</script>");
                html = html.Replace("<script src=\"app.js\"></script>", "<script>" + js + "</script>");
                _webView.CoreWebView2.NavigateToString(html);
            }
            catch (Exception ex)
            {
                Program.LogError("LoadInlineFallbackUi: " + ex);
            }
        }

        private static string ReadEmbeddedText(string resName)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) return "";
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        private static void ExtractUiResource(string resName, string destPath)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s != null)
                {
                    using (FileStream fs = File.Create(destPath))
                    {
                        s.CopyTo(fs);
                    }
                }
            }
        }

        private void CoreWebView2_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                string raw = e.TryGetWebMessageAsString();
                Dictionary<string, object> msg = _json.Deserialize<Dictionary<string, object>>(raw);
                if (msg == null || !msg.ContainsKey("action")) return;

                string action = Convert.ToString(msg["action"]);
                switch (action)
                {
                    case "getState":
                        PushFullState();
                        break;

                    case "trimMemory":
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            Win32Desktop.TrimMemory();
                            if (!IsDisposed && IsHandleCreated)
                                BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Оперативная память оптимизирована" }); }));
                        });
                        break;

                    case "createShortcuts":
                        CreateUserShortcuts();
                        break;

                    case "launchCinema":
                        _engine.LaunchIdleCinema();
                        break;

                    case "mediaPrev":
                        _engine.MediaPrev();
                        break;

                    case "mediaPlayPause":
                        _engine.MediaPlayPause();
                        break;

                    case "mediaNext":
                        _engine.MediaNext();
                        break;

                    case "refreshWeather":
                        _engine.ForceRefreshWeather();
                        SendToUi(new { type = "toast", message = "Обновление прогноза погоды..." });
                        break;

                    case "exportPackage":
                        string expId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        if (!string.IsNullOrEmpty(expId))
                        {
                            using (SaveFileDialog sfd = new SaveFileDialog())
                            {
                                sfd.Filter = "AuraWall Package (*.aurawall)|*.aurawall";
                                sfd.FileName = "wallpaper.aurawall";
                                if (sfd.ShowDialog(this) == DialogResult.OK)
                                {
                                    string expOut = sfd.FileName;
                                    SendToUi(new { type = "toast", message = "Экспорт пакета .aurawall..." });
                                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                    {
                                        bool ok = _engine.ExportAuraWallPackage(expId, expOut);
                                        if (!IsDisposed && IsHandleCreated)
                                            BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = ok ? "Пакет .aurawall успешно сохранён!" : "Ошибка экспорта .aurawall" }); }));
                                    });
                                }
                            }
                        }
                        break;

                    case "applyWallpaper":
                        string wpId = Convert.ToString(msg["wallpaperId"]);
                        int monIdx = msg.ContainsKey("monitorIndex") ? Convert.ToInt32(msg["monitorIndex"]) : -1;
                        _engine.ApplyWallpaper(wpId, monIdx);
                        break;

                    case "updateParams":
                        string pWpId = Convert.ToString(msg["wallpaperId"]);
                        Dictionary<string, object> pDict = msg["params"] as Dictionary<string, object>;
                        if (pDict != null) _engine.UpdateWallpaperParams(pWpId, pDict);
                        break;

                    case "importFiles":
                        using (OpenFileDialog ofd = new OpenFileDialog())
                        {
                            ofd.Multiselect = true;
                            ofd.Title = "Импорт обоев (Видео, Изображения, GIF, HTML5)";
                            ofd.Filter = "Все поддерживаемые|*.mp4;*.webm;*.mkv;*.mov;*.avi;*.gif;*.png;*.jpg;*.jpeg;*.webp;*.html;*.htm;*.aurawall|AuraWall пакеты|*.aurawall|Видео|*.mp4;*.webm;*.mkv;*.mov;*.avi|Изображения и GIF|*.gif;*.png;*.jpg;*.jpeg;*.webp|HTML5 / WebGL|*.html;*.htm";
                            if (ofd.ShowDialog(this) == DialogResult.OK)
                            {
                                WallpaperItem last = null;
                                foreach (string f in ofd.FileNames)
                                {
                                    last = _engine.ImportLocalFile(f);
                                }
                                if (last != null) _engine.ApplyWallpaper(last.Id, -1);
                            }
                        }
                        break;

                    case "importUrl":
                        string uTitle = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "";
                        string uUrl = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "";
                        WallpaperItem urlItem = _engine.ImportUrl(uTitle, uUrl);
                        if (urlItem != null) _engine.ApplyWallpaper(urlItem.Id, -1);
                        break;

                    case "deleteWallpaper":
                        _engine.DeleteWallpaper(Convert.ToString(msg["id"]));
                        break;

                    case "toggleFavorite":
                        _engine.ToggleFavorite(Convert.ToString(msg["id"]));
                        break;

                    case "resetParams":
                        _engine.ResetWallpaperParams(Convert.ToString(msg["id"]));
                        break;

                    case "revealFile":
                        string rfId = Convert.ToString(msg["id"]);
                        WallpaperItem rfItem = _engine.State.Library.Find(x => x.Id == rfId);
                        if (rfItem != null && !string.IsNullOrEmpty(rfItem.EntryPath) && File.Exists(rfItem.EntryPath))
                        {
                            try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + rfItem.EntryPath + "\""); } catch { }
                        }
                        break;

                    case "randomWallpaper":
                        _engine.RandomWallpaper();
                        break;

                    case "renameWallpaper":
                        _engine.RenameWallpaper(
                            Convert.ToString(msg["id"]),
                            msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "");
                        break;

                    case "exportBackup":
                        using (SaveFileDialog sfd = new SaveFileDialog())
                        {
                            sfd.Title = "Экспорт резервной копии AuraWall";
                            sfd.Filter = "AuraWall Backup (*.json)|*.json";
                            sfd.FileName = "aurawall_backup.json";
                            if (sfd.ShowDialog(this) == DialogResult.OK)
                            {
                                string destBackup = sfd.FileName;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        ConfigStore.Save(_engine.State);
                                        File.Copy(ConfigStore.StateFilePath, destBackup, true);
                                        if (!IsDisposed && IsHandleCreated)
                                            BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Резервная копия сохранена" }); }));
                                    }
                                    catch { }
                                });
                            }
                        }
                        break;

                    case "importBackup":
                        using (OpenFileDialog ofd = new OpenFileDialog())
                        {
                            ofd.Title = "Восстановление резервной копии AuraWall";
                            ofd.Filter = "AuraWall Backup (*.json)|*.json";
                            if (ofd.ShowDialog(this) == DialogResult.OK)
                            {
                                string srcBackup = ofd.FileName;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        File.Copy(srcBackup, ConfigStore.StateFilePath, true);
                                        if (!IsDisposed && IsHandleCreated)
                                            BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Копия восстановлена — перезапустите AuraWall" }); }));
                                    }
                                    catch { }
                                });
                            }
                        }
                        break;

                    case "clearCache":
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                foreach (string f in Directory.GetFiles(ConfigStore.DataDir, "media_host_*.html"))
                                {
                                    try { File.Delete(f); } catch { }
                                }
                                string logPath = Path.Combine(ConfigStore.DataDir, "startup.log");
                                if (File.Exists(logPath)) { try { File.Delete(logPath); } catch { } }
                                lock (_metaCacheLock) { _fileMetaCache.Clear(); }
                                Win32Desktop.TrimMemory();
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Кэш и память очищены" }); }));
                            }
                            catch { }
                        });
                        break;

                    case "importFolder":
                        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                        {
                            fbd.Description = "Выберите папку с видео/изображениями обоев";
                            if (fbd.ShowDialog(this) == DialogResult.OK)
                            {
                                string selDir = fbd.SelectedPath;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    bool exists = Directory.Exists(selDir);
                                    if (!exists || IsDisposed || !IsHandleCreated) return;
                                    BeginInvoke(new Action(delegate
                                    {
                                        int count = _engine.ImportFolder(selDir);
                                        SendToUi(new { type = "toast", message = count > 0 ? ("Импортировано обоев: " + count) : "Новых файлов не найдено" });
                                    }));
                                });
                            }
                        }
                        break;

                    case "pruneMissing":
                        List<WallpaperItem> pruneSnap = new List<WallpaperItem>(_engine.State.Library);
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            bool anyMissing = false;
                            for (int pi = 0; pi < pruneSnap.Count; pi++)
                            {
                                WallpaperItem w = pruneSnap[pi];
                                if (!w.IsBuiltIn && w.Type != "url" && (string.IsNullOrEmpty(w.EntryPath) || !File.Exists(w.EntryPath)))
                                {
                                    anyMissing = true;
                                    break;
                                }
                            }
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke(new Action(delegate
                                {
                                    int pruned = anyMissing ? _engine.PruneMissingFiles() : 0;
                                    SendToUi(new { type = "toast", message = pruned > 0 ? ("Удалено битых записей: " + pruned) : "Битых записей нет" });
                                }));
                            }
                        });
                        break;

                    case "openDataDir":
                        try { System.Diagnostics.Process.Start("explorer.exe", ConfigStore.DataDir); } catch { }
                        break;

                    case "captureSnapshot":
                        HandleCaptureSnapshotAsync();
                        break;

                    case "aiUpscale4k":
                        string upId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        string upModel = msg.ContainsKey("model") ? Convert.ToString(msg["model"]) : "realesrgan-x4plus-anime";
                        string upRes = msg.ContainsKey("resolution") ? Convert.ToString(msg["resolution"]) : "3840x2160";
                        int upMon = msg.ContainsKey("monitorIndex") ? Convert.ToInt32(msg["monitorIndex"]) : -1;
                        HandleAiUpscale4kAsync(upId, upModel, upRes, upMon);
                        break;

                    case "updateDesktopShell":
                        string prevDockAccent = (_engine.State.Settings.DesktopShell != null && _engine.State.Settings.DesktopShell.Dock != null)
                            ? (_engine.State.Settings.DesktopShell.Dock.AccentColor ?? "") : "";
                        DesktopShellSettings shCfg = _json.Deserialize<DesktopShellSettings>(_json.Serialize(msg["shell"]));
                        if (shCfg != null)
                        {
                            _engine.State.Settings.DesktopShell = shCfg;
                            string newDockAccent = (shCfg.Dock != null) ? (shCfg.Dock.AccentColor ?? "") : "";
                            if (!string.IsNullOrWhiteSpace(newDockAccent) && !string.Equals(prevDockAccent, newDockAccent, StringComparison.OrdinalIgnoreCase))
                            {
                                AuraTheme.Apply("dynamic", newDockAccent);
                            }
                            ConfigStore.SaveDebounced(_engine.State);
                            if (_engine.DesktopShell != null) BeginInvoke(new Action(delegate { if (!IsDisposed && _engine.DesktopShell != null) _engine.DesktopShell.SyncAll(); }));
                            PushFullState();
                        }
                        break;

                    case "createFence":
                        string fTitle = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "Apps";
                        string fMode = msg.ContainsKey("mode") ? Convert.ToString(msg["mode"]) : "manual";
                        string fPath = msg.ContainsKey("portalPath") ? Convert.ToString(msg["portalPath"]) : "";
                        string fAcc = msg.ContainsKey("accentColor") ? Convert.ToString(msg["accentColor"]) : AuraTheme.Current.PrimaryHex;
                        string fView = msg.ContainsKey("viewMode") ? Convert.ToString(msg["viewMode"]) : "grid";
                        string fRuleExt = msg.ContainsKey("ruleExtensions") ? Convert.ToString(msg["ruleExtensions"]) : "";
                        if (fPath == "__DOWNLOADS__")
                        {
                            fPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                            if (!Directory.Exists(fPath)) fPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                        }
                        if (fMode == "portal" && string.IsNullOrWhiteSpace(fPath))
                        {
                            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                            {
                                if (fbd.ShowDialog() == DialogResult.OK) fPath = fbd.SelectedPath;
                                else break;
                            }
                        }
                        int boxIdx = _engine.State.Settings.DesktopShell.Containers.Count;
                        DesktopContainer newBox = new DesktopContainer
                        {
                            Title = string.IsNullOrWhiteSpace(fTitle) ? (fMode == "portal" ? Path.GetFileName(fPath) : "Container") : fTitle,
                            X = 56 + (boxIdx % 4) * 56,
                            Y = 86 + (boxIdx % 4) * 40,
                            AccentColor = string.IsNullOrWhiteSpace(fAcc) ? "#38bdf8" : fAcc,
                            ViewMode = string.IsNullOrWhiteSpace(fView) ? "grid" : fView
                        };
                        ContainerTab t0 = new ContainerTab { Title = fMode == "portal" ? Path.GetFileName(fPath) : "Main", Mode = fMode, PortalPath = fPath };
                        if (fMode == "manual" && string.IsNullOrWhiteSpace(fRuleExt))
                        {
                            string dDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                            if (Directory.Exists(dDir))
                            {
                                string[] dFiles = Directory.GetFiles(dDir);
                                for (int di = 0; di < dFiles.Length && t0.Items.Count < 6; di++)
                                {
                                    if (!FenceForm.IsSystemJunkFile(dFiles[di])) t0.Items.Add(dFiles[di]);
                                }
                            }
                        }
                        newBox.Tabs.Add(t0);
                        newBox.ActiveTabId = t0.Id;
                        _engine.State.Settings.DesktopShell.Containers.Add(newBox);
                        if (!string.IsNullOrWhiteSpace(fRuleExt))
                        {
                            _engine.State.Settings.DesktopShell.AutoSortRules.Add(new AutoSortRule
                            {
                                Id = "rule_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                                Extensions = fRuleExt,
                                Keyword = "",
                                TargetContainerId = newBox.Id
                            });
                        }
                        ConfigStore.SaveDebounced(_engine.State);
                        if (_engine.DesktopShell != null)
                        {
                            _engine.DesktopShell.SyncAll();
                            if (!string.IsNullOrWhiteSpace(fRuleExt)) _engine.DesktopShell.RunAutoSort();
                        }
                        PushFullState();
                        break;

                    case "updateFence":
                        string upBoxId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        DesktopContainer upBox = _engine.State.Settings.DesktopShell.Containers.Find(c => c.Id == upBoxId);
                        if (upBox != null)
                        {
                            if (msg.ContainsKey("title")) { string nt = Convert.ToString(msg["title"]); if (!string.IsNullOrWhiteSpace(nt)) upBox.Title = nt.Trim(); }
                            if (msg.ContainsKey("accentColor")) upBox.AccentColor = Convert.ToString(msg["accentColor"]);
                            if (msg.ContainsKey("opacity")) upBox.Opacity = Math.Max(25, Math.Min(96, Convert.ToInt32(msg["opacity"])));
                            if (msg.ContainsKey("iconSize")) upBox.IconSize = Math.Max(28, Math.Min(64, Convert.ToInt32(msg["iconSize"])));
                            if (msg.ContainsKey("borderRadius")) upBox.BorderRadius = Math.Max(8, Math.Min(26, Convert.ToInt32(msg["borderRadius"])));
                            if (msg.ContainsKey("viewMode")) upBox.ViewMode = Convert.ToString(msg["viewMode"]);
                            if (msg.ContainsKey("rolledUp")) upBox.RolledUp = Convert.ToBoolean(msg["rolledUp"]);
                            if (msg.ContainsKey("rollUpMode")) upBox.RollUpMode = Convert.ToString(msg["rollUpMode"]);
                            if (msg.ContainsKey("locked")) upBox.Locked = Convert.ToBoolean(msg["locked"]);
                            if (msg.ContainsKey("sortBy")) upBox.SortBy = Convert.ToString(msg["sortBy"]);
                            ConfigStore.SaveDebounced(_engine.State);
                            if (_engine.DesktopShell != null) _engine.DesktopShell.SyncAll();
                            PushFullState();
                        }
                        break;

                    case "deleteFence":
                        string delBoxId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        _engine.State.Settings.DesktopShell.Containers.RemoveAll(c => c.Id == delBoxId);
                        _engine.State.Settings.DesktopShell.AutoSortRules.RemoveAll(r => r.TargetContainerId == delBoxId);
                        ConfigStore.SaveDebounced(_engine.State);
                        if (_engine.DesktopShell != null) _engine.DesktopShell.SyncAll();
                        PushFullState();
                        break;

                    case "deleteAutoSortRule":
                        string delRuleId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        _engine.State.Settings.DesktopShell.AutoSortRules.RemoveAll(r => r.Id == delRuleId);
                        ConfigStore.SaveDebounced(_engine.State);
                        PushFullState();
                        break;

                    case "converterInit":
                        _activeUiTab = "converter";
                        SendToUi(new
                        {
                            type = "converterEngines",
                            engines = _engineMgr.GetAllStatuses(),
                            totalFormats = ConversionGraph.TotalKnownFormats
                        });
                        SendToUi(new { type = "converterQueue", jobs = _converter.GetJobsSnapshot() });
                        break;

                    case "uiTabChanged":
                        _activeUiTab = msg.ContainsKey("tab") ? Convert.ToString(msg["tab"]) : "library";
                        break;

                    case "converterPickFiles":
                        using (OpenFileDialog cofd = new OpenFileDialog { Multiselect = true, Filter = "All Files (*.*)|*.*", Title = "Select files to convert" })
                        {
                            if (cofd.ShowDialog() == DialogResult.OK && cofd.FileNames.Length > 0)
                            {
                                PushConverterInspection(new List<string>(cofd.FileNames));
                            }
                        }
                        break;

                    case "converterInspectFiles":
                        object[] rawPaths = msg.ContainsKey("paths") ? msg["paths"] as object[] : null;
                        List<string> inspectList = new List<string>();
                        if (rawPaths != null)
                        {
                            foreach (object rp in rawPaths)
                            {
                                string sp = Convert.ToString(rp);
                                if (!string.IsNullOrWhiteSpace(sp) && File.Exists(sp)) inspectList.Add(sp);
                            }
                        }
                        PushConverterInspection(inspectList);
                        break;

                    case "converterStart":
                        object[] startRaw = msg.ContainsKey("paths") ? msg["paths"] as object[] : null;
                        List<string> startFiles = new List<string>();
                        if (startRaw != null)
                        {
                            foreach (object rp in startRaw)
                            {
                                string sp = Convert.ToString(rp);
                                if (!string.IsNullOrWhiteSpace(sp) && File.Exists(sp)) startFiles.Add(sp);
                            }
                        }
                        ConvertJobOptions cOpts = new ConvertJobOptions
                        {
                            TargetFormat = msg.ContainsKey("targetFormat") ? Convert.ToString(msg["targetFormat"]) : "",
                            AggregateMode = msg.ContainsKey("aggregateMode") ? Convert.ToString(msg["aggregateMode"]) : "",
                            Quality = msg.ContainsKey("quality") ? Convert.ToInt32(msg["quality"]) : 88,
                            MaxWidth = msg.ContainsKey("maxWidth") ? Convert.ToInt32(msg["maxWidth"]) : 0,
                            Grayscale = msg.ContainsKey("grayscale") && Convert.ToBoolean(msg["grayscale"]),
                            RotateDeg = msg.ContainsKey("rotateDeg") ? Convert.ToInt32(msg["rotateDeg"]) : 0,
                            FlipH = msg.ContainsKey("flipH") && Convert.ToBoolean(msg["flipH"]),
                            StripMetadata = msg.ContainsKey("stripMetadata") && Convert.ToBoolean(msg["stripMetadata"]),
                            MoveOriginalToTrash = msg.ContainsKey("moveToTrash") && Convert.ToBoolean(msg["moveToTrash"]),
                            PreserveModifiedDate = !msg.ContainsKey("preserveDate") || Convert.ToBoolean(msg["preserveDate"]),
                            ArchivePassword = msg.ContainsKey("archivePassword") ? Convert.ToString(msg["archivePassword"]) : "",
                            PdfNUp = msg.ContainsKey("pdfNUp") ? Convert.ToInt32(msg["pdfNUp"]) : 0
                        };
                        _converter.EnqueueBatch(startFiles, cOpts);
                        break;

                    case "converterClearDone":
                        _converter.ClearCompleted();
                        break;

                    case "converterScanEngines":
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate { _engineMgr.ScanAll(); });
                        break;

                    case "converterInstallEngine":
                        string engId = msg.ContainsKey("engineId") ? Convert.ToString(msg["engineId"]) : "";
                        if (!string.IsNullOrWhiteSpace(engId)) _engineMgr.InstallEngineAsync(engId);
                        break;

                    case "converterRevealFile":
                        string revP = msg.ContainsKey("path") ? Convert.ToString(msg["path"]) : "";
                        if (!string.IsNullOrWhiteSpace(revP) && File.Exists(revP))
                        {
                            try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + revP + "\""); } catch { }
                        }
                        break;

                    case "converterOpenRadial":
                        object[] radRaw = msg.ContainsKey("paths") ? msg["paths"] as object[] : null;
                        List<string> radFiles = new List<string>();
                        if (radRaw != null)
                        {
                            foreach (object rp in radRaw)
                            {
                                string sp = Convert.ToString(rp);
                                if (!string.IsNullOrWhiteSpace(sp) && File.Exists(sp)) radFiles.Add(sp);
                            }
                        }
                        OpenRadialConverterNearCursor(radFiles);
                        break;

                    case "converterOpenImageStudio":
                        object[] imgRaw = msg.ContainsKey("paths") ? msg["paths"] as object[] : null;
                        List<string> imgList = new List<string>();
                        if (imgRaw != null)
                        {
                            foreach (object rp in imgRaw)
                            {
                                string sp = Convert.ToString(rp);
                                if (!string.IsNullOrWhiteSpace(sp) && File.Exists(sp) && ConversionGraph.GetDomain(ConversionGraph.NormalizeExt(sp)) == "image")
                                    imgList.Add(sp);
                            }
                        }
                        if (imgList.Count == 0)
                        {
                            using (var ofd = new OpenFileDialog { Title = "Select Images for Crop & Annotate Studio", Multiselect = true, Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif" })
                            {
                                if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
                                    imgList.AddRange(ofd.FileNames);
                            }
                        }
                        if (imgList.Count > 0)
                        {
                            var ed = new ImageEditorForm(imgList, ImageEditorForm.EditorTool.Crop);
                            ed.Show();
                            ed.Activate();
                        }
                        break;

                    case "converterOpenVideoStudio":
                        object[] vidRaw = msg.ContainsKey("paths") ? msg["paths"] as object[] : null;
                        string vidPath = "";
                        if (vidRaw != null)
                        {
                            foreach (object rp in vidRaw)
                            {
                                string sp = Convert.ToString(rp);
                                if (!string.IsNullOrWhiteSpace(sp) && File.Exists(sp) && ConversionGraph.GetDomain(ConversionGraph.NormalizeExt(sp)) == "video")
                                {
                                    vidPath = sp;
                                    break;
                                }
                            }
                        }
                        if (string.IsNullOrEmpty(vidPath))
                        {
                            using (var ofd = new OpenFileDialog { Title = "Select Video for Trim & Crop Studio", Filter = "Videos|*.mp4;*.mkv;*.mov;*.webm;*.avi" })
                            {
                                if (ofd.ShowDialog() == DialogResult.OK) vidPath = ofd.FileName;
                            }
                        }
                        if (!string.IsNullOrEmpty(vidPath))
                        {
                            var vt = new VideoTrimForm(vidPath, _engineMgr);
                            vt.Show();
                            vt.Activate();
                        }
                        break;

                    case "converterWhisperSrt":
                        string wMedia = msg.ContainsKey("path") ? Convert.ToString(msg["path"]) : "";
                        string wLang = msg.ContainsKey("lang") ? Convert.ToString(msg["lang"]) : "auto";
                        if (string.IsNullOrEmpty(wMedia) || !File.Exists(wMedia))
                        {
                            using (var ofd = new OpenFileDialog { Title = "Select Video/Audio for Offline Whisper SRT", Filter = "Media|*.mp4;*.mkv;*.mov;*.webm;*.mp3;*.wav;*.m4a;*.flac;*.ogg" })
                            {
                                if (ofd.ShowDialog() == DialogResult.OK) wMedia = ofd.FileName;
                            }
                        }
                        if (!string.IsNullOrEmpty(wMedia) && File.Exists(wMedia))
                        {
                            _localAi.GenerateSubtitlesWhisperAsync(wMedia, wLang).ContinueWith(delegate(System.Threading.Tasks.Task<string> t)
                            {
                                if (IsDisposed || !IsHandleCreated) return;
                                BeginInvoke((Action)delegate
                                {
                                    if (t.IsFaulted) SendToUi(new { type = "localAiProgress", key = "whisper", pct = -1, detail = t.Exception.GetBaseException().Message });
                                    else SendToUi(new { type = "localAiProgress", key = "whisper", pct = 100, detail = "✓ " + Path.GetFileName(t.Result), outPath = t.Result });
                                });
                            });
                        }
                        break;

                    case "converterOllamaTranslate":
                        string tDoc = msg.ContainsKey("path") ? Convert.ToString(msg["path"]) : "";
                        string tLang = msg.ContainsKey("lang") ? Convert.ToString(msg["lang"]) : "Ukrainian";
                        string tEndpoint = msg.ContainsKey("endpoint") ? Convert.ToString(msg["endpoint"]) : "http://127.0.0.1:11434/api/generate";
                        string tModel = msg.ContainsKey("model") ? Convert.ToString(msg["model"]) : "llama3.2";
                        if (string.IsNullOrEmpty(tDoc) || !File.Exists(tDoc))
                        {
                            using (var ofd = new OpenFileDialog { Title = "Select SRT / Text / Markdown to Translate Locally", Filter = "Subtitles & Text|*.srt;*.txt;*.md;*.html;*.vtt" })
                            {
                                if (ofd.ShowDialog() == DialogResult.OK) tDoc = ofd.FileName;
                            }
                        }
                        if (!string.IsNullOrEmpty(tDoc) && File.Exists(tDoc))
                        {
                            _localAi.TranslateDocumentLocalAsync(tDoc, tLang, tEndpoint, tModel).ContinueWith(delegate(System.Threading.Tasks.Task<string> t)
                            {
                                if (IsDisposed || !IsHandleCreated) return;
                                BeginInvoke((Action)delegate
                                {
                                    if (t.IsFaulted) SendToUi(new { type = "localAiProgress", key = "translate", pct = -1, detail = t.Exception.GetBaseException().Message });
                                    else SendToUi(new { type = "localAiProgress", key = "translate", pct = 100, detail = "✓ " + Path.GetFileName(t.Result), outPath = t.Result });
                                });
                            });
                        }
                        break;

                    case "converterExportPreset":
                        using (var sfd = new SaveFileDialog { Title = "Export Converter Preset (preset.json)", Filter = "JSON Preset|*.json", FileName = "aurawall_preset.json" })
                        {
                            if (sfd.ShowDialog() == DialogResult.OK)
                            {
                                var preset = new ConverterSettings
                                {
                                    Quality = msg.ContainsKey("quality") ? Convert.ToInt32(msg["quality"]) : 88,
                                    MaxWidth = msg.ContainsKey("maxWidth") ? Convert.ToInt32(msg["maxWidth"]) : 0,
                                    MoveOriginalToTrash = msg.ContainsKey("moveToTrash") && Convert.ToBoolean(msg["moveToTrash"]),
                                    PreserveModifiedDate = !msg.ContainsKey("preserveDate") || Convert.ToBoolean(msg["preserveDate"])
                                };
                                string presetJson = _json.Serialize(preset);
                                ConverterSettings validated;
                                string verr = LocalAiToolsService.ValidatePresetJson(presetJson, out validated);
                                if (string.IsNullOrEmpty(verr))
                                {
                                    File.WriteAllText(sfd.FileName, presetJson, new UTF8Encoding(false));
                                    SendToUi(new { type = "localAiProgress", key = "preset", pct = 100, detail = "Exported " + Path.GetFileName(sfd.FileName) });
                                }
                            }
                        }
                        break;

                    case "converterImportPreset":
                        using (var ofd = new OpenFileDialog { Title = "Import Converter Preset (preset.json)", Filter = "JSON Preset|*.json" })
                        {
                            if (ofd.ShowDialog() == DialogResult.OK && File.Exists(ofd.FileName))
                            {
                                string importJson = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                                ConverterSettings parsed;
                                string verr = LocalAiToolsService.ValidatePresetJson(importJson, out parsed);
                                if (!string.IsNullOrEmpty(verr))
                                    SendToUi(new { type = "localAiProgress", key = "preset", pct = -1, detail = "Invalid preset: " + verr });
                                else
                                    SendToUi(new { type = "converterPresetImported", preset = parsed });
                            }
                        }
                        break;

                    case "converterToggleDomain":
                        string domName = msg.ContainsKey("domain") ? Convert.ToString(msg["domain"]).ToLowerInvariant() : "";
                        if (!string.IsNullOrEmpty(domName))
                        {
                            if (_engine.State.Settings.Converter == null) _engine.State.Settings.Converter = new ConverterSettings();
                            var dlist = _engine.State.Settings.Converter.DisabledDomains ?? (_engine.State.Settings.Converter.DisabledDomains = new List<string>());
                            int idxD = dlist.FindIndex(delegate(string x) { return string.Equals(x, domName, StringComparison.OrdinalIgnoreCase); });
                            if (idxD >= 0) dlist.RemoveAt(idxD);
                            else dlist.Add(domName);
                            ConfigStore.SaveDebounced(_engine.State, 150);
                            SendToUi(new { type = "converterDomains", disabled = dlist });
                        }
                        break;

                    case "converterRegisterShellMenu":
                        bool regEnable = !msg.ContainsKey("enable") || Convert.ToBoolean(msg["enable"]);
                        try
                        {
                            string keyPath = @"Software\Classes\*\shell\AuraWallConvert";
                            if (regEnable)
                            {
                                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(keyPath))
                                {
                                    k.SetValue("", "Convert with AuraWall");
                                    k.SetValue("Icon", exePath);
                                }
                                using (var kc = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(keyPath + @"\command"))
                                {
                                    kc.SetValue("", "\"" + exePath + "\" --radial \"%1\"");
                                }
                                SendToUi(new { type = "toast", message = "✓ Added 'Convert with AuraWall' to Windows Explorer right-click menu" });
                            }
                            else
                            {
                                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
                                SendToUi(new { type = "toast", message = "Removed 'Convert with AuraWall' from Windows Explorer menu" });
                            }
                        }
                        catch (Exception regEx)
                        {
                            SendToUi(new { type = "toast", message = "Shell menu error: " + regEx.Message });
                        }
                        break;

                    case "openExternalUrl":
                        string extUrl = msg.ContainsKey("url") ? Convert.ToString(msg["url"]).Trim() : "";
                        if (extUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        {
                            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = extUrl, UseShellExecute = true }); } catch { }
                        }
                        break;

                    case "skipUpdateVersion":
                        string skipVer = msg.ContainsKey("version") ? Convert.ToString(msg["version"]).Trim() : "";
                        if (!string.IsNullOrEmpty(skipVer))
                        {
                            _engine.State.Settings.SkippedUpdateVersion = skipVer;
                            ConfigStore.SaveDebounced(_engine.State, 150);
                            SendToUi(new { type = "toast", message = "✓ Skipped update v" + skipVer });
                        }
                        break;

                    case "snoozeUpdateLater":
                        _engine.State.Settings.SnoozedUpdateUntilUtc = DateTime.UtcNow.AddHours(24).ToString("o");
                        ConfigStore.SaveDebounced(_engine.State, 150);
                        SendToUi(new { type = "toast", message = "✓ Update reminder snoozed for 24 hours" });
                        break;

                    case "cursorsGetInstalled":
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                var packs = _cursorMgr.GetLocalAndBuiltinPacks();
                                string activeId = _cursorMgr.GetActivePackId();
                                int cSize = _cursorMgr.GetCursorBaseSize();
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate { SendToUi(new { type = "cursorsInstalled", packs = packs, activeId = activeId, cursorSize = cSize }); }));
                            }
                            catch { }
                        });
                        break;

                    case "cursorsSearchOnline":
                        string cQuery = msg.ContainsKey("query") ? Convert.ToString(msg["query"]) : "";
                        int cPage = msg.ContainsKey("page") ? Convert.ToInt32(msg["page"]) : 0;
                        _cursorMgr.SearchOnlineAsync(cQuery, cPage).ContinueWith(delegate(System.Threading.Tasks.Task<List<CursorPackInfo>> t)
                        {
                            if (IsDisposed || !IsHandleCreated) return;
                            BeginInvoke((Action)delegate
                            {
                                var list = t.IsFaulted ? new List<CursorPackInfo>() : t.Result;
                                SendToUi(new { type = "cursorsOnlineResults", query = cQuery, page = cPage, packs = list });
                            });
                        });
                        break;

                    case "cursorsDownloadApply":
                        string dlId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        string dlName = msg.ContainsKey("name") ? Convert.ToString(msg["name"]) : "";
                        string dlPrev = msg.ContainsKey("previewUrl") ? Convert.ToString(msg["previewUrl"]) : "";
                        string curDlUrl = msg.ContainsKey("downloadUrl") ? Convert.ToString(msg["downloadUrl"]) : "";
                        SendToUi(new { type = "toast", message = "↓ Скачивание курсора «" + dlName + "»..." });
                        _cursorMgr.DownloadAndApplyOnlineAsync(dlId, dlName, dlPrev, curDlUrl).ContinueWith(delegate(System.Threading.Tasks.Task<CursorPackInfo> t)
                        {
                            if (IsDisposed || !IsHandleCreated) return;
                            BeginInvoke((Action)delegate
                            {
                                if (t.IsFaulted)
                                {
                                    SendToUi(new { type = "toast", message = "Ошибка установки курсора: " + t.Exception.GetBaseException().Message });
                                }
                                else
                                {
                                    SendToUi(new { type = "toast", message = "✓ Курсор «" + t.Result.Name + "» установлен и применён!" });
                                    SendToUi(new
                                    {
                                        type = "cursorsInstalled",
                                        packs = _cursorMgr.GetLocalAndBuiltinPacks(),
                                        activeId = _cursorMgr.GetActivePackId(),
                                        cursorSize = _cursorMgr.GetCursorBaseSize()
                                    });
                                }
                            });
                        });
                        break;

                    case "cursorsApplyLocal":
                        string apId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                _cursorMgr.ApplyPack(apId);
                                var packs = _cursorMgr.GetLocalAndBuiltinPacks();
                                string activeId = _cursorMgr.GetActivePackId();
                                int cSize = _cursorMgr.GetCursorBaseSize();
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate
                                    {
                                        SendToUi(new { type = "toast", message = "✓ Курсор применён!" });
                                        SendToUi(new { type = "cursorsInstalled", packs = packs, activeId = activeId, cursorSize = cSize });
                                    }));
                            }
                            catch (Exception cex)
                            {
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Ошибка курсора: " + cex.Message }); }));
                            }
                        });
                        break;

                    case "cursorsImportLocal":
                        using (var ofd = new OpenFileDialog { Title = "Импорт курсоров (.zip / .cur / .ani)", Multiselect = true, Filter = "Cursor Packs|*.zip;*.cur;*.ani|All Files|*.*" })
                        {
                            if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
                            {
                                string[] curFiles = ofd.FileNames;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        var imp = _cursorMgr.ImportLocalFiles(curFiles);
                                        if (imp != null)
                                        {
                                            var packs = _cursorMgr.GetLocalAndBuiltinPacks();
                                            string activeId = _cursorMgr.GetActivePackId();
                                            int cSize = _cursorMgr.GetCursorBaseSize();
                                            if (!IsDisposed && IsHandleCreated)
                                                BeginInvoke(new Action(delegate
                                                {
                                                    SendToUi(new { type = "toast", message = "✓ Импортирован курсор «" + imp.Name + "»!" });
                                                    SendToUi(new { type = "cursorsInstalled", packs = packs, activeId = activeId, cursorSize = cSize });
                                                }));
                                        }
                                    }
                                    catch (Exception iex)
                                    {
                                        if (!IsDisposed && IsHandleCreated)
                                            BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Ошибка импорта: " + iex.Message }); }));
                                    }
                                });
                            }
                        }
                        break;

                    case "cursorsDeletePack":
                        string delCid = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                _cursorMgr.DeleteInstalledPack(delCid);
                                var packs = _cursorMgr.GetLocalAndBuiltinPacks();
                                string activeId = _cursorMgr.GetActivePackId();
                                int cSize = _cursorMgr.GetCursorBaseSize();
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate
                                    {
                                        SendToUi(new { type = "cursorsInstalled", packs = packs, activeId = activeId, cursorSize = cSize });
                                        SendToUi(new { type = "toast", message = "Курсор удалён" });
                                    }));
                            }
                            catch { }
                        });
                        break;

                    case "cursorsResetDefault":
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                _cursorMgr.ResetToWindowsDefault();
                                var packs = _cursorMgr.GetLocalAndBuiltinPacks();
                                string activeId = _cursorMgr.GetActivePackId();
                                int cSize = _cursorMgr.GetCursorBaseSize();
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate
                                    {
                                        SendToUi(new { type = "cursorsInstalled", packs = packs, activeId = activeId, cursorSize = cSize });
                                        SendToUi(new { type = "toast", message = "↺ Восстановлен стандартный курсор Windows" });
                                    }));
                            }
                            catch { }
                        });
                        break;

                    case "cursorsSetSize":
                        int cSz = msg.ContainsKey("size") ? Convert.ToInt32(msg["size"]) : 32;
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                _cursorMgr.SetCursorBaseSize(cSz);
                                if (!IsDisposed && IsHandleCreated)
                                    BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Размер курсора: " + cSz + "px" }); }));
                            }
                            catch { }
                        });
                        break;

                    case "addDockApp":
                        using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Apps & Shortcuts (*.exe;*.lnk)|*.exe;*.lnk|All Files (*.*)|*.*" })
                        {
                            if (ofd.ShowDialog() == DialogResult.OK)
                            {
                                string appPath = ofd.FileName;
                                string appTitle = Path.GetFileNameWithoutExtension(appPath);
                                _engine.State.Settings.DesktopShell.Dock.Items.Add(new DockItemConfig
                                {
                                    Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                                    Title = appTitle,
                                    Target = appPath,
                                    IconGlyph = "◈"
                                });
                                ConfigStore.SaveDebounced(_engine.State);
                                if (_engine.DesktopShell != null) BeginInvoke(new Action(delegate { if (!IsDisposed && _engine.DesktopShell != null) _engine.DesktopShell.SyncAll(); }));
                                PushFullState();
                            }
                        }
                        break;

                    case "removeDockApp":
                        string remDockId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        _engine.State.Settings.DesktopShell.Dock.Items.RemoveAll(x => x.Id == remDockId);
                        ConfigStore.SaveDebounced(_engine.State);
                        if (_engine.DesktopShell != null) BeginInvoke(new Action(delegate { if (!IsDisposed && _engine.DesktopShell != null) _engine.DesktopShell.SyncAll(); }));
                        PushFullState();
                        break;

                    case "toggleQuickHide":
                        if (_engine.DesktopShell != null) _engine.DesktopShell.ToggleQuickHide();
                        PushFullState();
                        break;

                    case "addAutoSortRule":
                        string rExt = msg.ContainsKey("extensions") ? Convert.ToString(msg["extensions"]) : "";
                        string rKw = msg.ContainsKey("keyword") ? Convert.ToString(msg["keyword"]) : "";
                        string rBox = msg.ContainsKey("containerId") ? Convert.ToString(msg["containerId"]) : "";
                        if (!string.IsNullOrWhiteSpace(rBox) && (!string.IsNullOrWhiteSpace(rExt) || !string.IsNullOrWhiteSpace(rKw)))
                        {
                            _engine.State.Settings.DesktopShell.AutoSortRules.Add(new AutoSortRule
                            {
                                Id = "rule_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                                Extensions = rExt,
                                Keyword = rKw,
                                TargetContainerId = rBox
                            });
                            ConfigStore.SaveDebounced(_engine.State);
                            PushFullState();
                        }
                        break;

                    case "runAutoSort":
                        int sorted = _engine.DesktopShell != null ? _engine.DesktopShell.RunAutoSort() : 0;
                        SendToUi(new { type = "toast", message = sorted > 0 ? ("Sorted: " + sorted) : "OK" });
                        PushFullState();
                        break;

                    case "tileWindowsNow":
                        DesktopShellSettings shNow = _engine.State.Settings.DesktopShell;
                        TwmService.TileOpenWindows(shNow.Twm, shNow.TopBar.Enabled ? shNow.TopBar.HeightPx + 10 : 0, shNow.Dock.Enabled ? shNow.Dock.IconSize + 44 : 0);
                        break;

                    case "exportWorkspacePreset":
                        using (SaveFileDialog sfd = new SaveFileDialog { Filter = "AuraDesk Workspace (*.auradesk)|*.auradesk", FileName = "AuraWall_Workspace.auradesk" })
                        {
                            if (sfd.ShowDialog() == DialogResult.OK)
                            {
                                string outWsPath = sfd.FileName;
                                string wsJson = _json.Serialize(_engine.State.Settings);
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        File.WriteAllText(outWsPath, wsJson, Encoding.UTF8);
                                        if (!IsDisposed && IsHandleCreated)
                                            BeginInvoke(new Action(delegate { SendToUi(new { type = "toast", message = "Workspace exported!" }); }));
                                    }
                                    catch { }
                                });
                            }
                        }
                        break;

                    case "importWorkspacePreset":
                        using (OpenFileDialog ofd = new OpenFileDialog { Filter = "AuraDesk Workspace (*.auradesk;*.json)|*.auradesk;*.json" })
                        {
                            if (ofd.ShowDialog() == DialogResult.OK)
                            {
                                string inWsPath = ofd.FileName;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    try
                                    {
                                        string rawWs = File.ReadAllText(inWsPath, Encoding.UTF8);
                                        JavaScriptSerializer localSer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                                        AppSettings imp = localSer.Deserialize<AppSettings>(rawWs);
                                        if (imp != null && !IsDisposed && IsHandleCreated)
                                        {
                                            BeginInvoke(new Action(delegate
                                            {
                                                _engine.UpdateSettings(imp);
                                                if (_engine.DesktopShell != null) _engine.DesktopShell.SyncAll();
                                                PushFullState();
                                                SendToUi(new { type = "toast", message = "Workspace imported!" });
                                            }));
                                        }
                                    }
                                    catch { }
                                });
                            }
                        }
                        break;

                    case "saveScene":
                        string sId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        string sTitle = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "Моя сцена";
                        string sHtml = msg.ContainsKey("html") ? Convert.ToString(msg["html"]) : "";
                        WallpaperItem saved = _engine.SaveCustomScene(sId, sTitle, sHtml);
                        if (saved != null) _engine.ApplyWallpaper(saved.Id, -1);
                        break;

                    case "loadSceneCode":
                        string lid = Convert.ToString(msg["id"]);
                        WallpaperItem found = _engine.State.Library.Find(x => x.Id == lid);
                        string foundTitle = found != null ? found.Title : "";
                        string foundPath = found != null ? found.EntryPath : "";
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate
                        {
                            string code = "";
                            try
                            {
                                if (!string.IsNullOrEmpty(foundPath) && File.Exists(foundPath))
                                {
                                    code = File.ReadAllText(foundPath, Encoding.UTF8);
                                }
                            }
                            catch { }
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke(new Action(delegate { SendToUi(new { type = "sceneCode", id = lid, title = foundTitle, html = code }); }));
                            }
                        });
                        break;

                    case "updateSettings":
                        AppSettings newSettings = _json.Deserialize<AppSettings>(_json.Serialize(msg["settings"]));
                        if (newSettings != null)
                        {
                            _engine.UpdateSettings(newSettings);
                            SyncGlobalHotkeys();
                        }
                        break;

                    case "savePlaylist":
                        Playlist pl = _json.Deserialize<Playlist>(_json.Serialize(msg["playlist"]));
                        if (pl != null) _engine.SavePlaylist(pl);
                        break;

                    case "togglePause":
                        _engine.ToggleGlobalPause();
                        break;

                    case "toggleMute":
                        _engine.ToggleGlobalMute();
                        break;

                    case "nextWallpaper":
                        _engine.NextWallpaper();
                        break;

                    case "reattach":
                        _engine.ReattachAll();
                        break;

                    case "setFpsQuick":
                        int qFps = msg.ContainsKey("fps") ? Convert.ToInt32(msg["fps"]) : 60;
                        _engine.State.Settings.FpsLimit = qFps;
                        _engine.UpdateSettings(_engine.State.Settings);
                        break;

                    case "updateClock":
                        ClockSettings clk = _json.Deserialize<ClockSettings>(_json.Serialize(msg["clock"]));
                        if (clk != null) _engine.UpdateClockSettings(clk);
                        break;

                    case "saveThumbCache":
                        try
                        {
                            string tId = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                            string tData = msg.ContainsKey("dataUrl") ? Convert.ToString(msg["dataUrl"]) : "";
                            if (!string.IsNullOrWhiteSpace(tId) && !string.IsNullOrWhiteSpace(tData))
                            {
                                string capId = tId;
                                string capData = tData;
                                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                                {
                                    string savedUrl = SaveThumbDataUrlToDisk(capId, capData);
                                    if (!string.IsNullOrEmpty(savedUrl) && !IsDisposed && _uiReady && IsHandleCreated)
                                    {
                                        try { BeginInvoke(new Action(delegate { SendToUi(new { type = "thumbReady", id = capId, url = savedUrl }); })); } catch { }
                                    }
                                });
                            }
                        }
                        catch { }
                        break;

                    case "openCatalog":
                        string siteUrl = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "https://moewalls.com/";
                        OpenWebCatalog(siteUrl);
                        break;

                    case "workshopSearch":
                        string wq = msg.ContainsKey("query") ? Convert.ToString(msg["query"]) : "";
                        string wsrc = msg.ContainsKey("source") ? Convert.ToString(msg["source"]) : "all";
                        int wpage = msg.ContainsKey("page") ? Convert.ToInt32(msg["page"]) : 1;
                        string wqual = msg.ContainsKey("quality") ? Convert.ToString(msg["quality"]) : "all";
                        HandleWorkshopSearchAsync(wq, wsrc, wpage, wqual);
                        break;

                    case "workshopDownload":
                        string wid = msg.ContainsKey("id") ? Convert.ToString(msg["id"]) : "";
                        string wtitle = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "Live Wallpaper";
                        string wdl = msg.ContainsKey("downloadUrl") ? Convert.ToString(msg["downloadUrl"]) : "";
                        string wfb = msg.ContainsKey("fallbackUrl") ? Convert.ToString(msg["fallbackUrl"]) : "";
                        string wmtype = msg.ContainsKey("mediaType") ? Convert.ToString(msg["mediaType"]) : "video";
                        int wmon = msg.ContainsKey("monitorIndex") ? Convert.ToInt32(msg["monitorIndex"]) : -1;
                        HandleWorkshopDownloadAsync(wid, wtitle, wdl, wfb, wmtype, wmon);
                        break;

                    case "checkUpdate":
                        HandleCheckUpdateAsync();
                        break;

                    case "smartUpdate":
                        HandleSmartUpdateAsync();
                        break;

                    case "applyLocalUpdate":
                        bool rebuild = !msg.ContainsKey("rebuild") || Convert.ToBoolean(msg["rebuild"]);
                        HandleLocalUpdateAsync(rebuild);
                        break;

                    case "applyUrlUpdate":
                        string dlUrl = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "";
                        HandleUrlUpdateAsync(dlUrl);
                        break;

                    case "winDrag":
                        BeginInvoke(new Action(delegate
                        {
                            if (!IsDisposed) Win32Desktop.StartWindowDrag(this.Handle);
                        }));
                        break;

                    case "winResize":
                        int htCode = msg.ContainsKey("ht") ? Convert.ToInt32(msg["ht"]) : 0;
                        if (htCode >= 10 && htCode <= 17)
                        {
                            BeginInvoke(new Action(delegate
                            {
                                if (!IsDisposed) Win32Desktop.StartWindowHitAction(this.Handle, htCode);
                            }));
                        }
                        break;

                    case "winMin":
                        Win32Desktop.ShowWindow(this.Handle, 6 /* SW_MINIMIZE */);
                        break;

                    case "winMax":
                        bool willMax = (this.WindowState != FormWindowState.Maximized);
                        Win32Desktop.ShowWindow(this.Handle, willMax ? 3 /* SW_MAXIMIZE */ : 9 /* SW_RESTORE */);
                        SendToUi(new { type = "winMaxState", maximized = willMax });
                        break;

                    case "winClose":
                        this.Close();
                        break;

                    case "exitApp":
                        ForceExit();
                        break;
                }
            }
            catch { }
        }

        private void PushFullState()
        {
            if (!_uiReady || IsDisposed || _webView == null || _webView.IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(PushFullState)); } catch { }
                return;
            }

            int pushSeq = System.Threading.Interlocked.Increment(ref _pushStateSeq);
            List<object> monitors = new List<object>();
            Screen[] screens = Win32Desktop.GetOrderedScreens();
            for (int i = 0; i < screens.Length; i++)
            {
                string mKey = _engine.State.Settings.SpanMonitors ? "0" : i.ToString();
                string mWpId = "";
                if (!_engine.State.Settings.MonitorWallpapers.TryGetValue(mKey, out mWpId))
                    _engine.State.Settings.MonitorWallpapers.TryGetValue("0", out mWpId);

                monitors.Add(new
                {
                    index = i,
                    name = string.Format("M{0} · {1}×{2}{3}", i + 1, screens[i].Bounds.Width, screens[i].Bounds.Height, screens[i].Primary ? " ★" : ""),
                    width = screens[i].Bounds.Width,
                    height = screens[i].Bounds.Height,
                    x = screens[i].Bounds.X,
                    y = screens[i].Bounds.Y,
                    primary = screens[i].Primary,
                    portrait = screens[i].Bounds.Height > screens[i].Bounds.Width,
                    activeWpId = mWpId ?? ""
                });
            }

            List<WallpaperItem> snapshot = new List<WallpaperItem>(_engine.State.Library);
            AppStateData stateRef = _engine.State;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (pushSeq != _pushStateSeq) return; // Coalesce superseded state pushes
                    Dictionary<string, string> fileSizes = new Dictionary<string, string>();
                    Dictionary<string, string> previewUrls = new Dictionary<string, string>();
                    Dictionary<string, string> thumbUrls = new Dictionary<string, string>();
                    List<WallpaperItem> videosNeedingThumb = new List<WallpaperItem>();
                    DateTime nowUtc = DateTime.UtcNow;

                    foreach (WallpaperItem w in snapshot)
                    {
                        try
                        {
                            string cachedThumbPath = GetThumbCachePath(w.Id);
                            if (File.Exists(cachedThumbPath) && new FileInfo(cachedThumbPath).Length > 1024)
                            {
                                thumbUrls[w.Id] = new Uri(cachedThumbPath).AbsoluteUri;
                            }

                            string ep = w.EntryPath;
                            if (string.IsNullOrEmpty(ep) || w.Type == "url")
                            {
                                fileSizes[w.Id] = w.Type == "url" ? "WEB" : "—";
                                continue;
                            }

                            CachedFileMeta cached = null;
                            lock (_metaCacheLock)
                            {
                                _fileMetaCache.TryGetValue(ep, out cached);
                            }

                            if (cached != null && (nowUtc - cached.CachedUtc).TotalSeconds < 20.0)
                            {
                                fileSizes[w.Id] = cached.SizeLabel;
                                if (!string.IsNullOrEmpty(cached.PreviewUrl)) previewUrls[w.Id] = cached.PreviewUrl;
                                if (w.Type == "video" && !thumbUrls.ContainsKey(w.Id) && File.Exists(ep))
                                    videosNeedingThumb.Add(w);
                                continue;
                            }

                            if (File.Exists(ep))
                            {
                                long len = new FileInfo(ep).Length;
                                string szLbl = len >= 1048576
                                    ? string.Format("{0:F1} MB", len / 1048576.0)
                                    : string.Format("{0:F1} KB", Math.Max(0.1, len / 1024.0));
                                string pUrl = (w.IsBuiltIn || w.Type == "scene" || w.Type == "web" || w.Type == "video" || w.Type == "image")
                                    ? new Uri(ep).AbsoluteUri
                                    : "";
                                fileSizes[w.Id] = szLbl;
                                if (!string.IsNullOrEmpty(pUrl)) previewUrls[w.Id] = pUrl;
                                if (w.Type == "video" && !thumbUrls.ContainsKey(w.Id))
                                    videosNeedingThumb.Add(w);
                                lock (_metaCacheLock)
                                {
                                    _fileMetaCache[ep] = new CachedFileMeta { SizeLabel = szLbl, PreviewUrl = pUrl, CachedUtc = nowUtc };
                                }
                            }
                            else
                            {
                                fileSizes[w.Id] = "—";
                            }
                        }
                        catch { fileSizes[w.Id] = "—"; }
                    }

                    if (videosNeedingThumb.Count > 0)
                    {
                        QueueBackgroundVideoShellThumbs(videosNeedingThumb);
                    }

                    if (pushSeq != _pushStateSeq || IsDisposed || !_uiReady) return;

                    // Serialize large state JSON off the UI thread to eliminate 10-30ms UI hitches!
                    JavaScriptSerializer bgJson = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                    string payloadJson = bgJson.Serialize(new
                    {
                        type = "state",
                        version = AppUpdater.CurrentVersion,
                        theme = AuraTheme.BuildWebPayload(),
                        state = stateRef,
                        monitors = monitors,
                        fileSizes = fileSizes,
                        previewUrls = previewUrls,
                        thumbUrls = thumbUrls
                    });

                    if (pushSeq != _pushStateSeq || IsDisposed || !_uiReady || !IsHandleCreated) return;

                    BeginInvoke(new Action(delegate
                    {
                        if (pushSeq != _pushStateSeq || !_uiReady || IsDisposed || _webView == null || _webView.IsDisposed || _webView.CoreWebView2 == null) return;
                        try { _webView.CoreWebView2.PostWebMessageAsJson(payloadJson); } catch { }
                    }));
                }
                catch { }
            });
        }

        private static string GetThumbCachePath(string wallpaperId)
        {
            string safe = wallpaperId ?? "wp";
            StringBuilder sb = new StringBuilder(safe.Length);
            for (int i = 0; i < safe.Length; i++)
            {
                char ch = safe[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '_' || ch == '-')
                    sb.Append(ch);
                else
                    sb.Append('_');
            }
            return Path.Combine(ThumbCacheDir, sb.ToString() + ".jpg");
        }

        private static string SaveThumbDataUrlToDisk(string wallpaperId, string dataUrl)
        {
            try
            {
                int comma = dataUrl.IndexOf(',');
                string b64 = (comma >= 0) ? dataUrl.Substring(comma + 1) : dataUrl;
                byte[] bytes = Convert.FromBase64String(b64);
                if (bytes == null || bytes.Length < 1024) return "";
                if (!Directory.Exists(ThumbCacheDir)) Directory.CreateDirectory(ThumbCacheDir);
                string dst = GetThumbCachePath(wallpaperId);
                string tmp = dst + ".tmp";
                File.WriteAllBytes(tmp, bytes);
                if (File.Exists(dst)) { try { File.Delete(dst); } catch { } }
                File.Move(tmp, dst);
                return new Uri(dst).AbsoluteUri;
            }
            catch
            {
                return "";
            }
        }

        private void QueueBackgroundVideoShellThumbs(List<WallpaperItem> items)
        {
            List<WallpaperItem> toRun = new List<WallpaperItem>();
            lock (_thumbExtractQueued)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    WallpaperItem w = items[i];
                    if (w == null || string.IsNullOrEmpty(w.Id) || string.IsNullOrEmpty(w.EntryPath)) continue;
                    if (_thumbExtractQueued.Add(w.Id)) toRun.Add(w);
                }
            }
            if (toRun.Count == 0) return;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                for (int i = 0; i < toRun.Count; i++)
                {
                    if (IsDisposed || _allowExit) break;
                    WallpaperItem w = toRun[i];
                    try
                    {
                        string dst = GetThumbCachePath(w.Id);
                        if (!File.Exists(dst) && IconEngine.TryExtractFileThumbnailJpeg(w.EntryPath, dst, 480, 270))
                        {
                            string url = new Uri(dst).AbsoluteUri;
                            string capId = w.Id;
                            if (!IsDisposed && _uiReady && IsHandleCreated)
                            {
                                try { BeginInvoke(new Action(delegate { SendToUi(new { type = "thumbReady", id = capId, url = url }); })); } catch { }
                            }
                        }
                    }
                    catch { }
                }
            });
        }

        private void CreateUserShortcuts()
        {
            try
            {
                string exe = Application.ExecutablePath;
                string workDir = Path.GetDirectoryName(exe);
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AuraWall.lnk");
                string deskLnk = Path.Combine(desktop, "AuraWall.lnk");

                string ps =
                    "$ws = New-Object -ComObject WScript.Shell; " +
                    "$s1 = $ws.CreateShortcut('" + deskLnk.Replace("'", "''") + "'); $s1.TargetPath = '" + exe.Replace("'", "''") + "'; $s1.WorkingDirectory = '" + workDir.Replace("'", "''") + "'; $s1.IconLocation = '" + exe.Replace("'", "''") + ",0'; $s1.Save(); " +
                    "$s2 = $ws.CreateShortcut('" + startMenu.Replace("'", "''") + "'); $s2.TargetPath = '" + exe.Replace("'", "''") + "'; $s2.WorkingDirectory = '" + workDir.Replace("'", "''") + "'; $s2.IconLocation = '" + exe.Replace("'", "''") + ",0'; $s2.Save();";

                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -WindowStyle Hidden -Command \"" + ps.Replace("\"", "\\\"") + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                System.Threading.Tasks.Task.Run(delegate
                {
                    try
                    {
                        using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                        {
                            if (p != null) p.WaitForExit(4000);
                        }
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate { SendToUi(new { type = "toast", message = "Ярлыки созданы на Рабочем столе и в меню Пуск" }); });
                        }
                    }
                    catch (Exception ex2)
                    {
                        Program.LogError("CreateUserShortcuts: " + ex2.Message);
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate { SendToUi(new { type = "toast", message = "Не удалось создать ярлыки: " + ex2.Message }); });
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Program.LogError("CreateUserShortcuts: " + ex.Message);
                SendToUi(new { type = "toast", message = "Не удалось создать ярлыки: " + ex.Message });
            }
        }

        private async void HandleCaptureSnapshotAsync()
        {
            try
            {
                if (_engine.Hosts.Count == 0 || _engine.Hosts[0] == null) return;
                string path = await _engine.Hosts[0].CaptureSnapshotAsync();
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    SendToUi(new { type = "toast", message = "📸 Снимок сохранён в Изображения\\AuraWall" });
                    try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { }
                }
            }
            catch { }
        }

        private async void RunStartupAutoUpdateCheckAsync()
        {
            try
            {
                await System.Threading.Tasks.Task.Delay(5000);
                if (IsDisposed || _allowExit) return;

                string url = _engine.State.Settings.UpdateManifestUrl;
                if (string.IsNullOrWhiteSpace(url)) url = AppUpdater.DefaultGitHubReleaseApi;

                UpdateCheckResult res = await AppUpdater.CheckAsync(url, _engine.State.Settings.UpdateSourceDir);
                if (IsDisposed || _allowExit || res == null) return;

                if (res.HasUpdate && !string.IsNullOrWhiteSpace(res.DownloadUrl))
                {
                    // Respect Skip Version & Remind Later (24h snooze)
                    if (!string.IsNullOrEmpty(_engine.State.Settings.SkippedUpdateVersion) &&
                        string.Equals(_engine.State.Settings.SkippedUpdateVersion, res.LatestVersion, StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                    DateTime snoozeUntil;
                    if (!string.IsNullOrEmpty(_engine.State.Settings.SnoozedUpdateUntilUtc) &&
                        DateTime.TryParse(_engine.State.Settings.SnoozedUpdateUntilUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out snoozeUntil) &&
                        DateTime.UtcNow < snoozeUntil)
                    {
                        return;
                    }

                    // Never interrupt fullscreen games, movies, or presentation mode
                    while (!IsDisposed && !_allowExit && Win32Desktop.IsUserInFullscreenMediaOrGame())
                    {
                        await System.Threading.Tasks.Task.Delay(15000);
                    }
                    if (IsDisposed || _allowExit) return;

                    if (_engine.State.Settings.AutoUpdateEnabled)
                    {
                        SendToUi(new { type = "toast", message = "Найдено обновление v" + res.LatestVersion + " — автоустановка..." });
                        string stageExe = await AppUpdater.StageFromUrlAsync(res.DownloadUrl);
                        if (!IsDisposed && !_allowExit && !Win32Desktop.IsUserInFullscreenMediaOrGame())
                        {
                            AppUpdater.LaunchSelfSwapAndRestart(stageExe);
                            ForceExit();
                        }
                    }
                    else
                    {
                        SendToUi(new { type = "updateStatus", result = res });
                    }
                }
            }
            catch (Exception ex)
            {
                Program.LogError("RunStartupAutoUpdateCheckAsync: " + ex.Message);
            }
        }

        private async void HandleSmartUpdateAsync()
        {
            try
            {
                SendToUi(new { type = "toast", message = "Проверка обновлений на GitHub..." });
                string url = _engine.State.Settings.UpdateManifestUrl;
                if (string.IsNullOrWhiteSpace(url)) url = AppUpdater.DefaultGitHubReleaseApi;

                UpdateCheckResult res = await AppUpdater.CheckAsync(url, _engine.State.Settings.UpdateSourceDir);
                if (res != null && res.HasUpdate && !string.IsNullOrWhiteSpace(res.DownloadUrl))
                {
                    SendToUi(new { type = "updateProgress", message = "Скачивание v" + res.LatestVersion + " с GitHub..." });
                    string stageExe = await AppUpdater.StageFromUrlAsync(res.DownloadUrl);
                    SendToUi(new { type = "updateProgress", message = "Установка и перезапуск AuraWall..." });
                    AppUpdater.LaunchSelfSwapAndRestart(stageExe);
                    ForceExit();
                }
                else
                {
                    SendToUi(new { type = "updateStatus", result = res });
                    SendToUi(new { type = "toast", message = (res != null && !string.IsNullOrEmpty(res.Message)) ? res.Message : ("У вас последняя версия v" + AppUpdater.CurrentVersion) });
                }
            }
            catch (Exception ex)
            {
                SendToUi(new { type = "updateError", message = ex.Message });
            }
        }

        private async void HandleCheckUpdateAsync()
        {
            try
            {
                UpdateCheckResult res = await AppUpdater.CheckAsync(
                    _engine.State.Settings.UpdateManifestUrl,
                    _engine.State.Settings.UpdateSourceDir);
                SendToUi(new { type = "updateStatus", result = res });
            }
            catch (Exception ex)
            {
                SendToUi(new { type = "updateError", message = ex.Message });
            }
        }

        private async void HandleLocalUpdateAsync(bool rebuild)
        {
            try
            {
                SendToUi(new { type = "updateProgress", message = rebuild ? "Сборка новой версии..." : "Копирование обновления..." });
                string stageExe = await AppUpdater.StageFromLocalAsync(_engine.State.Settings.UpdateSourceDir, rebuild);
                SendToUi(new { type = "updateProgress", message = "Перезапуск AuraWall..." });
                AppUpdater.LaunchSelfSwapAndRestart(stageExe);
                ForceExit();
            }
            catch (Exception ex)
            {
                SendToUi(new { type = "updateError", message = ex.Message });
            }
        }

        private async void HandleUrlUpdateAsync(string dlUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dlUrl)) return;
                SendToUi(new { type = "updateProgress", message = "Скачивание обновления..." });
                string stageExe = await AppUpdater.StageFromUrlAsync(dlUrl);
                SendToUi(new { type = "updateProgress", message = "Установка и перезапуск..." });
                AppUpdater.LaunchSelfSwapAndRestart(stageExe);
                ForceExit();
            }
            catch (Exception ex)
            {
                SendToUi(new { type = "updateError", message = ex.Message });
            }
        }

        private void OpenRadialConverterNearCursor(List<string> explicitFiles, bool duringDrag = false)
        {
            if (_radialMenu == null || _radialMenu.IsDisposed) return;
            List<string> files = (explicitFiles != null && explicitFiles.Count > 0)
                ? explicitFiles
                : BrowserDropHandler.GetActiveExplorerOrClipboardFiles();
            Color acc = AuraTheme.Current.Primary;
            HashSet<string> disabledDom = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_engine.State.Settings.Converter != null && _engine.State.Settings.Converter.DisabledDomains != null)
            {
                foreach (string d in _engine.State.Settings.Converter.DisabledDomains) disabledDom.Add(d);
            }
            _radialMenu.ShowNearCursor(files, acc, duringDrag, disabledDom);
        }

        private void PushConverterInspection(List<string> paths)
        {
            if (paths == null) return;
            List<string> pathsCopy = new List<string>(paths);
            HashSet<string> disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_engine.State.Settings.Converter != null && _engine.State.Settings.Converter.DisabledDomains != null)
            {
                foreach (string d in _engine.State.Settings.Converter.DisabledDomains) disabled.Add(d);
            }
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<object> fileInfos = new List<object>();
                    List<string> valid = new List<string>();
                    foreach (string p in pathsCopy)
                    {
                        if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) continue;
                        valid.Add(p);
                        long sz = 0;
                        try { sz = new FileInfo(p).Length; } catch { }
                        string ext = ConversionGraph.NormalizeExt(p);
                        fileInfos.Add(new
                        {
                            path = p,
                            name = Path.GetFileName(p),
                            ext = ext.ToUpperInvariant(),
                            domain = ConversionGraph.GetDomain(ext),
                            bytes = sz
                        });
                    }
                    List<FormatTargetInfo> targets = ConversionGraph.GetRelevantTargets(valid, disabled, _engineMgr.IsReady);
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            SendToUi(new { type = "converterInspected", files = fileInfos, targets = targets });
                        }));
                    }
                }
                catch { }
            });
        }

        private void SendToUi(object payload)
        {
            if (!_uiReady || IsDisposed || _webView == null || _webView.IsDisposed || _webView.CoreWebView2 == null) return;
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(delegate { SendToUi(payload); })); } catch { }
                return;
            }
            try
            {
                string json = _json.Serialize(payload);
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch { }
        }

        private async void HibernateUiWebView()
        {
            if (_uiHibernated || this.Visible || IsDisposed) return;
            try
            {
                if (_webView != null && !_webView.IsDisposed && _webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
                    bool ok = await _webView.CoreWebView2.TrySuspendAsync();
                    _uiHibernated = ok;
                }
                System.Threading.ThreadPool.QueueUserWorkItem(delegate { Win32Desktop.TrimMemory(); });
            }
            catch (InvalidOperationException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            catch (Exception ex)
            {
                Program.LogError("HibernateUiWebView: " + ex);
            }
        }

        public void ShowFromTray()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowFromTray));
                return;
            }
            _userRequestedShow = true;
            StartMinimizedOnLaunch = false;
            this.ShowInTaskbar = true;
            if (_hibernateTimer != null) _hibernateTimer.Stop();
            try
            {
                if (_webView != null && !_webView.IsDisposed && _webView.CoreWebView2 != null)
                {
                    if (_uiHibernated || _webView.CoreWebView2.IsSuspended)
                    {
                        _webView.CoreWebView2.Resume();
                    }
                    _webView.CoreWebView2.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal;
                    _uiHibernated = false;
                }
            }
            catch (Exception ex)
            {
                Program.LogError("ShowFromTray Resume: " + ex);
            }

            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            // Ensure window is always on a currently connected monitor (e.g. after unplugging a 2nd/3rd monitor)
            try
            {
                Rectangle wa = Screen.FromHandle(this.Handle).WorkingArea;
                if (!wa.IntersectsWith(this.Bounds))
                {
                    this.Location = new Point(wa.Left + Math.Max(0, (wa.Width - this.Width) / 2), wa.Top + Math.Max(0, (wa.Height - this.Height) / 2));
                }
            }
            catch { }
            Opacity = 1.0;
            Win32Desktop.ForceForegroundWindow(this.Handle);
            TopMost = true;
            TopMost = false;
            BringToFront();
            Activate();
            if (_webView != null && !_webView.IsDisposed) _webView.Invalidate();
            _lastUiHidden = false;
            if (_telemetryTimer != null && !_telemetryTimer.Enabled) _telemetryTimer.Start();
            if (_uiReady)
            {
                SendToUi(new { type = "uiVisibility", hidden = false });
                PushFullState();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason != CloseReason.WindowsShutDown)
            {
                e.Cancel = true;
                Hide();
                _engine.ShowMinimizedBalloonOnce();
            }
        }

        private async void HandleWorkshopSearchAsync(string query, string source, int page, string quality)
        {
            try
            {
                List<WorkshopItem> items = await WorkshopService.SearchAllAsync(query, source, page, quality);
                if (!IsDisposed && _uiReady)
                {
                    SendToUi(new { type = "workshopResults", items = items, query = query, source = source, page = page });
                }
            }
            catch
            {
                if (!IsDisposed && _uiReady)
                    SendToUi(new { type = "workshopResults", items = new List<WorkshopItem>(), query = query, source = source, page = page });
            }
        }

        private async void HandleWorkshopDownloadAsync(string itemId, string title, string dlUrl, string fbUrl, string mediaType, int monIdx)
        {
            try
            {
                SendToUi(new { type = "workshopProgress", id = itemId, pct = 5 });
                string localPath = await WorkshopService.DownloadFileAsync(dlUrl, fbUrl, title, mediaType, delegate(int pct)
                {
                    try
                    {
                        if (!IsDisposed && _uiReady)
                            BeginInvoke(new Action(delegate { SendToUi(new { type = "workshopProgress", id = itemId, pct = pct }); }));
                    }
                    catch { }
                });
                if (!IsDisposed && !string.IsNullOrEmpty(localPath) && File.Exists(localPath))
                {
                    WallpaperItem wp = _engine.ImportLocalFile(localPath);
                    if (wp != null)
                    {
                        if (!string.IsNullOrWhiteSpace(title)) _engine.RenameWallpaper(wp.Id, title);
                        _engine.ApplyWallpaper(wp.Id, monIdx);
                    }
                    SendToUi(new { type = "workshopInstalled", id = itemId, title = title });
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && _uiReady)
                    SendToUi(new { type = "workshopError", id = itemId, message = ex.Message });
            }
        }

        private async void HandleAiUpscale4kAsync(string wallpaperId, string modelName, string targetRes, int monIdx)
        {
            try
            {
                WallpaperItem srcWp = _engine.State.Library.Find(x => x.Id == wallpaperId);
                if (srcWp == null || srcWp.Type != "image" || string.IsNullOrEmpty(srcWp.EntryPath) || !File.Exists(srcWp.EntryPath))
                {
                    if (!IsDisposed && _uiReady)
                        SendToUi(new { type = "aiUpscaleError", message = "Выберите статичные фото-обои" });
                    return;
                }

                SendToUi(new { type = "aiUpscaleStatus", status = "starting" });
                string outPath = await AiUpscalerService.UpscaleImageAsync(srcWp.EntryPath, modelName, targetRes, delegate(string st)
                {
                    try
                    {
                        if (!IsDisposed && _uiReady)
                            BeginInvoke(new Action(delegate { SendToUi(new { type = "aiUpscaleStatus", status = st }); }));
                    }
                    catch { }
                });

                if (!IsDisposed && !string.IsNullOrEmpty(outPath) && File.Exists(outPath))
                {
                    WallpaperItem newWp = _engine.ImportLocalFile(outPath);
                    if (newWp != null)
                    {
                        string resLabel = "4K";
                        if (targetRes == "1920x1080") resLabel = "1080p";
                        else if (targetRes == "2560x1440") resLabel = "2K";
                        else if (targetRes == "3440x1440") resLabel = "Ultrawide";
                        else if (targetRes == "5120x2880") resLabel = "5K";
                        else if (targetRes == "7680x4320") resLabel = "8K";
                        string baseTitle = string.IsNullOrWhiteSpace(srcWp.Title) ? "Wallpaper" : System.Text.RegularExpressions.Regex.Replace(srcWp.Title, @"\s*\((1080p|2K|Ultrawide|4K|5K|8K) AI\)$", "");
                        _engine.RenameWallpaper(newWp.Id, baseTitle + " (" + resLabel + " AI)");
                        _engine.ApplyWallpaper(newWp.Id, monIdx);
                        if (_uiReady)
                            SendToUi(new { type = "aiUpscaleDone", id = newWp.Id, title = newWp.Title });
                    }
                }
            }
            catch (Exception ex)
            {
                Program.LogError("HandleAiUpscale4kAsync: " + ex);
                if (!IsDisposed && _uiReady)
                    SendToUi(new { type = "aiUpscaleError", message = ex.Message });
            }
        }

        private void OpenWebCatalog(string url)
        {
            if (_catalogForm == null || _catalogForm.IsDisposed)
            {
                _catalogForm = new WebCatalogForm(_engine, url);
                _catalogForm.Show(this);
            }
            else
            {
                _catalogForm.Show();
                _catalogForm.WindowState = FormWindowState.Normal;
                _catalogForm.Activate();
                if (!string.IsNullOrWhiteSpace(url)) _catalogForm.NavigateTo(url);
            }
        }

        private void SetBootStatus(string text, float progress)
        {
            if (_bootOverlay != null && !_bootOverlay.IsDisposed)
            {
                _bootOverlay.SetStatus(text, progress);
            }
        }

        private void DismissBootOverlay()
        {
            if (_bootOverlay != null && !_bootOverlay.IsDisposed)
            {
                _bootOverlay.StopAnimation();
                Controls.Remove(_bootOverlay);
                _bootOverlay.Dispose();
                _bootOverlay = null;
            }
        }

        private void SyncGlobalHotkeys()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                UnregisterAllHotkeys();
                if (_engine.State.Settings.GlobalHotkeysEnabled)
                {
                    uint mods = Win32Desktop.MOD_CONTROL | Win32Desktop.MOD_ALT | Win32Desktop.MOD_NOREPEAT;
                    Win32Desktop.RegisterHotKey(this.Handle, 9001, mods, (uint)Keys.P);
                    Win32Desktop.RegisterHotKey(this.Handle, 9002, mods, (uint)Keys.M);
                    Win32Desktop.RegisterHotKey(this.Handle, 9003, mods, (uint)Keys.N);
                    Win32Desktop.RegisterHotKey(this.Handle, 9004, mods, (uint)Keys.R);
                    Win32Desktop.RegisterHotKey(this.Handle, 9005, mods, (uint)Keys.H);
                    Win32Desktop.RegisterHotKey(this.Handle, 9006, mods, (uint)Keys.T);
                }
            }
            catch { }
        }

        private void UnregisterAllHotkeys()
        {
            if (!IsHandleCreated) return;
            try
            {
                Win32Desktop.UnregisterHotKey(this.Handle, 9001);
                Win32Desktop.UnregisterHotKey(this.Handle, 9002);
                Win32Desktop.UnregisterHotKey(this.Handle, 9003);
                Win32Desktop.UnregisterHotKey(this.Handle, 9004);
                Win32Desktop.UnregisterHotKey(this.Handle, 9005);
                Win32Desktop.UnregisterHotKey(this.Handle, 9006);
            }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            // Remove standard Windows titlebar while preserving native Windows 11 DWM GPU minimize/maximize/snap animations!
            if (m.Msg == 0x0083 /* WM_NCCALCSIZE */ && m.WParam != IntPtr.Zero)
            {
                if (this.WindowState == FormWindowState.Maximized)
                {
                    Win32Desktop.NCCALCSIZE_PARAMS nc = (Win32Desktop.NCCALCSIZE_PARAMS)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam, typeof(Win32Desktop.NCCALCSIZE_PARAMS));
                    int pad = Win32Desktop.GetSystemMetrics(92 /* SM_CXPADDEDBORDER */);
                    int fx = Win32Desktop.GetSystemMetrics(32 /* SM_CXSIZEFRAME */) + pad;
                    int fy = Win32Desktop.GetSystemMetrics(33 /* SM_CYSIZEFRAME */) + pad;
                    nc.rgrc0.Left += fx;
                    nc.rgrc0.Top += fy;
                    nc.rgrc0.Right -= fx;
                    nc.rgrc0.Bottom -= fy;
                    System.Runtime.InteropServices.Marshal.StructureToPtr(nc, m.LParam, false);
                }
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 0x0005 /* WM_SIZE */ && _uiReady)
            {
                int szType = m.WParam.ToInt32();
                if (szType == 2 /* SIZE_MAXIMIZED */) SendToUi(new { type = "winMaxState", maximized = true });
                else if (szType == 0 /* SIZE_RESTORED */) SendToUi(new { type = "winMaxState", maximized = false });
            }
            if (_wakeMsg != 0 && m.Msg == (int)_wakeMsg)
            {
                ShowFromTray();
                return;
            }
            if (_radialIpcMsg != 0 && m.Msg == (int)_radialIpcMsg)
            {
                try
                {
                    string ipcFile = Path.Combine(ConfigStore.DataDir, "radial_ipc.txt");
                    List<string> rFiles = new List<string>();
                    if (File.Exists(ipcFile))
                    {
                        foreach (string line in File.ReadAllLines(ipcFile, Encoding.UTF8))
                        {
                            if (!string.IsNullOrWhiteSpace(line) && File.Exists(line.Trim())) rFiles.Add(line.Trim());
                        }
                        try { File.Delete(ipcFile); } catch { }
                    }
                    OpenRadialConverterNearCursor(rFiles);
                }
                catch { }
                return;
            }
            if (m.Msg == Win32Desktop.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 9001) _engine.ToggleGlobalPause();
                else if (id == 9002) _engine.ToggleGlobalMute();
                else if (id == 9003) _engine.NextWallpaper();
                else if (id == 9004) _engine.RandomWallpaper();
                else if (id == 9005 && _engine.DesktopShell != null) { _engine.DesktopShell.ToggleQuickHide(); PushFullState(); }
                else if (id == 9006)
                {
                    DesktopShellSettings shHk = _engine.State.Settings.DesktopShell;
                    TwmService.TileOpenWindows(shHk.Twm, shHk.TopBar.Enabled ? shHk.TopBar.HeightPx + 10 : 0, shHk.Dock.Enabled ? shHk.Dock.IconSize + 44 : 0);
                }
                return;
            }
            base.WndProc(ref m);
        }

        public void ForceExit()
        {
            _allowExit = true;
            if (_onThemeChanged != null)
            {
                AuraTheme.ThemeChanged -= _onThemeChanged;
                _onThemeChanged = null;
            }
            try { ShellNative.SetWindowsTaskbarVisible(true); } catch { }
            UnregisterAllHotkeys();
            if (_watchdogTimer != null) _watchdogTimer.Dispose();
            if (_telemetryTimer != null) _telemetryTimer.Dispose();
            if (_hibernateTimer != null) _hibernateTimer.Dispose();
            if (_radialMenu != null && !_radialMenu.IsDisposed) { try { _radialMenu.Close(); _radialMenu.Dispose(); } catch { } }
            DismissBootOverlay();
            try { _engine.Dispose(); } catch { }
            try { ShellNative.SetWindowsTaskbarVisible(true); } catch { }
            Application.Exit();
        }
    }

    internal class BootOverlayControl : Control
    {
        private Timer _animTimer;
        private float _angle = 0f;
        private float _pulse = 0f;
        private float _progress = 0.15f;
        private float _displayProgress = 0.05f;
        private string _status = "ЗАПУСК ЯДРА AURAWALL...";
        private readonly SolidBrush _bgBrush = new SolidBrush(Color.FromArgb(2, 4, 10));
        private readonly Font _titleFont = new Font("Segoe UI", 17f, FontStyle.Bold);
        private readonly SolidBrush _titleBrush = new SolidBrush(Color.FromArgb(238, 241, 245, 249));
        private readonly Font _subFont = new Font("Consolas", 9.5f);
        private readonly SolidBrush _subBrush = new SolidBrush(Color.FromArgb(165, 56, 189, 248));
        private readonly StringFormat _centerFmt = new StringFormat { Alignment = StringAlignment.Center };
        private readonly ColorBlend _lineBlend;
        private readonly Color[] _surroundTransparent = new Color[] { Color.Transparent };

        public BootOverlayControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(5, 8, 17);

            _lineBlend = new ColorBlend();
            _lineBlend.Colors = new Color[] { Color.Transparent, Color.FromArgb(220, 56, 189, 248), Color.FromArgb(255, 224, 242, 254), Color.FromArgb(220, 56, 189, 248), Color.Transparent };
            _lineBlend.Positions = new float[] { 0f, 0.28f, 0.5f, 0.72f, 1f };

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += delegate
            {
                _angle = (_angle + 4.2f) % 360f;
                _pulse += 0.08f;
                _displayProgress += (_progress - _displayProgress) * 0.12f;
                Invalidate();
            };
            _animTimer.Start();
        }

        public void SetStatus(string text, float progress)
        {
            _status = (text ?? "").ToUpperInvariant();
            _progress = Math.Max(0f, Math.Min(1f, progress));
        }

        public void StopAnimation()
        {
            if (_animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _animTimer = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnimation();
                _bgBrush.Dispose();
                _titleFont.Dispose();
                _titleBrush.Dispose();
                _subFont.Dispose();
                _subBrush.Dispose();
                _centerFmt.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int cx = w / 2;
            int cy = h / 2;

            // Deep obsidian void matching HTML Optical Horizon Aperture (#02040a)
            g.FillRectangle(_bgBrush, 0, 0, w, h);

            // Subtle ambient radial halo at horizon center
            int glowW = Math.Max(320, (int)(w * 0.42f));
            int glowH = 140;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - glowW / 2, cy - glowH / 2, glowW, glowH);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    int alpha = 28 + (int)(Math.Sin(_pulse) * 10);
                    pgb.CenterColor = Color.FromArgb(Math.Max(12, alpha), 56, 189, 248);
                    pgb.SurroundColors = _surroundTransparent;
                    g.FillPath(pgb, gp);
                }
            }

            // Expanding optical horizon laser line
            int lineW = Math.Max(80, (int)(Math.Min(w * 0.52f, 520f) * Math.Min(1f, _displayProgress * 1.15f + 0.15f)));
            int lineX = cx - lineW / 2;
            using (LinearGradientBrush hBrush = new LinearGradientBrush(
                new Rectangle(lineX, cy - 1, lineW, 2),
                Color.Transparent, Color.Transparent, 0f))
            {
                hBrush.InterpolationColors = _lineBlend;
                g.FillRectangle(hBrush, lineX, cy - 1, lineW, 2);
            }

            // Minimal wordmark above horizon
            g.DrawString("A U R A W A L L", _titleFont, _titleBrush, cx, cy - 42, _centerFmt);

            // Minimal HUD telemetry below horizon
            g.DrawString(_status, _subFont, _subBrush, cx, cy + 16, _centerFmt);
        }
    }
}
