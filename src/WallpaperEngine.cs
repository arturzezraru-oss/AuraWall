using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace AuraWall
{
    public class WallpaperEngine : IDisposable
    {
        public AppStateData State { get; private set; }
        public CoreWebView2Environment WebViewEnv { get; private set; }
        public List<WallpaperHostForm> Hosts { get; private set; }

        private AudioLoopback _audio;
        private Timer _tickTimer;
        private Timer _ruleTimer;
        private Timer _playlistTimer;
        private DesktopShellService _desktopShell;
        public DesktopShellService DesktopShell { get { return _desktopShell; } }
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly StringBuilder _audioJsonSb = new StringBuilder(384);
        private readonly Random _rng = new Random();

        private Point _lastCursor;
        private DateTime _lastMousePush = DateTime.MinValue;
        private bool _wasAudioSilent = true;
        private bool _lastMouseDown;
        private DateTime _lastPlaylistSwitch = DateTime.UtcNow;
        private int _playlistPos = 0;
        private int _lastDayNightPhase = -1; // 1 = day, 0 = night
        private string _activeAppRuleProc = "";
        private string _preRuleWallpaperId = "";
        private Form _cinemaForm;
        private Point _cinemaStartCursor;

        private Dictionary<int, bool> _lastPaused = new Dictionary<int, bool>();
        private Dictionary<int, bool> _lastMuted = new Dictionary<int, bool>();
        private volatile bool _isSessionLocked;
        private volatile bool _isSuspended;
        private volatile bool _allHostsPaused;
        private int _pollMwBusy;
        private int _pollSysBusy;
        private volatile bool _disposed;

        public event Action OnStateChanged;
        public event Action OnShowMainWindow;
        public event Action OnExitRequested;

        private bool _dataLoaded;
        private string _lastNpTrack = "";
        private string _lastNpSource = "";
        private int _lastNpPosSec = 0;
        private int _lastNpDurSec = 0;
        private System.Drawing.Bitmap _lastNpThumb = null;
        private DateTime _lastNpSeenUtc = DateTime.MinValue;
        private DateTime _lastAudioActiveUtc = DateTime.MinValue;
        private bool _browserPausedHint = false;
        private DateTime _browserHintUntilUtc = DateTime.MinValue;
        private string _lastMwJsonSent = "";
        private string _lastStatsJsonSent = "";

        public string CurrentTrack { get { return _lastNpTrack; } }
        public string CurrentTrackSource { get { return _lastNpSource; } }
        public int CurrentMediaPositionSec { get { return _lastNpPosSec; } }
        public int CurrentMediaDurationSec { get { return _lastNpDurSec; } }
        public System.Drawing.Bitmap CurrentMediaThumbnail { get { return _lastNpThumb; } }
        public string CurrentWeatherShort { get { return _weatherHasData ? (_weatherIcon + " " + (_weatherTempC > 0 ? "+" : "") + Math.Round(_weatherTempC) + "°C") : ""; } }
        public void RequestShowMainWindow() { if (OnShowMainWindow != null) OnShowMainWindow(); }
        public void RequestExit() { if (OnExitRequested != null) OnExitRequested(); }

        public WallpaperEngine()
        {
            Hosts = new List<WallpaperHostForm>();
            State = new AppStateData();
        }

        public System.Threading.Tasks.Task InitializeDataAsync()
        {
            if (_dataLoaded) return System.Threading.Tasks.Task.FromResult(true);
            return System.Threading.Tasks.Task.Run(delegate
            {
                AppStateData loaded = ConfigStore.Load();
                State = loaded;
                MergeBuiltInPresets();
                EnsureDefaultPlaylist();
                ApplyThemeUnified(State.Settings != null ? State.Settings.UiTheme : "violet", false);
                _dataLoaded = true;
            });
        }

        private static bool IsMojibake(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return s.IndexOf("Р ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Р\u00A0", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("РЎ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Р’", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("РІ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("вЂ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("СЃ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Рµ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Р°", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Рё", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Рѕ", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Р»", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("в„–", StringComparison.Ordinal) >= 0 ||
                   s.IndexOf("Ð", StringComparison.Ordinal) >= 0;
        }

        private static string RepairMojibake(string s, string fallback)
        {
            if (string.IsNullOrEmpty(s) || !IsMojibake(s)) return s;
            try
            {
                Encoding cp1251 = Encoding.GetEncoding(1251);
                string cur = s;
                for (int pass = 0; pass < 3; pass++)
                {
                    if (!IsMojibake(cur)) return cur;
                    byte[] raw = cp1251.GetBytes(cur);
                    string decoded = Encoding.UTF8.GetString(raw);
                    if (string.IsNullOrEmpty(decoded) || decoded.IndexOf('\uFFFD') >= 0) break;
                    cur = decoded;
                }
                if (!IsMojibake(cur)) return cur;
            }
            catch { }
            return fallback;
        }

        private void MergeBuiltInPresets()
        {
            List<WallpaperItem> builtIns = PresetGenerator.EnsureBuiltInPresets();
            foreach (WallpaperItem b in builtIns)
            {
                WallpaperItem existing = State.Library.FirstOrDefault(x => x.Id == b.Id);
                if (existing == null)
                {
                    State.Library.Add(b);
                }
                else
                {
                    existing.Title = b.Title;
                    existing.Category = b.Category;
                    existing.Author = b.Author;
                    existing.Description = b.Description;
                    existing.EntryPath = b.EntryPath;
                    existing.ParamSchema = b.ParamSchema;
                    existing.IsAudioReactive = b.IsAudioReactive;
                    if (existing.Params == null) existing.Params = b.Params;
                }
            }

            if (State.Settings.MonitorWallpapers.Count == 0 && State.Library.Count > 0)
            {
                State.Settings.MonitorWallpapers["0"] = State.Library[0].Id;
            }

            // Upgrade any already-imported video/image wallpapers with the new v4.0 effects schema + repair mojibake text
            foreach (WallpaperItem w in State.Library)
            {
                string defCat = w.Type == "video" ? "Видео" : (w.Type == "image" ? "Изображения" : (w.Type == "url" ? "Веб" : "Шейдеры"));
                w.Category = RepairMojibake(w.Category, defCat);
                w.Author = RepairMojibake(w.Author, "Локальный файл");
                w.Description = RepairMojibake(w.Description, w.Type == "video" ? "Локальный видеофайл" : (w.Type == "image" ? "Локальное изображение" : ""));
                if (IsMojibake(w.Title))
                {
                    string fallbackTitle = !string.IsNullOrEmpty(w.EntryPath) ? Path.GetFileNameWithoutExtension(w.EntryPath) : "Обои";
                    w.Title = RepairMojibake(w.Title, fallbackTitle);
                }
                if (w.Type == "video" || w.Type == "image")
                {
                    w.IsAudioReactive = true;
                    w.ParamSchema = BuildMediaParamSchema(w.Type == "video");
                    if (w.Params == null) w.Params = new Dictionary<string, object>();
                    EnsureDefaultMediaParams(w.Params, w.Type == "video");
                }
                if (w.Params != null)
                {
                    List<string> pKeys = new List<string>(w.Params.Keys);
                    foreach (string pk in pKeys)
                    {
                        string sv = w.Params[pk] as string;
                        if (!string.IsNullOrEmpty(sv) && IsMojibake(sv))
                        {
                            string defVal = pk == "upscale" ? "Выкл" : (pk == "focusMode" || pk == "particleEffect" ? "Нет" : "");
                            w.Params[pk] = RepairMojibake(sv, defVal);
                        }
                    }
                }
            }
            if (State.Settings != null && State.Settings.DesktopShell != null)
            {
                if (State.Settings.DesktopShell.Dock != null && State.Settings.DesktopShell.Dock.Items != null)
                {
                    foreach (DockItemConfig di in State.Settings.DesktopShell.Dock.Items)
                    {
                        if (IsMojibake(di.Title)) di.Title = RepairMojibake(di.Title, "App");
                        if (IsMojibake(di.IconGlyph)) di.IconGlyph = "◈";
                    }
                }
                if (State.Settings.DesktopShell.Containers != null)
                {
                    foreach (DesktopContainer c in State.Settings.DesktopShell.Containers)
                    {
                        if (IsMojibake(c.Title)) c.Title = RepairMojibake(c.Title, "Apps");
                    }
                }
            }
            if (State.Playlists != null)
            {
                foreach (Playlist pl in State.Playlists)
                {
                    pl.Name = RepairMojibake(pl.Name, "Избранное слайд-шоу");
                }
            }
            ConfigStore.Save(State);
        }

        private static List<ParamDef> BuildMediaParamSchema(bool isVideo)
        {
            List<ParamDef> list = new List<ParamDef>
            {
                new ParamDef { Key = "upscale", Label = "GPU Апскейл (AMD CAS)", Type = "select", DefaultValue = "Выкл", Options = new List<string> { "Выкл", "Чёткость (AMD CAS)", "Ультра (Аниме / Детали)" } },
                new ParamDef { Key = "upscaleStrength", Label = "Сила апскейла (%)", Type = "range", Min = 15, Max = 100, Step = 5, DefaultValue = 65 },
                new ParamDef { Key = "focusMode", Label = "Выборочный блюр (Фокус)", Type = "select", DefaultValue = "Нет", Options = new List<string> { "Нет", "Радиальный (Tilt-Shift)", "Линейный градиент", "Умный фокус (Центр)", "Своя кисть (Маска)" } },
                new ParamDef { Key = "focusBlurType", Label = "Алгоритм блюра", Type = "select", DefaultValue = "Gaussian", Options = new List<string> { "Gaussian", "Bokeh (Блики)" } },
                new ParamDef { Key = "focusBlurRadius", Label = "Радиус фокуса (px)", Type = "range", Min = 0, Max = 60, Step = 2, DefaultValue = 18 },
                new ParamDef { Key = "focusRadius", Label = "Размер зоны фокуса (%)", Type = "range", Min = 10, Max = 80, Step = 2, DefaultValue = 36 },
                new ParamDef { Key = "focusFeather", Label = "Мягкость краёв (%)", Type = "range", Min = 5, Max = 50, Step = 2, DefaultValue = 22 },
                new ParamDef { Key = "focusCenterX", Label = "Центр фокуса X (%)", Type = "range", Min = 0, Max = 100, Step = 2, DefaultValue = 50 },
                new ParamDef { Key = "focusCenterY", Label = "Центр фокуса Y (%)", Type = "range", Min = 0, Max = 100, Step = 2, DefaultValue = 50 },
                new ParamDef { Key = "focusSmartTrigger", Label = "Умный триггер блюра", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "particleEffect", Label = "Погода / Частицы", Type = "select", DefaultValue = "Нет", Options = new List<string> { "Нет", "Снег", "Дождь", "Искры", "Светлячки", "Сакура" } },
                new ParamDef { Key = "parallax", Label = "3D Параллакс от мыши", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "parallaxStrength", Label = "Сила параллакса", Type = "range", Min = 5, Max = 45, Step = 1, DefaultValue = 22 },
                new ParamDef { Key = "audioPulse", Label = "Аудио-пульс (бас)", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "audioBars", Label = "Неоновый эквалайзер", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "audioGlitch", Label = "RGB-глитч под бас", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "vignette", Label = "Виньетка (%)", Type = "range", Min = 0, Max = 80, Step = 5, DefaultValue = 0 },
                new ParamDef { Key = "scanlines", Label = "Кибер-сканлайны (CRT)", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "flipX", Label = "Отразить по горизонтали", Type = "toggle", DefaultValue = false },
                new ParamDef { Key = "hue", Label = "Сдвиг оттенка (°)", Type = "range", Min = 0, Max = 360, Step = 5, DefaultValue = 0 },
                new ParamDef { Key = "brightness", Label = "Яркость (%)", Type = "range", Min = 20, Max = 180, Step = 5, DefaultValue = 100 },
                new ParamDef { Key = "contrast", Label = "Контраст (%)", Type = "range", Min = 50, Max = 180, Step = 5, DefaultValue = 100 },
                new ParamDef { Key = "saturation", Label = "Насыщенность (%)", Type = "range", Min = 0, Max = 200, Step = 5, DefaultValue = 100 },
                new ParamDef { Key = "blur", Label = "Размытие (px)", Type = "range", Min = 0, Max = 24, Step = 1, DefaultValue = 0 },
                new ParamDef { Key = "fit", Label = "Масштабирование", Type = "select", DefaultValue = "cover", Options = new List<string> { "cover", "contain", "fill" } },
                new ParamDef { Key = "zoom", Label = "Зум / Кадрирование (%)", Type = "range", Min = 100, Max = 160, Step = 2, DefaultValue = 100 },
                new ParamDef { Key = "showClock", Label = "Мини-часы поверх", Type = "toggle", DefaultValue = false }
            };
            if (isVideo)
            {
                list.Add(new ParamDef { Key = "speed", Label = "Скорость видео", Type = "range", Min = 0.25, Max = 2.0, Step = 0.05, DefaultValue = 1.0 });
                list.Add(new ParamDef { Key = "volume", Label = "Громкость (%)", Type = "range", Min = 0, Max = 100, Step = 5, DefaultValue = 0 });
            }
            return list;
        }

        private static void EnsureDefaultMediaParams(Dictionary<string, object> p, bool isVideo)
        {
            if (!p.ContainsKey("upscale")) p["upscale"] = "Выкл";
            if (!p.ContainsKey("upscaleStrength")) p["upscaleStrength"] = 65;
            if (!p.ContainsKey("focusMode")) p["focusMode"] = "Нет";
            if (!p.ContainsKey("focusBlurType")) p["focusBlurType"] = "Gaussian";
            if (!p.ContainsKey("focusBlurRadius")) p["focusBlurRadius"] = 18;
            if (!p.ContainsKey("focusRadius")) p["focusRadius"] = 36;
            if (!p.ContainsKey("focusFeather")) p["focusFeather"] = 22;
            if (!p.ContainsKey("focusCenterX")) p["focusCenterX"] = 50;
            if (!p.ContainsKey("focusCenterY")) p["focusCenterY"] = 50;
            if (!p.ContainsKey("focusSmartTrigger")) p["focusSmartTrigger"] = false;
            if (!p.ContainsKey("particleEffect")) p["particleEffect"] = "Нет";
            if (!p.ContainsKey("parallax")) p["parallax"] = false;
            if (!p.ContainsKey("parallaxStrength")) p["parallaxStrength"] = 22;
            if (!p.ContainsKey("audioPulse")) p["audioPulse"] = false;
            if (!p.ContainsKey("audioBars")) p["audioBars"] = false;
            if (!p.ContainsKey("audioGlitch")) p["audioGlitch"] = false;
            if (!p.ContainsKey("vignette")) p["vignette"] = 0;
            if (!p.ContainsKey("scanlines")) p["scanlines"] = false;
            if (!p.ContainsKey("flipX")) p["flipX"] = false;
            if (!p.ContainsKey("hue")) p["hue"] = 0;
            if (!p.ContainsKey("fit")) p["fit"] = "cover";
            if (!p.ContainsKey("zoom")) p["zoom"] = 100;
            if (!p.ContainsKey("brightness")) p["brightness"] = 100;
            if (!p.ContainsKey("contrast")) p["contrast"] = 100;
            if (!p.ContainsKey("saturation")) p["saturation"] = 100;
            if (!p.ContainsKey("blur")) p["blur"] = 0;
            if (!p.ContainsKey("showClock")) p["showClock"] = false;
            if (isVideo)
            {
                if (!p.ContainsKey("speed")) p["speed"] = 1.0;
                if (!p.ContainsKey("volume")) p["volume"] = 0;
            }
        }

        private void EnsureDefaultPlaylist()
        {
            if (State.Playlists.Count == 0)
            {
                Playlist pl = new Playlist
                {
                    Id = "pl_default",
                    Name = "Избранное слайд-шоу",
                    IntervalSeconds = 180,
                    Shuffle = false,
                    WallpaperIds = State.Library.Take(4).Select(x => x.Id).ToList()
                };
                State.Playlists.Add(pl);
                State.Settings.ActivePlaylistId = pl.Id;
                ConfigStore.Save(State);
            }
        }

        public async System.Threading.Tasks.Task InitEnvironmentAsync()
        {
            if (WebViewEnv != null) return;
            CoreWebView2EnvironmentOptions opts = new CoreWebView2EnvironmentOptions(
                "--allow-file-access-from-files --autoplay-policy=no-user-gesture-required " +
                "--enable-gpu-rasterization --enable-accelerated-2d-canvas --enable-zero-copy --ignore-gpu-blocklist " +
                "--disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding " +
                "--disable-features=CalculateNativeWinOcclusion " +
                "--js-flags=--max-old-space-size=128 --renderer-process-limit=1 --disable-speech-api --disable-notifications " +
                "--disable-background-networking --disable-component-update --disable-extensions --disable-sync");
            bool needFallback = false;
            try
            {
                string udf = Path.Combine(ConfigStore.DataDir, "WebView2_Wall");
                if (!Directory.Exists(udf)) Directory.CreateDirectory(udf);
                WebViewEnv = await CoreWebView2Environment.CreateAsync(null, udf, opts);
            }
            catch (Exception ex)
            {
                Program.LogError("InitEnvironmentAsync primary failed, retrying in TEMP: " + ex.Message);
                needFallback = true;
            }
            if (needFallback && WebViewEnv == null)
            {
                string fallbackUdf = Path.Combine(Path.GetTempPath(), "AuraWall_WebView2_Wall");
                if (!Directory.Exists(fallbackUdf)) Directory.CreateDirectory(fallbackUdf);
                WebViewEnv = await CoreWebView2Environment.CreateAsync(null, fallbackUdf, opts);
            }
        }

        private bool _balloonShown;
        private bool _hostsStarted;
        private bool _audioSuspendedByPause;
        private int _watchdogCounter;
        private int _sysHudCounter;
        private string _cachedWeatherText = "";
        private string _cachedWeatherCity = "";
        private string _weatherCityResolved = "";
        private double _weatherTempC = 0;
        private int _weatherHumidity = 0;
        private double _weatherWindKmh = 0;
        private string _weatherDesc = "";
        private int _weatherCode = 0;
        private string _weatherIcon = "";
        private bool _weatherHasData = false;
        private DateTime _lastWeatherFetchUtc = DateTime.MinValue;
        private bool _fetchingWeather;
        private DateTime _lastAutoTrimUtc = DateTime.UtcNow;

        public void EnsureTray()
        {
            if (_trayIcon == null) SetupTray();
        }

        public void ShowMinimizedBalloonOnce()
        {
            if (_balloonShown || _trayIcon == null) return;
            _balloonShown = true;
            try
            {
                _trayIcon.ShowBalloonTip(2500, "AuraWall работает в фоне", "Обои продолжают работать. Нажмите на иконку в трее, чтобы открыть студию.", ToolTipIcon.None);
            }
            catch { }
        }

        public void StartHostsAndTimers()
        {
            if (_hostsStarted) return;
            _hostsStarted = true;
            EnsureTray();
            SpawnMonitorHosts();

            _audio = new AudioLoopback();
            if (State.Settings.AudioReactiveEnabled)
            {
                _audio.Start();
            }

            _tickTimer = new Timer { Interval = 33 };
            _tickTimer.Tick += TickTimer_Tick;
            _tickTimer.Start();

            _ruleTimer = new Timer { Interval = 1000 };
            _ruleTimer.Tick += RuleTimer_Tick;
            _ruleTimer.Start();

            _playlistTimer = new Timer { Interval = 1000 };
            _playlistTimer.Tick += PlaylistTimer_Tick;
            _playlistTimer.Start();

            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;

            ApplyAutostart(State.Settings.StartWithWindows);
            _desktopShell = new DesktopShellService(this);
            _desktopShell.Initialize();
        }

        private DateTime _engineStartUtc = DateTime.UtcNow;
        private DateTime _lastDisplayChangeUtc = DateTime.MinValue;
        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            try
            {
                if ((DateTime.UtcNow - _engineStartUtc).TotalSeconds < 5.0) return;
                if ((DateTime.UtcNow - _lastDisplayChangeUtc).TotalSeconds < 2.5) return;
                _lastDisplayChangeUtc = DateTime.UtcNow;
                if (Hosts.Count > 0 && Hosts[0] != null && !Hosts[0].IsDisposed)
                {
                    Hosts[0].BeginInvoke(new Action(delegate
                    {
                        SpawnMonitorHosts();
                        if (OnStateChanged != null) OnStateChanged();
                    }));
                }
            }
            catch { }
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.ConsoleDisconnect)
                _isSessionLocked = true;
            else if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect)
                _isSessionLocked = false;
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend) _isSuspended = true;
            else if (e.Mode == PowerModes.Resume) _isSuspended = false;
        }

        private void SetupTray()
        {
            if (_trayIcon != null)
            {
                try { _trayIcon.Visible = false; _trayIcon.ContextMenuStrip = null; _trayIcon.Dispose(); } catch { }
                _trayIcon = null;
            }
            if (_trayMenu != null && !_trayMenu.IsDisposed)
            {
                try { _trayMenu.Dispose(); } catch { }
                _trayMenu = null;
            }
            _trayIcon = new NotifyIcon();
            _trayIcon.Text = "AuraWall";
            try { _trayIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { _trayIcon.Icon = SystemIcons.Application; }
            _trayIcon.Visible = true;
            DateTime lastTrayOpen = DateTime.MinValue;
            Action triggerShow = delegate
            {
                if ((DateTime.UtcNow - lastTrayOpen).TotalMilliseconds < 300) return;
                lastTrayOpen = DateTime.UtcNow;
                if (OnShowMainWindow != null) OnShowMainWindow();
            };
            _trayIcon.MouseUp += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) triggerShow();
            };
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) triggerShow();
            };
            _trayIcon.DoubleClick += delegate { triggerShow(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            _trayMenu = menu;
            menu.ShowImageMargin = false;
            menu.BackColor = Color.FromArgb(11, 17, 32);
            menu.ForeColor = Color.FromArgb(241, 245, 249);
            menu.Font = new Font("Segoe UI", 9.5f);
            menu.Padding = new Padding(4, 6, 4, 6);
            menu.Renderer = new DarkTrayRenderer();
            menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs ce)
            {
                if (menu.IsDisposed || menu.Disposing) { ce.Cancel = true; return; }
                try
                {
                    Win32Desktop.EnableDarkTitleBar(menu.Handle);
                    Win32Desktop.EnableRoundedCorners(menu.Handle);
                }
                catch { }
            };

            ToolStripMenuItem miOpen = new ToolStripMenuItem("◈  Открыть AuraWall", null, delegate { if (OnShowMainWindow != null) OnShowMainWindow(); });
            miOpen.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            miOpen.ForeColor = Color.FromArgb(56, 189, 248);
            menu.Items.Add(miOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("⏸  Пауза / Продолжить", null, delegate { ToggleGlobalPause(); });
            menu.Items.Add("🔊  Без звука / Вкл. звук", null, delegate { ToggleGlobalMute(); });
            menu.Items.Add("⏭  Следующие обои", null, delegate { NextWallpaper(); });
            menu.Items.Add("🎲  Случайные обои", null, delegate { RandomWallpaper(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("⏮  Трек: Предыдущий", null, delegate { MediaPrev(); });
            menu.Items.Add("⏯  Трек: Пауза / Играть", null, delegate { MediaPlayPause(); });
            menu.Items.Add("⏭  Трек: Следующий", null, delegate { MediaNext(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("◈  Системный HUD (CPU/RAM)", null, delegate
            {
                if (State.Settings.Clock == null) State.Settings.Clock = new ClockSettings();
                State.Settings.Clock.SystemHudEnabled = !State.Settings.Clock.SystemHudEnabled;
                UpdateClockSettings(State.Settings.Clock);
            });
            menu.Items.Add("◐  Ночное затемнение", null, delegate
            {
                if (State.Settings.Clock == null) State.Settings.Clock = new ClockSettings();
                State.Settings.Clock.DimmerStrength = State.Settings.Clock.DimmerStrength > 0 ? 0 : 40;
                UpdateClockSettings(State.Settings.Clock);
            });
            menu.Items.Add("📂  Папка загрузок", null, delegate
            {
                try { System.Diagnostics.Process.Start("explorer.exe", ConfigStore.DownloadsDir); } catch { }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("🖥  Перепривязать рабочий стол", null, delegate { ReattachAll(); });

            ToolStripMenuItem miExit = new ToolStripMenuItem("✕  Выход", null, delegate { if (OnExitRequested != null) OnExitRequested(); });
            miExit.ForeColor = Color.FromArgb(253, 164, 175);
            menu.Items.Add(miExit);

            foreach (ToolStripItem it in menu.Items)
            {
                if (it is ToolStripMenuItem) it.Padding = new Padding(8, 5, 16, 5);
            }

            _trayIcon.ContextMenuStrip = menu;
        }

        public void SpawnMonitorHosts()
        {
            if (_tickTimer != null) _tickTimer.Stop();
            if (_ruleTimer != null) _ruleTimer.Stop();

            foreach (WallpaperHostForm h in Hosts)
            {
                if (h != null && !h.IsDisposed) h.Close();
            }
            Hosts.Clear();
            _lastPaused.Clear();
            _lastMuted.Clear();

            Screen[] screens = Win32Desktop.GetOrderedScreens();
            for (int i = 0; i < screens.Length; i++)
            {
                Screen scr = screens[i];
                WallpaperHostForm host = new WallpaperHostForm(scr, i);
                host.Show();

                string key = State.Settings.SpanMonitors ? "0" : i.ToString();
                string wpId = null;
                if (!State.Settings.MonitorWallpapers.TryGetValue(key, out wpId))
                {
                    State.Settings.MonitorWallpapers.TryGetValue("0", out wpId);
                }

                WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == wpId) ?? State.Library.FirstOrDefault();
                host.OnWidgetAction += delegate(string act, double xPct, double yPct)
                {
                    if (act == "mediaPrev") MediaPrev();
                    else if (act == "mediaPlayPause") MediaPlayPause();
                    else if (act == "mediaNext") MediaNext();
                    else if (act == "move:np" && State.Settings.Clock != null)
                    {
                        State.Settings.Clock.NowPlayingX = Math.Round(Math.Max(0, Math.Min(98, xPct)), 1);
                        State.Settings.Clock.NowPlayingY = Math.Round(Math.Max(0, Math.Min(96, yPct)), 1);
                        ConfigStore.SaveDebounced(State);
                        if (OnStateChanged != null) OnStateChanged();
                    }
                    else if (act == "move:wth" && State.Settings.Clock != null)
                    {
                        State.Settings.Clock.WeatherX = Math.Round(Math.Max(0, Math.Min(98, xPct)), 1);
                        State.Settings.Clock.WeatherY = Math.Round(Math.Max(0, Math.Min(96, yPct)), 1);
                        ConfigStore.SaveDebounced(State);
                        if (OnStateChanged != null) OnStateChanged();
                    }
                };
                host.InitializeAsync(
                    WebViewEnv,
                    item,
                    State.Settings.GlobalPause,
                    State.Settings.GlobalMute,
                    State.Settings.FpsLimit,
                    State.Settings.Clock,
                    State.Settings.TransitionStyle);

                Hosts.Add(host);
            }

            _allHostsPaused = State.Settings.GlobalPause;
            if (_tickTimer != null && !_allHostsPaused) _tickTimer.Start();
            if (_ruleTimer != null) _ruleTimer.Start();
        }

        private static bool HostNeedsAudio(WallpaperHostForm h, bool globalVis)
        {
            if (h == null || h.IsDisposed || h.IsPaused || h.CurrentWallpaper == null) return false;
            if (globalVis) return true;
            WallpaperItem cw = h.CurrentWallpaper;
            if (cw.Type == "video" || cw.Type == "image")
            {
                if (cw.Params != null)
                {
                    object v;
                    if ((cw.Params.TryGetValue("audioPulse", out v) && Convert.ToBoolean(v)) ||
                        (cw.Params.TryGetValue("audioBars", out v) && Convert.ToBoolean(v)) ||
                        (cw.Params.TryGetValue("audioGlitch", out v) && Convert.ToBoolean(v)))
                        return true;
                }
                return false;
            }
            return cw.IsAudioReactive || cw.Type == "web" || cw.Type == "scene";
        }

        private static bool HostNeedsMouse(WallpaperHostForm h, bool hasGlobalCursorFx, bool hasInteractiveWidget)
        {
            if (h == null || h.IsDisposed || h.IsPaused) return false;
            if (hasGlobalCursorFx || hasInteractiveWidget) return true;
            WallpaperItem cw = h.CurrentWallpaper;
            if (cw == null) return false;
            if (cw.Type == "video" || cw.Type == "image")
            {
                object pv;
                return cw.Params != null && cw.Params.TryGetValue("parallax", out pv) && Convert.ToBoolean(pv);
            }
            return true;
        }

        private void TickTimer_Tick(object sender, EventArgs e)
        {
            if (_allHostsPaused || _isSessionLocked || _isSuspended || Hosts.Count == 0) return;
            try
            {
                ClockSettings clk = State.Settings.Clock;
                bool globalVis = clk != null && clk.VisualizerEnabled;

                // 1. Audio spectrum broadcast (zero-alloc StringBuilder + skip completely when silent or no reactive host)
                if (State.Settings.AudioReactiveEnabled && _audio != null && _audio.IsActive)
                {
                    bool anyAudioHost = false;
                    for (int i = 0; i < Hosts.Count; i++)
                    {
                        if (HostNeedsAudio(Hosts[i], globalVis)) { anyAudioHost = true; break; }
                    }

                    float latestPeak = _audio.GetLatestPeak();
                    bool isCurrentlySilent = latestPeak < 0.002f;
                    if (!isCurrentlySilent) _lastAudioActiveUtc = DateTime.UtcNow;

                    if (anyAudioHost && (!isCurrentlySilent || !_wasAudioSilent))
                    {
                        bool isSilent;
                        string audioJson = _audio.FormatLatestJson((float)State.Settings.AudioSensitivity, _audioJsonSb, out isSilent);
                        _wasAudioSilent = isSilent;
                        if (!isSilent) _lastAudioActiveUtc = DateTime.UtcNow;

                        for (int i = 0; i < Hosts.Count; i++)
                        {
                            WallpaperHostForm h = Hosts[i];
                            if (HostNeedsAudio(h, globalVis)) h.PushAudio(audioJson);
                        }
                    }
                }

                // 2. Smooth mouse cursor forwarding (zero Win32/IPC work if no active host is mouse-reactive)
                bool hasGlobalCursorFx = clk != null &&
                    !string.IsNullOrEmpty(clk.CursorEffect) &&
                    !clk.CursorEffect.Equals("none", StringComparison.OrdinalIgnoreCase);
                bool hasInteractiveWidget = clk != null &&
                    (clk.NowPlayingEnabled || clk.WeatherEnabled);

                bool anyMouseHost = _lastMouseDown;
                if (!anyMouseHost)
                {
                    for (int i = 0; i < Hosts.Count; i++)
                    {
                        if (HostNeedsMouse(Hosts[i], hasGlobalCursorFx, hasInteractiveWidget)) { anyMouseHost = true; break; }
                    }
                }
                if (!anyMouseHost) return;

                DateTime nowUtc = DateTime.UtcNow;
                if ((nowUtc - _lastMousePush).TotalMilliseconds >= 16)
                {
                    Win32Desktop.POINT pt;
                    if (Win32Desktop.GetCursorPos(out pt))
                    {
                        bool rawDown = (Win32Desktop.GetAsyncKeyState(0x01) & 0x8000) != 0;
                        bool down = false;
                        if (rawDown)
                        {
                            // Keep drag alive if already dragging; otherwise check the exact window under cursor on frame 0
                            if (_lastMouseDown || Win32Desktop.IsPointOnDesktop(pt))
                            {
                                down = true;
                            }
                        }
                        bool moved = (pt.X != _lastCursor.X || pt.Y != _lastCursor.Y);
                        bool prevDown = _lastMouseDown;
                        if (moved || down != prevDown)
                        {
                            _lastCursor = new Point(pt.X, pt.Y);
                            _lastMouseDown = down;
                            _lastMousePush = nowUtc;
                            for (int i = 0; i < Hosts.Count; i++)
                            {
                                WallpaperHostForm h = Hosts[i];
                                if (h == null || h.IsDisposed || h.IsPaused) continue;
                                if (!down && !prevDown && !HostNeedsMouse(h, hasGlobalCursorFx, hasInteractiveWidget)) continue;
                                Rectangle b = h.TargetScreen.Bounds;
                                bool onThisMonitor = b.Contains(pt.X, pt.Y);
                                double nx = Math.Max(0.0, Math.Min(1.0, (double)(pt.X - b.Left) / Math.Max(1, b.Width)));
                                double ny = Math.Max(0.0, Math.Min(1.0, (double)(pt.Y - b.Top) / Math.Max(1, b.Height)));
                                h.PushMouse(nx, ny, down && onThisMonitor);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void RuleTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                bool onBattery = State.Settings.PauseOnBattery &&
                                 SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;

                bool allPaused = Hosts.Count > 0;
                for (int i = 0; i < Hosts.Count; i++)
                {
                    WallpaperHostForm h = Hosts[i];
                    if (h == null || h.IsDisposed) continue;
                    bool fs = false;
                    if (State.Settings.FullscreenAction != "none")
                    {
                        fs = Win32Desktop.IsFullscreenAppRunning(h.TargetScreen, State.Settings.PauseOnMaximized);
                    }

                    bool paused = State.Settings.GlobalPause || _isSessionLocked || _isSuspended || onBattery || (fs && State.Settings.FullscreenAction == "pause");
                    bool muted = State.Settings.GlobalMute || (fs && State.Settings.FullscreenAction == "mute") || paused;
                    if (!paused) allPaused = false;

                    bool prevP, prevM;
                    bool hasP = _lastPaused.TryGetValue(i, out prevP);
                    bool hasM = _lastMuted.TryGetValue(i, out prevM);

                    if (!hasP || !hasM || prevP != paused || prevM != muted)
                    {
                        _lastPaused[i] = paused;
                        _lastMuted[i] = muted;
                        h.UpdateState(paused, muted, State.Settings.FpsLimit);
                    }
                }

                _allHostsPaused = allPaused;
                // Stop 30Hz tick timer completely while all monitors are paused/fullscreen/locked/suspended
                if (_tickTimer != null)
                {
                    if (allPaused && _tickTimer.Enabled) _tickTimer.Stop();
                    else if (!allPaused && !_tickTimer.Enabled) _tickTimer.Start();
                }

                // Game-Mode Zero-Overhead: suspend WASAPI capture while all monitors are paused
                if (_audio != null && State.Settings.AudioReactiveEnabled)
                {
                    if (allPaused && !_audioSuspendedByPause)
                    {
                        _audioSuspendedByPause = true;
                        _audio.Stop();
                    }
                    else if (!allPaused && _audioSuspendedByPause)
                    {
                        _audioSuspendedByPause = false;
                        _audio.Start();
                    }
                }

                // Per-App Wallpaper Automation Rules
                if (State.Settings.AppRules != null && State.Settings.AppRules.Count > 0 && Hosts.Count > 0)
                {
                    string fgProc = Win32Desktop.GetForegroundProcessName();
                    if (!string.IsNullOrEmpty(fgProc) && fgProc != "aurawall" && fgProc != "explorer")
                    {
                        AppWallpaperRule matched = State.Settings.AppRules.FirstOrDefault(r =>
                            r != null && !string.IsNullOrWhiteSpace(r.ProcessName) &&
                            fgProc.Equals(r.ProcessName.Replace(".exe", "").Trim(), StringComparison.OrdinalIgnoreCase));

                        if (matched != null && !string.IsNullOrEmpty(matched.WallpaperId))
                        {
                            if (_activeAppRuleProc != fgProc)
                            {
                                if (string.IsNullOrEmpty(_activeAppRuleProc) && Hosts[0].CurrentWallpaper != null)
                                    _preRuleWallpaperId = Hosts[0].CurrentWallpaper.Id;
                                _activeAppRuleProc = fgProc;
                                WallpaperItem targetItem = State.Library.FirstOrDefault(x => x.Id == matched.WallpaperId);
                                if (targetItem != null)
                                {
                                    foreach (WallpaperHostForm h in Hosts)
                                        if (h != null && !h.IsDisposed && (h.CurrentWallpaper == null || h.CurrentWallpaper.Id != targetItem.Id))
                                            h.LoadWallpaper(targetItem);
                                }
                            }
                        }
                        else if (!string.IsNullOrEmpty(_activeAppRuleProc))
                        {
                            _activeAppRuleProc = "";
                            if (!string.IsNullOrEmpty(_preRuleWallpaperId))
                            {
                                WallpaperItem prevItem = State.Library.FirstOrDefault(x => x.Id == _preRuleWallpaperId);
                                if (prevItem != null)
                                {
                                    foreach (WallpaperHostForm h in Hosts)
                                        if (h != null && !h.IsDisposed) h.LoadWallpaper(prevItem);
                                }
                                _preRuleWallpaperId = "";
                            }
                        }
                    }
                }

                // Offloaded Now Playing & Weather HUD broadcast (zero UI-thread EnumWindows / Process enumeration)
                if (!allPaused && !_isSessionLocked && !_isSuspended)
                {
                    PollMediaAndWeather(false);
                }

                // Self-Healing Explorer.exe Watchdog (every 6 seconds)
                _watchdogCounter++;
                if (_watchdogCounter >= 6)
                {
                    _watchdogCounter = 0;
                    for (int i = 0; i < Hosts.Count; i++)
                    {
                        WallpaperHostForm h = Hosts[i];
                        if (h != null && !h.IsDisposed && !h.IsAttachedHealthy())
                        {
                            Program.LogError("Explorer watchdog: reattaching monitor " + i);
                            h.Reattach();
                        }
                    }
                    if (allPaused && (DateTime.UtcNow - _lastAutoTrimUtc).TotalSeconds >= 60)
                    {
                        _lastAutoTrimUtc = DateTime.UtcNow;
                        System.Threading.ThreadPool.QueueUserWorkItem(delegate { Win32Desktop.TrimMemory(); });
                    }
                }
            }
            catch { }
        }

        private void PlaylistTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                // 0. Live System Telemetry HUD broadcast (offloaded to ThreadPool every 2s when enabled & unpaused)
                if (!_allHostsPaused && !_isSessionLocked && !_isSuspended &&
                    State.Settings.Clock != null && State.Settings.Clock.SystemHudEnabled)
                {
                    _sysHudCounter++;
                    if (_sysHudCounter >= 2)
                    {
                        _sysHudCounter = 0;
                        if (System.Threading.Interlocked.CompareExchange(ref _pollSysBusy, 1, 0) == 0)
                        {
                            System.Threading.ThreadPool.QueueUserWorkItem(delegate
                            {
                                try
                                {
                                    int cpu, ram; double usedGb, totalGb;
                                    Win32Desktop.GetSystemTelemetry(out cpu, out ram, out usedGb, out totalGb);
                                    JavaScriptSerializer localJson = new JavaScriptSerializer();
                                    string statsJson = localJson.Serialize(new
                                    {
                                        cpu = cpu,
                                        ram = ram,
                                        usedGb = Math.Round(usedGb, 1),
                                        totalGb = Math.Round(totalGb, 0)
                                    });
                                    if (statsJson != _lastStatsJsonSent && !_disposed)
                                    {
                                        _lastStatsJsonSent = statsJson;
                                        WallpaperHostForm anchor = Hosts.Count > 0 ? Hosts[0] : null;
                                        if (anchor != null && !anchor.IsDisposed && anchor.IsHandleCreated)
                                        {
                                            anchor.BeginInvoke(new Action(delegate
                                            {
                                                for (int i = 0; i < Hosts.Count; i++)
                                                {
                                                    WallpaperHostForm h = Hosts[i];
                                                    if (h != null && !h.IsDisposed) h.PushSysStats(statsJson);
                                                }
                                            }));
                                        }
                                    }
                                }
                                catch { }
                                finally
                                {
                                    System.Threading.Interlocked.Exchange(ref _pollSysBusy, 0);
                                }
                            });
                        }
                    }
                }

                // 0b. Weather & Now Playing is now polled every 500ms in RuleTimer_Tick for crisp responsiveness
                // (Nothing to do here — PollMediaAndWeather handles both!)

                // Idle Cinema Mode (Screensaver after N minutes of inactivity)
                if (_cinemaForm != null && !_cinemaForm.IsDisposed)
                {
                    if (Win32Desktop.GetIdleSeconds() < 1.0)
                    {
                        Win32Desktop.POINT curP;
                        if (!Win32Desktop.GetCursorPos(out curP) || Math.Abs(curP.X - _cinemaStartCursor.X) > 6 || Math.Abs(curP.Y - _cinemaStartCursor.Y) > 6)
                        {
                            CloseIdleCinema();
                        }
                    }
                }
                else if (State.Settings.IdleCinemaMinutes > 0 && !_audioSuspendedByPause && !State.Settings.GlobalPause && !_isSessionLocked && !_isSuspended)
                {
                    if (Win32Desktop.GetIdleSeconds() >= State.Settings.IdleCinemaMinutes * 60.0)
                    {
                        LaunchIdleCinema();
                    }
                }

                // 1. Automatic Day / Night Wallpaper Scheduler
                if (State.Settings.DayNight != null && State.Settings.DayNight.Enabled)
                {
                    int h = DateTime.Now.Hour;
                    int dayStart = State.Settings.DayNight.DayStartHour;
                    int nightStart = State.Settings.DayNight.NightStartHour;
                    bool isDay = (dayStart < nightStart)
                        ? (h >= dayStart && h < nightStart)
                        : (h >= dayStart || h < nightStart);
                    int phase = isDay ? 1 : 0;
                    if (phase != _lastDayNightPhase)
                    {
                        _lastDayNightPhase = phase;
                        string targetId = isDay ? State.Settings.DayNight.DayWallpaperId : State.Settings.DayNight.NightWallpaperId;
                        if (!string.IsNullOrEmpty(targetId)) ApplyWallpaper(targetId, -1);
                    }
                    return;
                }

                // 2. Timed Playlist Slideshow
                if (!State.Settings.PlaylistEnabled || string.IsNullOrEmpty(State.Settings.ActivePlaylistId))
                    return;

                Playlist pl = State.Playlists.FirstOrDefault(x => x.Id == State.Settings.ActivePlaylistId);
                if (pl == null || pl.WallpaperIds.Count == 0) return;

                if ((DateTime.UtcNow - _lastPlaylistSwitch).TotalSeconds >= Math.Max(10, pl.IntervalSeconds))
                {
                    _lastPlaylistSwitch = DateTime.UtcNow;
                    string nextId;
                    if (pl.Shuffle && pl.WallpaperIds.Count > 1)
                    {
                        nextId = pl.WallpaperIds[_rng.Next(pl.WallpaperIds.Count)];
                    }
                    else
                    {
                        _playlistPos = (_playlistPos + 1) % pl.WallpaperIds.Count;
                        nextId = pl.WallpaperIds[_playlistPos];
                    }
                    ApplyWallpaper(nextId, -1);
                }
            }
            catch { }
        }

        private static bool IsBrowserMediaSource(string src)
        {
            string s = (src ?? "").ToUpperInvariant();
            return s == "YOUTUBE" || s == "YT MUSIC" || s == "SOUNDCLOUD" || s == "SPOTIFY WEB" || s == "YANDEX MUSIC";
        }

        private void PollMediaAndWeather(bool forceSend)
        {
            ClockSettings clk = State.Settings.Clock;
            DesktopShellSettings sh = State.Settings.DesktopShell;
            bool shellWantsMedia = sh != null && ((sh.TopBar != null && sh.TopBar.Enabled) || (sh.Dock != null && sh.Dock.Enabled) || (sh.Widgets != null && sh.Widgets.ShowMediaCard));
            bool npEnabled = (clk != null && clk.NowPlayingEnabled) || shellWantsMedia;
            bool wthEnabled = clk != null && clk.WeatherEnabled;
            if (!npEnabled && !wthEnabled)
                return;

            string reqCity = wthEnabled ? (clk.WeatherCity ?? "").Trim() : "";
            string unitPref = clk != null ? clk.WeatherUnit : "C";
            string langCode = (State.Settings != null && !string.IsNullOrEmpty(State.Settings.Language))
                ? State.Settings.Language.ToLowerInvariant()
                : "ru";

            if (wthEnabled && !_fetchingWeather && ((DateTime.UtcNow - _lastWeatherFetchUtc).TotalMinutes >= 30 || _cachedWeatherCity != reqCity))
            {
                FetchWeatherAsync(reqCity);
            }

            if (!forceSend && System.Threading.Interlocked.CompareExchange(ref _pollMwBusy, 1, 0) != 0)
                return;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string npTrack = "", npSrc = "";
                    bool npIsPaused = false;
                    if (npEnabled)
                    {
                        // 1) Primary: Native Windows 10/11 SMTC (works for YouTube, ALL browsers incl. background tabs, Spotify, VLC, Telegram, etc.)
                        MediaSessionSnapshot smtc = SmtcMediaService.GetActiveSession(PreferredMediaSource);
                        if (smtc != null && !string.IsNullOrEmpty(smtc.FullTrack))
                        {
                            npTrack = smtc.FullTrack;
                            npSrc = smtc.SourceName;
                            _lastNpTrack = npTrack;
                            _lastNpSource = npSrc;
                            _lastNpPosSec = smtc.PositionSec;
                            _lastNpDurSec = smtc.DurationSec;
                            _lastNpThumb = smtc.Thumbnail;
                            _lastNpSeenUtc = DateTime.UtcNow;
                            if (DateTime.UtcNow < _browserHintUntilUtc)
                            {
                                npIsPaused = _browserPausedHint;
                            }
                            else
                            {
                                npIsPaused = !smtc.IsPlaying;
                                _browserPausedHint = npIsPaused;
                            }
                        }
                        else if (Win32Desktop.GetNowPlayingTrack(out npTrack, out npSrc) && !string.IsNullOrEmpty(npTrack))
                        {
                            if (npTrack != _lastNpTrack)
                            {
                                _browserPausedHint = false;
                                _browserHintUntilUtc = DateTime.MinValue;
                            }
                            _lastNpTrack = npTrack;
                            _lastNpSource = npSrc;
                            _lastNpPosSec = 0;
                            _lastNpDurSec = 0;
                            _lastNpThumb = null;
                            _lastNpSeenUtc = DateTime.UtcNow;

                            if (IsBrowserMediaSource(npSrc))
                            {
                                // Browser window titles stay the same when paused — use optimistic toggle + real WASAPI audio activity!
                                if (DateTime.UtcNow < _browserHintUntilUtc)
                                {
                                    npIsPaused = _browserPausedHint;
                                }
                                else if (_audio != null && _audio.IsActive)
                                {
                                    bool silentForSec = (DateTime.UtcNow - _lastAudioActiveUtc).TotalMilliseconds >= 1100;
                                    npIsPaused = silentForSec;
                                    _browserPausedHint = npIsPaused;
                                }
                                else
                                {
                                    npIsPaused = _browserPausedHint;
                                }
                            }
                            else
                            {
                                npIsPaused = false;
                            }
                        }
                        else if (!string.IsNullOrEmpty(_lastNpTrack) &&
                                 ((DateTime.UtcNow - _lastNpSeenUtc).TotalMinutes < 10 || Win32Desktop.IsMediaPlayerRunning(_lastNpSource)))
                        {
                            npTrack = _lastNpTrack;
                            npSrc = _lastNpSource;
                            npIsPaused = true;
                            _browserPausedHint = true;
                        }
                        else
                        {
                            _lastNpTrack = "";
                            _lastNpSource = "";
                            _lastNpPosSec = 0;
                            _lastNpDurSec = 0;
                            _lastNpThumb = null;
                            _browserPausedHint = true;
                        }
                    }

                    double dispTemp = _weatherTempC;
                    string unit = (unitPref == "F") ? "°F" : "°C";
                    if (unit == "°F") dispTemp = _weatherTempC * 9.0 / 5.0 + 32.0;
                    string sign = dispTemp > 0 ? "+" : "";
                    string locDesc = LocalizeWeatherCode(_weatherCode, langCode);
                    string formattedWeather = _weatherHasData
                        ? string.Format("{0} {1} · {2}{3:F0}{4} · {5}", _weatherIcon, _weatherCityResolved, sign, dispTemp, unit, locDesc).Trim()
                        : _cachedWeatherText;
                    string weatherDetails = _weatherHasData
                        ? FormatWeatherDetails(_weatherWindKmh, _weatherHumidity, langCode)
                        : "";

                    JavaScriptSerializer localJson = new JavaScriptSerializer();
                    string mwJson = localJson.Serialize(new
                    {
                        lang = langCode,
                        nowPlaying = false,
                        track = npTrack,
                        source = npSrc,
                        isPaused = npIsPaused,
                        weather = wthEnabled && !string.IsNullOrEmpty(formattedWeather),
                        weatherText = formattedWeather,
                        weatherCity = _weatherCityResolved,
                        weatherTemp = _weatherHasData ? (sign + Math.Round(dispTemp).ToString() + unit) : "",
                        weatherDesc = locDesc,
                        weatherIcon = _weatherIcon,
                        weatherDetails = weatherDetails
                    });
                    if ((forceSend || mwJson != _lastMwJsonSent) && !_disposed)
                    {
                        _lastMwJsonSent = mwJson;
                        WallpaperHostForm anchor = Hosts.Count > 0 ? Hosts[0] : null;
                        if (anchor != null && !anchor.IsDisposed && anchor.IsHandleCreated)
                        {
                            anchor.BeginInvoke(new Action(delegate
                            {
                                for (int i = 0; i < Hosts.Count; i++)
                                {
                                    WallpaperHostForm h = Hosts[i];
                                    if (h != null && !h.IsDisposed) h.PushMediaAndWeather(mwJson);
                                }
                            }));
                        }
                    }
                }
                catch { }
                finally
                {
                    if (!forceSend) System.Threading.Interlocked.Exchange(ref _pollMwBusy, 0);
                }
            });
        }

        public bool IsMediaPlaying { get { return !_browserPausedHint; } }
        public string ActiveMediaSource { get { return _lastNpSource ?? ""; } }
        public string PreferredMediaSource { get; set; }
        public event Action MediaStateChanged;

        private void RaiseMediaStateChanged()
        {
            Action h = MediaStateChanged;
            if (h != null) { try { h(); } catch { } }
        }

        private void ScheduleFastMediaPoll(int delayMs)
        {
            System.Threading.Tasks.Task.Run(delegate
            {
                System.Threading.Thread.Sleep(delayMs);
                try
                {
                    if (Hosts.Count > 0 && Hosts[0] != null && !Hosts[0].IsDisposed)
                        Hosts[0].BeginInvoke(new Action(delegate { PollMediaAndWeather(false); RaiseMediaStateChanged(); }));
                }
                catch { }
            });
        }

        public void MediaPrev()
        {
            string src = !string.IsNullOrEmpty(PreferredMediaSource) ? PreferredMediaSource : _lastNpSource;
            _browserPausedHint = false;
            _browserHintUntilUtc = DateTime.UtcNow.AddSeconds(1.8);
            RaiseMediaStateChanged();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                if (!SmtcMediaService.SendCommand(PreferredMediaSource, "prev"))
                    Win32Desktop.SendMediaCommand(src, Win32Desktop.APPCOMMAND_MEDIA_PREVIOUSTRACK, Win32Desktop.VK_MEDIA_PREV_TRACK);
            });
            ScheduleFastMediaPoll(220);
        }
        public void MediaPlayPause()
        {
            string src = !string.IsNullOrEmpty(PreferredMediaSource) ? PreferredMediaSource : _lastNpSource;
            _browserPausedHint = !_browserPausedHint;
            _browserHintUntilUtc = DateTime.UtcNow.AddSeconds(2.0);
            RaiseMediaStateChanged();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                if (!SmtcMediaService.SendCommand(PreferredMediaSource, "playPause"))
                    Win32Desktop.SendMediaCommand(src, Win32Desktop.APPCOMMAND_MEDIA_PLAY_PAUSE, Win32Desktop.VK_MEDIA_PLAY_PAUSE);
            });
            ScheduleFastMediaPoll(260);
        }
        public void MediaNext()
        {
            string src = !string.IsNullOrEmpty(PreferredMediaSource) ? PreferredMediaSource : _lastNpSource;
            _browserPausedHint = false;
            _browserHintUntilUtc = DateTime.UtcNow.AddSeconds(1.8);
            RaiseMediaStateChanged();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                if (!SmtcMediaService.SendCommand(PreferredMediaSource, "next"))
                    Win32Desktop.SendMediaCommand(src, Win32Desktop.APPCOMMAND_MEDIA_NEXTTRACK, Win32Desktop.VK_MEDIA_NEXT_TRACK);
            });
            ScheduleFastMediaPoll(220);
        }

        private static readonly string[] WthUk = new string[] { "Ясно", "Хмарно", "Туман", "Дощ", "Сніг", "Злива", "Гроза" };
        private static readonly string[] WthEn = new string[] { "Clear", "Cloudy", "Fog", "Rain", "Snow", "Showers", "Storm" };
        private static readonly string[] WthPl = new string[] { "Bezchmurnie", "Pochmurno", "Mgła", "Deszcz", "Śnieg", "Ulewa", "Burza" };
        private static readonly string[] WthDe = new string[] { "Klar", "Bewölkt", "Nebel", "Regen", "Schnee", "Schauer", "Gewitter" };
        private static readonly string[] WthFr = new string[] { "Clair", "Nuageux", "Brouillard", "Pluie", "Neige", "Averse", "Orage" };
        private static readonly string[] WthEs = new string[] { "Despejado", "Nublado", "Niebla", "Lluvia", "Nieve", "Chubasco", "Tormenta" };
        private static readonly string[] WthIt = new string[] { "Sereno", "Nuvoloso", "Nebbia", "Pioggia", "Neve", "Rovesci", "Temporale" };
        private static readonly string[] WthJa = new string[] { "晴れ", "曇り", "霧", "雨", "雪", "にわか雨", "雷雨" };
        private static readonly string[] WthKo = new string[] { "맑음", "흐림", "안개", "비", "눈", "소나기", "뇌우" };
        private static readonly string[] WthRu = new string[] { "Ясно", "Облачно", "Туман", "Дождь", "Снег", "Ливень", "Гроза" };

        private static string LocalizeWeatherCode(int code, string lang)
        {
            int idx = code == 0 ? 0 : (code <= 3 ? 1 : (code <= 48 ? 2 : (code <= 67 ? 3 : (code <= 77 ? 4 : (code <= 82 ? 5 : 6)))));
            if (lang == "uk") return WthUk[idx];
            if (lang == "en") return WthEn[idx];
            if (lang == "pl") return WthPl[idx];
            if (lang == "de") return WthDe[idx];
            if (lang == "fr") return WthFr[idx];
            if (lang == "es") return WthEs[idx];
            if (lang == "it") return WthIt[idx];
            if (lang == "ja") return WthJa[idx];
            if (lang == "ko") return WthKo[idx];
            return WthRu[idx];
        }

        private static string FormatWeatherDetails(double windKmh, int hum, string lang)
        {
            if (lang == "uk") return string.Format("Вітер {0:F0} км/год · Вологість {1}%", windKmh, hum);
            if (lang == "en") return string.Format("Wind {0:F0} km/h · Humidity {1}%", windKmh, hum);
            if (lang == "pl") return string.Format("Wiatr {0:F0} km/h · Wilgotność {1}%", windKmh, hum);
            if (lang == "de") return string.Format("Wind {0:F0} km/h · Luftfeuchte {1}%", windKmh, hum);
            if (lang == "fr") return string.Format("Vent {0:F0} km/h · Humidité {1}%", windKmh, hum);
            if (lang == "es") return string.Format("Viento {0:F0} km/h · Humedad {1}%", windKmh, hum);
            if (lang == "it") return string.Format("Vento {0:F0} km/h · Umidità {1}%", windKmh, hum);
            if (lang == "ja") return string.Format("風速 {0:F0} km/h · 湿度 {1}%", windKmh, hum);
            if (lang == "ko") return string.Format("풍속 {0:F0} km/h · 습도 {1}%", windKmh, hum);
            return string.Format("Ветер {0:F0} км/ч · Влажность {1}%", windKmh, hum);
        }

        public void ForceRefreshWeather()
        {
            _lastWeatherFetchUtc = DateTime.MinValue;
            string reqCity = (State.Settings.Clock != null ? (State.Settings.Clock.WeatherCity ?? "").Trim() : "");
            if (!_fetchingWeather) FetchWeatherAsync(reqCity);
        }

        private sealed class TimedWebClient : System.Net.WebClient
        {
            private readonly int _timeoutMs;
            public TimedWebClient(int timeoutMs) { _timeoutMs = timeoutMs; }
            protected override System.Net.WebRequest GetWebRequest(Uri address)
            {
                System.Net.WebRequest req = base.GetWebRequest(address);
                if (req != null) req.Timeout = _timeoutMs;
                System.Net.HttpWebRequest hreq = req as System.Net.HttpWebRequest;
                if (hreq != null) hreq.ReadWriteTimeout = _timeoutMs;
                return req;
            }
        }

        private void FetchWeatherAsync(string cityQuery)
        {
            _fetchingWeather = true;
            _cachedWeatherCity = cityQuery;
            System.Threading.Tasks.Task.Run(delegate
            {
                try
                {
                    System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072 | System.Net.SecurityProtocolType.Tls;
                    using (TimedWebClient wc = new TimedWebClient(8000))
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers.Add("User-Agent", "AuraWall-Weather/10.1");
                        JavaScriptSerializer wJson = new JavaScriptSerializer();
                        double lat = 50.45, lon = 30.52;
                        string cityName = string.IsNullOrWhiteSpace(cityQuery) ? "Kyiv" : cityQuery;

                        if (string.IsNullOrWhiteSpace(cityQuery))
                        {
                            try
                            {
                                string ipRaw = wc.DownloadString("http://ip-api.com/json/?fields=city,lat,lon");
                                Dictionary<string, object> ipObj = wJson.Deserialize<Dictionary<string, object>>(ipRaw);
                                if (ipObj != null && ipObj.ContainsKey("lat") && ipObj.ContainsKey("lon"))
                                {
                                    lat = Convert.ToDouble(ipObj["lat"], System.Globalization.CultureInfo.InvariantCulture);
                                    lon = Convert.ToDouble(ipObj["lon"], System.Globalization.CultureInfo.InvariantCulture);
                                    if (ipObj.ContainsKey("city")) cityName = Convert.ToString(ipObj["city"]);
                                }
                            }
                            catch { }
                        }
                        else
                        {
                            try
                            {
                                string geoLang = (State.Settings != null && !string.IsNullOrEmpty(State.Settings.Language)) ? State.Settings.Language : "ru";
                                string geoRaw = wc.DownloadString("https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(cityQuery) + "&count=1&language=" + Uri.EscapeDataString(geoLang));
                                Dictionary<string, object> geoObj = wJson.Deserialize<Dictionary<string, object>>(geoRaw);
                                if (geoObj != null && geoObj.ContainsKey("results"))
                                {
                                    object[] arr = geoObj["results"] as object[];
                                    if (arr != null && arr.Length > 0)
                                    {
                                        Dictionary<string, object> first = arr[0] as Dictionary<string, object>;
                                        if (first != null)
                                        {
                                            lat = Convert.ToDouble(first["latitude"], System.Globalization.CultureInfo.InvariantCulture);
                                            lon = Convert.ToDouble(first["longitude"], System.Globalization.CultureInfo.InvariantCulture);
                                            if (first.ContainsKey("name")) cityName = Convert.ToString(first["name"]);
                                        }
                                    }
                                }
                            }
                            catch { }
                        }

                        string wUrl = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                            "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m", lat, lon);
                        string wRaw = wc.DownloadString(wUrl);
                        Dictionary<string, object> wObj = wJson.Deserialize<Dictionary<string, object>>(wRaw);
                        if (wObj != null && wObj.ContainsKey("current"))
                        {
                            Dictionary<string, object> cw = wObj["current"] as Dictionary<string, object>;
                            if (cw != null && cw.ContainsKey("temperature_2m"))
                            {
                                double temp = Convert.ToDouble(cw["temperature_2m"], System.Globalization.CultureInfo.InvariantCulture);
                                int hum = cw.ContainsKey("relative_humidity_2m") ? Convert.ToInt32(cw["relative_humidity_2m"]) : 0;
                                double wind = cw.ContainsKey("wind_speed_10m") ? Convert.ToDouble(cw["wind_speed_10m"], System.Globalization.CultureInfo.InvariantCulture) : 0;
                                int code = cw.ContainsKey("weather_code") ? Convert.ToInt32(cw["weather_code"]) : 0;
                                string curLang = (State.Settings != null && !string.IsNullOrEmpty(State.Settings.Language)) ? State.Settings.Language.ToLowerInvariant() : "ru";
                                string desc = LocalizeWeatherCode(code, curLang);
                                string ico = code == 0 ? "☀" : (code <= 3 ? "☁" : (code <= 48 ? "🌫" : (code <= 67 ? "🌧" : (code <= 77 ? "❄" : (code <= 82 ? "🌦" : "⚡")))));
                                string sign = temp > 0 ? "+" : "";
                                _weatherCityResolved = cityName;
                                _weatherTempC = temp;
                                _weatherHumidity = hum;
                                _weatherWindKmh = wind;
                                _weatherCode = code;
                                _weatherDesc = desc;
                                _weatherIcon = ico;
                                _weatherHasData = true;
                                _cachedWeatherText = string.Format("{0} {1} · {2}{3:F0}°C · {4}", ico, cityName, sign, temp, desc);
                                _lastWeatherFetchUtc = DateTime.UtcNow;
                            }
                        }
                    }
                }
                catch { }
                finally { _fetchingWeather = false; }
            });
        }

        private static string ExtractDominantHex(WallpaperItem item)
        {
            if (item == null) return "#38bdf8";
            try
            {
                if (item.Type == "image" && !string.IsNullOrEmpty(item.EntryPath) && File.Exists(item.EntryPath))
                {
                    using (Bitmap src = new Bitmap(item.EntryPath))
                    using (Bitmap small = new Bitmap(src, new Size(24, 24)))
                    {
                        long rSum = 0, gSum = 0, bSum = 0, count = 0;
                        for (int y = 0; y < small.Height; y++)
                        {
                            for (int x = 0; x < small.Width; x++)
                            {
                                Color c = small.GetPixel(x, y);
                                int max = Math.Max(c.R, Math.Max(c.G, c.B));
                                int min = Math.Min(c.R, Math.Min(c.G, c.B));
                                if (max > 45 && (max - min) > 25)
                                {
                                    rSum += c.R; gSum += c.G; bSum += c.B; count++;
                                }
                            }
                        }
                        if (count > 0)
                        {
                            int r = Math.Min(255, (int)(rSum / count) + 28);
                            int g = Math.Min(255, (int)(gSum / count) + 28);
                            int b = Math.Min(255, (int)(bSum / count) + 28);
                            return string.Format("#{0:X2}{1:X2}{2:X2}", r, g, b);
                        }
                    }
                }
                if (item.Params != null)
                {
                    string[] keys = new string[] { "primaryColor", "neonColor", "ringColor", "glowColor", "color1", "coronaColor", "gridColor", "tunnelColor", "prismColor", "inkColor", "accentColor" };
                    foreach (string k in keys)
                    {
                        if (item.Params.ContainsKey(k))
                        {
                            string v = Convert.ToString(item.Params[k]);
                            if (!string.IsNullOrEmpty(v) && v.StartsWith("#") && v.Length == 7) return v;
                        }
                    }
                }
            }
            catch { }
            return !string.IsNullOrEmpty(item.AccentColor) ? item.AccentColor : "#38bdf8";
        }

        public void ApplyWallpaper(string wallpaperId, int monitorIndex)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == wallpaperId);
            if (item == null) return;

            if (State.Settings.UiTheme == "dynamic")
            {
                if (item.Type == "image")
                {
                    // Offload 4K/8K bitmap decoding off the UI thread so wallpaper switching is instant
                    WallpaperItem captured = item;
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate
                    {
                        string dynHex = ExtractDominantHex(captured);
                        if (_disposed) return;
                        WallpaperHostForm anchor = Hosts.Count > 0 ? Hosts[0] : null;
                        if (anchor != null && !anchor.IsDisposed && anchor.IsHandleCreated)
                        {
                            anchor.BeginInvoke(new Action(delegate
                            {
                                captured.AccentColor = dynHex;
                                ApplyDynamicAccentEverywhere(dynHex);
                                ConfigStore.SaveDebounced(State, 200);
                                if (OnStateChanged != null) OnStateChanged();
                            }));
                        }
                    });
                }
                else
                {
                    string dynHex = ExtractDominantHex(item);
                    item.AccentColor = dynHex;
                    ApplyDynamicAccentEverywhere(dynHex);
                }
            }

            if (monitorIndex < 0 || State.Settings.SpanMonitors)
            {
                for (int i = 0; i < Hosts.Count; i++)
                {
                    State.Settings.MonitorWallpapers[i.ToString()] = wallpaperId;
                    Hosts[i].LoadWallpaper(item);
                }
            }
            else if (monitorIndex < Hosts.Count)
            {
                State.Settings.MonitorWallpapers[monitorIndex.ToString()] = wallpaperId;
                Hosts[monitorIndex].LoadWallpaper(item);
            }

            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void UpdateClockSettings(ClockSettings clock)
        {
            if (clock == null) return;
            State.Settings.Clock = clock;
            _lastMwJsonSent = "";
            for (int i = 0; i < Hosts.Count; i++)
            {
                if (Hosts[i] != null && !Hosts[i].IsDisposed)
                {
                    Hosts[i].UpdateClock(clock);
                }
            }
            ConfigStore.SaveDebounced(State);
        }

        public void UpdateWallpaperParams(string wallpaperId, Dictionary<string, object> newParams)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == wallpaperId);
            if (item == null) return;

            foreach (KeyValuePair<string, object> kv in newParams)
            {
                item.Params[kv.Key] = kv.Value;
            }

            foreach (WallpaperHostForm h in Hosts)
            {
                if (h.CurrentWallpaper != null && h.CurrentWallpaper.Id == wallpaperId)
                {
                    h.UpdateParams(item.Params);
                }
            }

            ConfigStore.SaveDebounced(State);
        }

        public bool ExportAuraWallPackage(string wallpaperId, string outPath)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == wallpaperId);
            if (item == null) return false;
            try
            {
                string fileB64 = "";
                string fileExt = ".html";
                if (!string.IsNullOrEmpty(item.EntryPath) && File.Exists(item.EntryPath))
                {
                    FileInfo fi = new FileInfo(item.EntryPath);
                    if (fi.Length <= 120 * 1024 * 1024)
                    {
                        fileExt = Path.GetExtension(item.EntryPath);
                        fileB64 = Convert.ToBase64String(File.ReadAllBytes(item.EntryPath));
                    }
                }
                JavaScriptSerializer bigJson = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                string payload = bigJson.Serialize(new
                {
                    format = "aurawall-package-v1",
                    title = item.Title,
                    type = item.Type,
                    category = item.Category,
                    author = item.Author,
                    description = item.Description,
                    accentColor = item.AccentColor,
                    isAudioReactive = item.IsAudioReactive,
                    paramSchema = item.ParamSchema,
                    @params = item.Params,
                    url = item.Type == "url" ? item.EntryPath : "",
                    fileExt = fileExt,
                    fileData = fileB64
                });
                File.WriteAllText(outPath, payload, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Program.LogError("ExportAuraWallPackage: " + ex.Message);
                return false;
            }
        }

        public WallpaperItem ImportAuraWallPackage(string pkgPath)
        {
            try
            {
                JavaScriptSerializer bigJson = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                Dictionary<string, object> obj = bigJson.Deserialize<Dictionary<string, object>>(File.ReadAllText(pkgPath, Encoding.UTF8));
                if (obj == null) return null;

                string title = obj.ContainsKey("title") ? Convert.ToString(obj["title"]) : Path.GetFileNameWithoutExtension(pkgPath);
                string type = obj.ContainsKey("type") ? Convert.ToString(obj["type"]) : "scene";
                string fileExt = obj.ContainsKey("fileExt") ? Convert.ToString(obj["fileExt"]) : ".html";
                string fileB64 = obj.ContainsKey("fileData") ? Convert.ToString(obj["fileData"]) : "";
                string entryPath = obj.ContainsKey("url") ? Convert.ToString(obj["url"]) : "";

                if (!string.IsNullOrEmpty(fileB64))
                {
                    string targetDir = (type == "video" || type == "image") ? ConfigStore.DownloadsDir : Path.Combine(ConfigStore.DataDir, "Scenes");
                    if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                    string safeName = "pkg_" + DateTime.UtcNow.Ticks + (string.IsNullOrEmpty(fileExt) ? ".html" : fileExt);
                    entryPath = Path.Combine(targetDir, safeName);
                    File.WriteAllBytes(entryPath, Convert.FromBase64String(fileB64));
                }

                WallpaperItem wp = new WallpaperItem
                {
                    Id = "pkg_" + DateTime.UtcNow.Ticks,
                    Title = title,
                    Type = type,
                    Category = obj.ContainsKey("category") ? Convert.ToString(obj["category"]) : "Импорт",
                    Author = obj.ContainsKey("author") ? Convert.ToString(obj["author"]) : "AuraWall Pack",
                    Description = obj.ContainsKey("description") ? Convert.ToString(obj["description"]) : "Импортированный пакет .aurawall",
                    EntryPath = entryPath,
                    AccentColor = obj.ContainsKey("accentColor") ? Convert.ToString(obj["accentColor"]) : "#38bdf8",
                    IsBuiltIn = false,
                    IsAudioReactive = obj.ContainsKey("isAudioReactive") && Convert.ToBoolean(obj["isAudioReactive"])
                };

                if (obj.ContainsKey("params") && obj["params"] is Dictionary<string, object>)
                {
                    wp.Params = (Dictionary<string, object>)obj["params"];
                }
                if (type == "video" || type == "image")
                {
                    wp.ParamSchema = BuildMediaParamSchema(type == "video");
                    EnsureDefaultMediaParams(wp.Params, type == "video");
                }

                State.Library.Insert(0, wp);
                ConfigStore.SaveDebounced(State, 180);
                if (OnStateChanged != null) OnStateChanged();
                return wp;
            }
            catch (Exception ex)
            {
                Program.LogError("ImportAuraWallPackage: " + ex.Message);
                return null;
            }
        }

        private WallpaperItem BuildLocalFileItem(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            string name = Path.GetFileNameWithoutExtension(filePath);
            string id = "imp_" + DateTime.UtcNow.Ticks + "_" + (_rng.Next(1000, 9999));

            string type = "image";
            string category = "Изображения";
            string accent = "#38bdf8";

            if (ext == ".mp4" || ext == ".webm" || ext == ".mkv" || ext == ".mov" || ext == ".avi")
            {
                type = "video";
                category = "Видео";
                accent = "#f59e0b";
            }
            else if (ext == ".html" || ext == ".htm")
            {
                type = "web";
                category = "Интерактивные";
                accent = "#10b981";
            }

            WallpaperItem item = new WallpaperItem
            {
                Id = id,
                Title = name,
                Type = type,
                Category = category,
                Author = "Локальный файл",
                Description = filePath,
                EntryPath = filePath,
                AccentColor = accent,
                IsBuiltIn = false,
                IsAudioReactive = (type == "web")
            };

            if (type == "video" || type == "image")
            {
                item.IsAudioReactive = true;
                item.ParamSchema = BuildMediaParamSchema(type == "video");
                EnsureDefaultMediaParams(item.Params, type == "video");
            }
            return item;
        }

        public WallpaperItem ImportLocalFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".aurawall") return ImportAuraWallPackage(filePath);

            WallpaperItem item = BuildLocalFileItem(filePath);
            if (item == null) return null;

            State.Library.Add(item);
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
            return item;
        }

        public WallpaperItem ImportUrl(string title, string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            WallpaperItem item = new WallpaperItem
            {
                Id = "url_" + DateTime.UtcNow.Ticks,
                Title = string.IsNullOrWhiteSpace(title) ? url : title,
                Type = "url",
                Category = "Веб-сайты",
                Author = "URL",
                Description = url,
                EntryPath = url,
                AccentColor = "#6366f1",
                IsBuiltIn = false,
                IsAudioReactive = false
            };
            State.Library.Add(item);
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
            return item;
        }

        public WallpaperItem SaveCustomScene(string id, string title, string htmlContent)
        {
            if (string.IsNullOrWhiteSpace(id)) id = "scene_" + DateTime.UtcNow.Ticks;
            string filePath = Path.Combine(ConfigStore.CustomScenesDir, id + ".html");
            string tmpPath = filePath + ".tmp";
            File.WriteAllText(tmpPath, htmlContent, new UTF8Encoding(false));
            File.Copy(tmpPath, filePath, true);
            try { File.Delete(tmpPath); } catch { }

            WallpaperItem existing = State.Library.FirstOrDefault(x => x.Id == id);
            if (existing == null)
            {
                existing = new WallpaperItem
                {
                    Id = id,
                    Title = string.IsNullOrWhiteSpace(title) ? "Моя сцена" : title,
                    Type = "scene",
                    Category = "Редактор",
                    Author = "Вы",
                    Description = "Пользовательская HTML5/WebGL сцена",
                    EntryPath = filePath,
                    AccentColor = "#a855f7",
                    IsBuiltIn = false,
                    IsAudioReactive = true
                };
                State.Library.Add(existing);
            }
            else
            {
                existing.Title = string.IsNullOrWhiteSpace(title) ? existing.Title : title;
                existing.EntryPath = filePath;
            }

            ConfigStore.SaveDebounced(State, 180);
            // Reload any host currently using this scene
            foreach (WallpaperHostForm h in Hosts)
            {
                if (h.CurrentWallpaper != null && h.CurrentWallpaper.Id == existing.Id)
                {
                    h.LoadWallpaper(existing);
                }
            }
            if (OnStateChanged != null) OnStateChanged();
            return existing;
        }

        public void DeleteWallpaper(string id)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == id);
            if (item == null || item.IsBuiltIn) return;
            State.Library.Remove(item);
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void ToggleFavorite(string id)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == id);
            if (item == null) return;
            item.IsFavorite = !item.IsFavorite;
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void RenameWallpaper(string id, string newTitle)
        {
            if (string.IsNullOrWhiteSpace(newTitle)) return;
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == id);
            if (item == null) return;
            item.Title = newTitle.Trim();
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public int ImportFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath)) return 0;
            HashSet<string> exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".mp4", ".webm", ".mkv", ".mov", ".avi", ".gif", ".png", ".jpg", ".jpeg", ".webp"
            };
            HashSet<string> existingPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < State.Library.Count; i++)
            {
                if (!string.IsNullOrEmpty(State.Library[i].EntryPath))
                    existingPaths.Add(State.Library[i].EntryPath);
            }

            int added = 0;
            foreach (string file in Directory.GetFiles(folderPath))
            {
                string ext = Path.GetExtension(file);
                if (string.IsNullOrEmpty(ext) || !exts.Contains(ext)) continue;
                if (existingPaths.Contains(file)) continue;
                WallpaperItem item = BuildLocalFileItem(file);
                if (item != null)
                {
                    State.Library.Add(item);
                    existingPaths.Add(file);
                    added++;
                }
            }
            if (added > 0)
            {
                _lastMwJsonSent = "";
                _lastStatsJsonSent = "";
                ConfigStore.SaveDebounced(State, 180);
                if (OnStateChanged != null) OnStateChanged();
            }
            return added;
        }

        public int PruneMissingFiles()
        {
            int removed = State.Library.RemoveAll(x => !x.IsBuiltIn && x.Type != "url" && (string.IsNullOrEmpty(x.EntryPath) || !File.Exists(x.EntryPath)));
            if (removed > 0)
            {
                ConfigStore.SaveDebounced(State, 180);
                if (OnStateChanged != null) OnStateChanged();
            }
            return removed;
        }

        public void ResetWallpaperParams(string id)
        {
            WallpaperItem item = State.Library.FirstOrDefault(x => x.Id == id);
            if (item == null || item.ParamSchema == null) return;
            item.Params = new Dictionary<string, object>();
            foreach (ParamDef def in item.ParamSchema)
            {
                item.Params[def.Key] = def.DefaultValue;
            }
            for (int i = 0; i < Hosts.Count; i++)
            {
                if (Hosts[i] != null && !Hosts[i].IsDisposed && Hosts[i].CurrentWallpaper != null && Hosts[i].CurrentWallpaper.Id == id)
                {
                    Hosts[i].UpdateParams(item.Params);
                }
            }
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void RandomWallpaper()
        {
            if (State.Library.Count == 0) return;
            string currentId = null;
            State.Settings.MonitorWallpapers.TryGetValue("0", out currentId);
            List<WallpaperItem> pool = State.Library.Where(x => x.Id != currentId).ToList();
            if (pool.Count == 0) pool = State.Library;
            WallpaperItem pick = pool[_rng.Next(pool.Count)];
            ApplyWallpaper(pick.Id, -1);
        }

        private string ResolveActiveWallpaperAccentHex()
        {
            try
            {
                string wpId = null;
                if (State != null && State.Settings != null && State.Settings.MonitorWallpapers != null)
                    State.Settings.MonitorWallpapers.TryGetValue("0", out wpId);
                WallpaperItem active = null;
                if (!string.IsNullOrEmpty(wpId) && State.Library != null)
                    active = State.Library.FirstOrDefault(x => x.Id == wpId);
                if (active == null && State.Library != null && State.Library.Count > 0)
                    active = State.Library[0];
                if (active != null)
                    return ExtractDominantHex(active);
            }
            catch { }
            return "#8B5CF6";
        }

        private void ApplyDynamicAccentEverywhere(string dynHex)
        {
            AuraThemePalette pal = AuraTheme.Apply("dynamic", dynHex);
            SyncPaletteToSettingsAndShell(pal, true);
        }

        private void SyncPaletteToSettingsAndShell(AuraThemePalette pal, bool syncShell)
        {
            if (pal == null || State == null || State.Settings == null) return;
            if (State.Settings.DesktopShell != null)
            {
                if (State.Settings.DesktopShell.Dock != null)
                    State.Settings.DesktopShell.Dock.AccentColor = pal.PrimaryHex;
                if (State.Settings.DesktopShell.Containers != null)
                {
                    for (int i = 0; i < State.Settings.DesktopShell.Containers.Count; i++)
                    {
                        State.Settings.DesktopShell.Containers[i].AccentColor = pal.PrimaryHex;
                    }
                }
            }
            if (State.Settings.Clock != null)
            {
                State.Settings.Clock.GlowColor = pal.PrimaryHex;
                State.Settings.Clock.VisualizerColor = pal.PrimaryHex;
                State.Settings.Clock.CursorColor = pal.SecondaryHex;
                if (Hosts != null)
                {
                    for (int i = 0; i < Hosts.Count; i++)
                    {
                        if (Hosts[i] != null && !Hosts[i].IsDisposed)
                            Hosts[i].UpdateClock(State.Settings.Clock);
                    }
                }
            }
            if (syncShell && DesktopShell != null)
            {
                DesktopShell.SyncThemeOnly();
            }
        }

        public void ApplyThemeUnified(string themeKey, bool syncShell)
        {
            string key = AuraTheme.NormalizeKey(themeKey);
            if (State != null && State.Settings != null)
                State.Settings.UiTheme = key;

            string dynHex = null;
            if (key == "dynamic")
                dynHex = ResolveActiveWallpaperAccentHex();

            AuraThemePalette pal = AuraTheme.Apply(key, dynHex);
            SyncPaletteToSettingsAndShell(pal, syncShell);
        }

        public void UpdateSettings(AppSettings s)
        {
            bool audioChanged = State.Settings.AudioReactiveEnabled != s.AudioReactiveEnabled;
            bool fpsChanged = State.Settings.FpsLimit != s.FpsLimit;
            bool spanChanged = State.Settings.SpanMonitors != s.SpanMonitors;
            string prevTheme = State.Settings.UiTheme ?? "";

            State.Settings.FullscreenAction = s.FullscreenAction;
            State.Settings.PauseOnMaximized = s.PauseOnMaximized;
            State.Settings.PauseOnBattery = s.PauseOnBattery;
            State.Settings.FpsLimit = s.FpsLimit;
            State.Settings.AudioReactiveEnabled = s.AudioReactiveEnabled;
            State.Settings.AudioSensitivity = s.AudioSensitivity;
            State.Settings.StartWithWindows = s.StartWithWindows;
            State.Settings.StartMinimized = s.StartMinimized;
            State.Settings.GlobalMute = s.GlobalMute;
            State.Settings.GlobalPause = s.GlobalPause;
            State.Settings.SpanMonitors = s.SpanMonitors;
            State.Settings.PlaylistEnabled = s.PlaylistEnabled;
            State.Settings.ActivePlaylistId = s.ActivePlaylistId;
            if (s.UpdateSourceDir != null) State.Settings.UpdateSourceDir = s.UpdateSourceDir;
            if (s.UpdateManifestUrl != null) State.Settings.UpdateManifestUrl = s.UpdateManifestUrl;
            State.Settings.AutoUpdateEnabled = s.AutoUpdateEnabled;
            State.Settings.IdleCinemaMinutes = Math.Max(0, s.IdleCinemaMinutes);
            if (!string.IsNullOrWhiteSpace(s.Language)) State.Settings.Language = s.Language;
            bool themeChanged = false;
            if (!string.IsNullOrWhiteSpace(s.UiTheme))
            {
                string normTheme = AuraTheme.NormalizeKey(s.UiTheme);
                themeChanged = !string.Equals(prevTheme, normTheme, StringComparison.OrdinalIgnoreCase) ||
                               !string.Equals(AuraTheme.Current.Key, normTheme, StringComparison.OrdinalIgnoreCase);
                State.Settings.UiTheme = normTheme;
            }
            if (themeChanged)
            {
                ApplyThemeUnified(State.Settings.UiTheme, true);
            }
            if (!string.IsNullOrWhiteSpace(s.TransitionStyle) && State.Settings.TransitionStyle != s.TransitionStyle)
            {
                State.Settings.TransitionStyle = s.TransitionStyle;
                foreach (WallpaperHostForm h in Hosts)
                {
                    if (h != null && !h.IsDisposed) h.SetTransitionStyle(State.Settings.TransitionStyle);
                }
            }
            if (s.DayNight != null)
            {
                State.Settings.DayNight = s.DayNight;
                _lastDayNightPhase = -1;
            }
            if (s.AppRules != null)
            {
                State.Settings.AppRules = s.AppRules;
                _activeAppRuleProc = "";
            }
            State.Settings.GlobalHotkeysEnabled = s.GlobalHotkeysEnabled;

            if (audioChanged && _audio != null)
            {
                if (s.AudioReactiveEnabled) _audio.Start();
                else _audio.Stop();
            }

            if (fpsChanged)
            {
                foreach (WallpaperHostForm h in Hosts)
                {
                    h.UpdateState(State.Settings.GlobalPause, State.Settings.GlobalMute, State.Settings.FpsLimit);
                }
            }

            if (spanChanged)
            {
                SpawnMonitorHosts();
            }

            ApplyAutostart(s.StartWithWindows);
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void SavePlaylist(Playlist pl)
        {
            if (string.IsNullOrEmpty(pl.Id)) pl.Id = "pl_" + DateTime.UtcNow.Ticks;
            Playlist existing = State.Playlists.FirstOrDefault(x => x.Id == pl.Id);
            if (existing == null)
            {
                State.Playlists.Add(pl);
            }
            else
            {
                existing.Name = pl.Name;
                existing.WallpaperIds = pl.WallpaperIds ?? new List<string>();
                existing.IntervalSeconds = pl.IntervalSeconds;
                existing.Shuffle = pl.Shuffle;
            }
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void LaunchIdleCinema()
        {
            try
            {
                if (_cinemaForm != null && !_cinemaForm.IsDisposed) return;
                if (Hosts.Count == 0 || Hosts[0] == null || Hosts[0].CurrentWallpaper == null || WebViewEnv == null) return;

                Win32Desktop.POINT pt;
                if (Win32Desktop.GetCursorPos(out pt)) _cinemaStartCursor = new Point(pt.X, pt.Y);

                WallpaperItem wp = Hosts[0].CurrentWallpaper;
                Form f = new Form();
                f.FormBorderStyle = FormBorderStyle.None;
                f.WindowState = FormWindowState.Maximized;
                f.TopMost = true;
                f.ShowInTaskbar = false;
                f.BackColor = Color.FromArgb(3, 5, 12);
                f.KeyPreview = true;
                f.KeyDown += delegate { CloseIdleCinema(); };
                f.MouseDown += delegate { CloseIdleCinema(); };

                Microsoft.Web.WebView2.WinForms.WebView2 wv = new Microsoft.Web.WebView2.WinForms.WebView2();
                ((System.ComponentModel.ISupportInitialize)wv).BeginInit();
                wv.Dock = DockStyle.Fill;
                wv.DefaultBackgroundColor = Color.FromArgb(3, 5, 12);
                f.Controls.Add(wv);
                ((System.ComponentModel.ISupportInitialize)wv).EndInit();

                _cinemaForm = f;
                f.Show();

                f.Shown += async delegate
                {
                    try
                    {
                        await wv.EnsureCoreWebView2Async(WebViewEnv);
                        if (f.IsDisposed || wv.IsDisposed || wv.CoreWebView2 == null) return;
                        wv.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                        wv.CoreWebView2.IsMuted = true;
                        ClockSettings bigClk = new ClockSettings
                        {
                            Enabled = true, Style = "glass", Font = "Segoe UI", FontSize = 112,
                            Position = "center", TextColor = "#ffffff", GlowColor = "#38bdf8",
                            GlowStrength = 22, Opacity = 95, Use24h = true, ShowSeconds = true,
                            ShowDate = true, GlassBackdrop = true, ShowGreeting = true
                        };
                        wv.CoreWebView2.NavigationCompleted += async delegate
                        {
                            try
                            {
                                await wv.CoreWebView2.ExecuteScriptAsync(
                                    "if(window.__auraUpdateParams) window.__auraUpdateParams(" + _json.Serialize(wp.Params) + ");" +
                                    "if(window.__auraUpdateClock) window.__auraUpdateClock(" + _json.Serialize(bigClk) + ");");
                            }
                            catch { }
                        };
                        if (wp.Type == "video" || wp.Type == "image")
                        {
                            string cacheFile = Path.Combine(ConfigStore.DataDir, "cinema_media.html");
                            File.WriteAllText(cacheFile, PresetGenerator.GenerateMediaWrapperHtml(new Uri(wp.EntryPath).AbsoluteUri, wp.Type == "video"), Encoding.UTF8);
                            wv.CoreWebView2.Navigate(new Uri(cacheFile).AbsoluteUri + "?t=" + DateTime.UtcNow.Ticks);
                        }
                        else if (wp.Type == "url")
                        {
                            wv.CoreWebView2.Navigate(wp.EntryPath);
                        }
                        else if (File.Exists(wp.EntryPath))
                        {
                            wv.CoreWebView2.NavigateToString(File.ReadAllText(wp.EntryPath, Encoding.UTF8));
                        }
                    }
                    catch { CloseIdleCinema(); }
                };
            }
            catch { CloseIdleCinema(); }
        }

        public void CloseIdleCinema()
        {
            try
            {
                if (_cinemaForm != null && !_cinemaForm.IsDisposed)
                {
                    Form old = _cinemaForm;
                    _cinemaForm = null;
                    old.Close();
                    old.Dispose();
                }
            }
            catch { _cinemaForm = null; }
        }

        public float GetAudioPeak()
        {
            if (_audio == null || !_audio.IsActive) return 0f;
            float p = _audio.GetLatestPeak() * (float)State.Settings.AudioSensitivity;
            return p > 1f ? 1f : p;
        }

        public void ToggleGlobalPause()
        {
            State.Settings.GlobalPause = !State.Settings.GlobalPause;
            if (!State.Settings.GlobalPause && _tickTimer != null && !_tickTimer.Enabled)
            {
                _allHostsPaused = false;
                _tickTimer.Start();
            }
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void ToggleGlobalMute()
        {
            State.Settings.GlobalMute = !State.Settings.GlobalMute;
            _lastMwJsonSent = "";
            _lastStatsJsonSent = "";
            ConfigStore.SaveDebounced(State, 180);
            if (OnStateChanged != null) OnStateChanged();
        }

        public void NextWallpaper()
        {
            if (State.Library.Count == 0) return;
            string currentId = null;
            State.Settings.MonitorWallpapers.TryGetValue("0", out currentId);
            int idx = State.Library.FindIndex(x => x.Id == currentId);
            int next = (idx + 1) % State.Library.Count;
            ApplyWallpaper(State.Library[next].Id, -1);
        }

        public void ReattachAll()
        {
            foreach (WallpaperHostForm h in Hosts) h.Reattach();
        }

        public void ApplyAutostart(bool enable)
        {
            string exe = Application.ExecutablePath;
            string workDir = Path.GetDirectoryName(exe) ?? AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (key != null)
                    {
                        // Clean legacy key so there are no duplicate Run entries
                        if (key.GetValue("AuraWall") != null) key.DeleteValue("AuraWall", false);
                        if (enable)
                            key.SetValue("00_AuraWall", "\"" + exe + "\" --minimized");
                        else if (key.GetValue("00_AuraWall") != null)
                            key.DeleteValue("00_AuraWall", false);
                    }
                }
                if (enable)
                {
                    // Remove Windows Explorer's artificial 10-second logon startup delay for current user
                    using (RegistryKey ser = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize"))
                    {
                        if (ser != null) ser.SetValue("StartupDelayInMSec", 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }

            // Register a per-user ONLOGON Task Scheduler job via XML (works without Admin, Priority 4 = Above Normal, 0s delay, battery-safe)
            System.Threading.Tasks.Task.Run(delegate
            {
                string xmlPath = Path.Combine(Path.GetTempPath(), "aurawall_faststart.xml");
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "schtasks.exe";
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;

                    if (enable)
                    {
                        string userId = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
                        string xml =
                            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
                            "  <Triggers>\r\n" +
                            "    <LogonTrigger>\r\n" +
                            "      <Enabled>true</Enabled>\r\n" +
                            "      <UserId>" + System.Security.SecurityElement.Escape(userId) + "</UserId>\r\n" +
                            "      <Delay>PT0S</Delay>\r\n" +
                            "    </LogonTrigger>\r\n" +
                            "  </Triggers>\r\n" +
                            "  <Principals>\r\n" +
                            "    <Principal id=\"Author\">\r\n" +
                            "      <UserId>" + System.Security.SecurityElement.Escape(userId) + "</UserId>\r\n" +
                            "      <LogonType>InteractiveToken</LogonType>\r\n" +
                            "      <RunLevel>LeastPrivilege</RunLevel>\r\n" +
                            "    </Principal>\r\n" +
                            "  </Principals>\r\n" +
                            "  <Settings>\r\n" +
                            "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
                            "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
                            "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
                            "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
                            "    <Priority>4</Priority>\r\n" +
                            "    <Enabled>true</Enabled>\r\n" +
                            "  </Settings>\r\n" +
                            "  <Actions Context=\"Author\">\r\n" +
                            "    <Exec>\r\n" +
                            "      <Command>" + System.Security.SecurityElement.Escape(exe) + "</Command>\r\n" +
                            "      <Arguments>--minimized</Arguments>\r\n" +
                            "      <WorkingDirectory>" + System.Security.SecurityElement.Escape(workDir) + "</WorkingDirectory>\r\n" +
                            "    </Exec>\r\n" +
                            "  </Actions>\r\n" +
                            "</Task>";
                        File.WriteAllText(xmlPath, xml, Encoding.Unicode);
                        psi.Arguments = "/Create /F /TN \"AuraWall_FastStart\" /XML \"" + xmlPath + "\"";
                    }
                    else
                    {
                        psi.Arguments = "/Delete /F /TN \"AuraWall_FastStart\"";
                    }

                    using (Process p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(5000);
                    }
                }
                catch { }
                finally
                {
                    try { if (File.Exists(xmlPath)) File.Delete(xmlPath); } catch { }
                }
            });
        }

        public void Dispose()
        {
            _disposed = true;
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            CloseIdleCinema();
            if (_tickTimer != null) _tickTimer.Dispose();
            if (_ruleTimer != null) _ruleTimer.Dispose();
            if (_playlistTimer != null) _playlistTimer.Dispose();
            if (_desktopShell != null) _desktopShell.Dispose();
            if (_audio != null) _audio.Dispose();
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.ContextMenuStrip = null;
                    _trayIcon.Dispose();
                }
                catch { }
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                try { if (!_trayMenu.IsDisposed) _trayMenu.Dispose(); } catch { }
                _trayMenu = null;
            }
            ConfigStore.Flush();
            foreach (WallpaperHostForm h in Hosts)
            {
                if (!h.IsDisposed) h.Close();
            }
            Win32Desktop.RefreshDesktopWallpaper();
        }
    }

    internal class DarkTrayRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(11, 17, 32)))
                e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(40, 255, 255, 255)))
                e.Graphics.DrawRectangle(p, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Rectangle r = new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2);
            if (e.Item.Selected)
            {
                Color hi = e.Item.Text.Contains("Выход")
                    ? Color.FromArgb(55, 244, 63, 94)
                    : Color.FromArgb(45, 56, 189, 248);
                using (SolidBrush b = new SolidBrush(hi))
                    e.Graphics.FillRectangle(b, r);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen p = new Pen(Color.FromArgb(26, 255, 255, 255)))
                e.Graphics.DrawLine(p, 10, y, e.Item.Width - 10, y);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.White : e.Item.ForeColor;
            base.OnRenderItemText(e);
        }
    }
}
