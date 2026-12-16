using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace AuraWall
{
    public class ParamDef
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Type { get; set; } // "range", "color", "toggle", "select"
        public double Min { get; set; }
        public double Max { get; set; }
        public double Step { get; set; }
        public object DefaultValue { get; set; }
        public List<string> Options { get; set; }

        public ParamDef()
        {
            Options = new List<string>();
        }
    }

    public class WallpaperItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Type { get; set; } // "shader", "audio", "web", "video", "image", "url", "scene"
        public string Category { get; set; }
        public string Author { get; set; }
        public string Description { get; set; }
        public string EntryPath { get; set; } // relative to DataDir/presets or absolute file/URL
        public string AccentColor { get; set; }
        public bool IsBuiltIn { get; set; }
        public bool IsAudioReactive { get; set; }
        public bool IsFavorite { get; set; }
        public List<ParamDef> ParamSchema { get; set; }
        public Dictionary<string, object> Params { get; set; }

        public WallpaperItem()
        {
            ParamSchema = new List<ParamDef>();
            Params = new Dictionary<string, object>();
        }
    }

    public class Playlist
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> WallpaperIds { get; set; }
        public int IntervalSeconds { get; set; }
        public bool Shuffle { get; set; }

        public Playlist()
        {
            WallpaperIds = new List<string>();
            IntervalSeconds = 300;
        }
    }

    public class ClockSettings
    {
        public bool Enabled { get; set; }
        public string Style { get; set; } // "minimal", "glass", "neon", "poster"
        public string Font { get; set; }  // "Segoe UI", "Cascadia Mono", "Impact", "Georgia"
        public int FontSize { get; set; } // 36..140
        public string Position { get; set; } // "center", "top-center", "bottom-left", "bottom-right", "top-left", "top-right"
        public string TextColor { get; set; }
        public string GlowColor { get; set; }
        public int GlowStrength { get; set; } // 0..40
        public int Opacity { get; set; } // 20..100
        public bool Use24h { get; set; }
        public bool ShowSeconds { get; set; }
        public bool ShowDate { get; set; }
        public bool GlassBackdrop { get; set; }
        public bool VisualizerEnabled { get; set; }
        public string VisualizerStyle { get; set; } // "bars", "wave", "ring"
        public string VisualizerColor { get; set; }
        public int VisualizerHeight { get; set; } // 40..220
        public int VisualizerOpacity { get; set; } // 20..100
        public string CursorEffect { get; set; } // "none", "sparks", "comet", "ripples"
        public string CursorColor { get; set; }
        public bool SystemHudEnabled { get; set; }
        public string SystemHudPosition { get; set; } // "top-right", "top-left", "bottom-right", "bottom-left"
        public int DimmerStrength { get; set; } // 0..75
        public bool AutoNightDimmer { get; set; }
        public bool WarmNightFilter { get; set; }
        public bool ShowGreeting { get; set; }
        public string CustomGreeting { get; set; }
        public bool NowPlayingEnabled { get; set; }
        public string NowPlayingPosition { get; set; } // "bottom-left", "bottom-right", "top-left", "top-right", "bottom-center", "top-center"
        public string NowPlayingStyle { get; set; } // "glass", "neon", "minimal", "pill"
        public int NowPlayingScale { get; set; } // 75..150
        public int NowPlayingOpacity { get; set; } // 30..100
        public bool NowPlayingShowEq { get; set; }
        public bool NowPlayingShowSource { get; set; }
        public string NowPlayingTextColor { get; set; }
        public string NowPlayingAccentColor { get; set; }
        public double NowPlayingX { get; set; } // -1 = preset, 0..100 = free %
        public double NowPlayingY { get; set; }
        public bool WeatherEnabled { get; set; }
        public string WeatherCity { get; set; }
        public string WeatherPosition { get; set; } // "top-left", "top-right", "bottom-left", "bottom-right", "top-center"
        public string WeatherStyle { get; set; } // "pill", "card", "minimal"
        public string WeatherUnit { get; set; } // "C", "F"
        public int WeatherScale { get; set; } // 75..150
        public int WeatherOpacity { get; set; } // 30..100
        public bool WeatherShowDetails { get; set; } // wind + humidity
        public string WeatherTextColor { get; set; }
        public string WeatherAccentColor { get; set; }
        public double WeatherX { get; set; } // -1 = preset, 0..100 = free %
        public double WeatherY { get; set; }

        public ClockSettings()
        {
            Enabled = false;
            Style = "glass";
            Font = "Segoe UI";
            FontSize = 84;
            Position = "center";
            TextColor = "#ffffff";
            GlowColor = "#00f0ff";
            GlowStrength = 18;
            Opacity = 95;
            Use24h = true;
            ShowSeconds = true;
            ShowDate = true;
            GlassBackdrop = true;
            VisualizerEnabled = false;
            VisualizerStyle = "bars";
            VisualizerColor = "#38bdf8";
            VisualizerHeight = 110;
            VisualizerOpacity = 80;
            CursorEffect = "none";
            CursorColor = "#38bdf8";
            SystemHudEnabled = false;
            SystemHudPosition = "top-right";
            DimmerStrength = 0;
            AutoNightDimmer = false;
            WarmNightFilter = false;
            ShowGreeting = false;
            CustomGreeting = "";
            NowPlayingEnabled = false;
            NowPlayingPosition = "bottom-left";
            NowPlayingStyle = "glass";
            NowPlayingScale = 100;
            NowPlayingOpacity = 92;
            NowPlayingShowEq = true;
            NowPlayingShowSource = true;
            NowPlayingTextColor = "#f1f5f9";
            NowPlayingAccentColor = "#38bdf8";
            NowPlayingX = -1;
            NowPlayingY = -1;
            WeatherEnabled = false;
            WeatherCity = "";
            WeatherPosition = "top-left";
            WeatherStyle = "pill";
            WeatherUnit = "C";
            WeatherScale = 100;
            WeatherOpacity = 92;
            WeatherShowDetails = true;
            WeatherTextColor = "#e0f2fe";
            WeatherAccentColor = "#38bdf8";
            WeatherX = -1;
            WeatherY = -1;
        }
    }

    public class AppWallpaperRule
    {
        public string ProcessName { get; set; }
        public string WallpaperId { get; set; }
    }

    public class AutoSortRule
    {
        public string Id { get; set; }
        public string Extensions { get; set; } // ".exe,.lnk,.url"
        public string Keyword { get; set; }
        public string TargetContainerId { get; set; }
    }

    public class ContainerTab
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Mode { get; set; } // "manual" | "portal"
        public string PortalPath { get; set; }
        public List<string> Items { get; set; }

        public ContainerTab()
        {
            Id = "tab_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            Title = "Основная";
            Mode = "manual";
            PortalPath = "";
            Items = new List<string>();
        }
    }

    public class DesktopContainer
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool RolledUp { get; set; }
        public string RollUpMode { get; set; } // "dblclick" | "hover" | "none"
        public int Opacity { get; set; } // 20..95
        public int BorderRadius { get; set; } // 8..28
        public int IconSize { get; set; } // 28..64
        public string AccentColor { get; set; }
        public string ViewMode { get; set; } // "grid" | "list"
        public bool Locked { get; set; }
        public string SortBy { get; set; } // "custom" | "name" | "type" | "date"
        public string ActiveTabId { get; set; }
        public List<ContainerTab> Tabs { get; set; }

        public DesktopContainer()
        {
            Id = "box_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            Title = "Приложения";
            X = 48; Y = 84; Width = 340; Height = 280;
            RolledUp = false;
            RollUpMode = "dblclick";
            Opacity = 82;
            BorderRadius = 18;
            IconSize = 42;
            AccentColor = "#38bdf8";
            ViewMode = "grid";
            Locked = false;
            SortBy = "custom";
            Tabs = new List<ContainerTab>();
        }
    }

    public class DockItemConfig
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Target { get; set; } // exe path, URL, or "shell:RecycleBinFolder"
        public string IconGlyph { get; set; }
        public bool IsSeparator { get; set; }
    }

    public class DockConfig
    {
        public bool Enabled { get; set; }
        public string Position { get; set; } // "bottom" | "top" | "left" | "right"
        public string Visibility { get; set; } // "always" | "smart" | "floating"
        public int IconSize { get; set; } // 32..64
        public double Magnification { get; set; } // 1.0..2.0
        public int MagnifyRadius { get; set; } // 90..220
        public string AccentColor { get; set; }
        public int Opacity { get; set; } // 40..100
        public int CornerRadius { get; set; } // 8..28
        public int GlowIntensity { get; set; } // 0..100
        public bool HideWindowsTaskbar { get; set; }
        public bool ShowRunningApps { get; set; }
        public bool ReserveWorkArea { get; set; }
        public List<DockItemConfig> Items { get; set; }

        public DockConfig()
        {
            Enabled = false;
            Position = "bottom";
            Visibility = "floating";
            IconSize = 44;
            Magnification = 1.55;
            MagnifyRadius = 145;
            AccentColor = "#38bdf8";
            Opacity = 85;
            CornerRadius = 20;
            GlowIntensity = 0;
            HideWindowsTaskbar = true;
            ShowRunningApps = true;
            ReserveWorkArea = true;
            Items = new List<DockItemConfig>();
        }
    }

    public class TopBarConfig
    {
        public bool Enabled { get; set; }
        public int HeightPx { get; set; }
        public bool ShowWorkspaces { get; set; }
        public bool ShowActiveWindow { get; set; }
        public bool ShowSysStats { get; set; }
        public bool ShowMedia { get; set; }
        public bool ShowClock { get; set; }
        public bool ShowWeather { get; set; }
        public bool ShowTrayStatus { get; set; }
        public bool ReserveWorkArea { get; set; }
        public bool AutoHideOnMaximized { get; set; }
        public string AccentColor { get; set; }

        public TopBarConfig()
        {
            Enabled = false;
            HeightPx = 34;
            ShowWorkspaces = true;
            ShowActiveWindow = true;
            ShowSysStats = true;
            ShowMedia = true;
            ShowClock = true;
            ShowWeather = true;
            ShowTrayStatus = true;
            ReserveWorkArea = true;
            AutoHideOnMaximized = false;
            AccentColor = "#38bdf8";
        }
    }

    public class TwmConfig
    {
        public bool Enabled { get; set; }
        public string Layout { get; set; } // "bsp" | "columns" | "master"
        public int OuterGap { get; set; }
        public int InnerGap { get; set; }
        public string ExcludedProcesses { get; set; }

        public TwmConfig()
        {
            Enabled = false;
            Layout = "bsp";
            OuterGap = 12;
            InnerGap = 10;
            ExcludedProcesses = "aurawall,explorer,calc,calculatorapp,taskmgr,snippingtool";
        }
    }

    public class DesktopWidgetsConfig
    {
        public bool ShowCalendar { get; set; }
        public bool ShowWeatherSys { get; set; }
        public bool ShowMediaCard { get; set; }
        public int CalX { get; set; }
        public int CalY { get; set; }
        public int WthX { get; set; }
        public int WthY { get; set; }
        public int MedX { get; set; }
        public int MedY { get; set; }

        public DesktopWidgetsConfig()
        {
            ShowCalendar = false;
            ShowWeatherSys = false;
            ShowMediaCard = false;
            CalX = 32; CalY = 64;
            WthX = 224; WthY = 64;
            MedX = 32; MedY = 272;
        }
    }

    public class StartAppFolder
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> AppPaths { get; set; }

        public StartAppFolder()
        {
            Id = "sf_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            Name = "Folder";
            AppPaths = new List<string>();
        }
    }

    public class DesktopShellSettings
    {
        public bool ContainersVisible { get; set; }
        public bool QuickHideDoubleClick { get; set; }
        public List<DesktopContainer> Containers { get; set; }
        public List<AutoSortRule> AutoSortRules { get; set; }
        public List<StartAppFolder> StartFolders { get; set; }
        public DockConfig Dock { get; set; }
        public TopBarConfig TopBar { get; set; }
        public TwmConfig Twm { get; set; }
        public DesktopWidgetsConfig Widgets { get; set; }

        public DesktopShellSettings()
        {
            ContainersVisible = true;
            QuickHideDoubleClick = true;
            Containers = new List<DesktopContainer>();
            AutoSortRules = new List<AutoSortRule>();
            StartFolders = new List<StartAppFolder>();
            Dock = new DockConfig();
            TopBar = new TopBarConfig();
            Twm = new TwmConfig();
            Widgets = new DesktopWidgetsConfig();
        }
    }

    public class DayNightSettings
    {
        public bool Enabled { get; set; }
        public int DayStartHour { get; set; }
        public int NightStartHour { get; set; }
        public string DayWallpaperId { get; set; }
        public string NightWallpaperId { get; set; }

        public DayNightSettings()
        {
            Enabled = false;
            DayStartHour = 7;
            NightStartHour = 20;
            DayWallpaperId = "";
            NightWallpaperId = "";
        }
    }

    public class AppSettings
    {
        public string FullscreenAction { get; set; } // "pause", "mute", "none"
        public bool PauseOnMaximized { get; set; }
        public bool PauseOnBattery { get; set; }
        public int FpsLimit { get; set; } // 0 = unlimited, 60, 30, 15
        public bool AudioReactiveEnabled { get; set; }
        public double AudioSensitivity { get; set; }
        public bool StartWithWindows { get; set; }
        public bool StartMinimized { get; set; }
        public bool GlobalMute { get; set; }
        public bool GlobalPause { get; set; }
        public bool SpanMonitors { get; set; }
        public string ActivePlaylistId { get; set; }
        public bool PlaylistEnabled { get; set; }
        public string UpdateSourceDir { get; set; }
        public string UpdateManifestUrl { get; set; }
        public bool AutoUpdateEnabled { get; set; }
        public string SkippedUpdateVersion { get; set; }
        public string SnoozedUpdateUntilUtc { get; set; }
        public string Language { get; set; }
        public string UiTheme { get; set; } // "ice", "silver", "emerald", "amber", "crimson"
        public string TransitionStyle { get; set; } // "cinematic", "iris", "sweep", "fade", "none"
        public int IdleCinemaMinutes { get; set; } // 0 = off, 3, 5, 10, 15, 30
        public bool GlobalHotkeysEnabled { get; set; }
        public ClockSettings Clock { get; set; }
        public DayNightSettings DayNight { get; set; }
        public DesktopShellSettings DesktopShell { get; set; }
        public ConverterSettings Converter { get; set; }
        public List<AppWallpaperRule> AppRules { get; set; }
        public Dictionary<string, string> MonitorWallpapers { get; set; }

        public AppSettings()
        {
            FullscreenAction = "pause";
            PauseOnMaximized = false;
            PauseOnBattery = false;
            FpsLimit = 60;
            AudioReactiveEnabled = true;
            AudioSensitivity = 1.0;
            StartWithWindows = false;
            StartMinimized = false;
            GlobalMute = false;
            GlobalPause = false;
            SpanMonitors = false;
            ActivePlaylistId = "";
            PlaylistEnabled = false;
            UpdateSourceDir = @"C:\gemini wok\AuraWall";
            UpdateManifestUrl = AppUpdater.DefaultGitHubReleaseApi;
            AutoUpdateEnabled = true;
            SkippedUpdateVersion = "";
            SnoozedUpdateUntilUtc = "";
            Language = "ru";
            UiTheme = "ice";
            TransitionStyle = "cinematic";
            IdleCinemaMinutes = 0;
            GlobalHotkeysEnabled = true;
            Clock = new ClockSettings();
            DayNight = new DayNightSettings();
            DesktopShell = new DesktopShellSettings();
            Converter = new ConverterSettings();
            AppRules = new List<AppWallpaperRule>();
            MonitorWallpapers = new Dictionary<string, string>();
        }
    }

    public class AppStateData
    {
        public AppSettings Settings { get; set; }
        public List<WallpaperItem> Library { get; set; }
        public List<Playlist> Playlists { get; set; }

        public AppStateData()
        {
            Settings = new AppSettings();
            Library = new List<WallpaperItem>();
            Playlists = new List<Playlist>();
        }
    }

    public static class ConfigStore
    {
        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "AuraWall");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string PresetsDir
        {
            get
            {
                string dir = Path.Combine(DataDir, "presets");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string CustomScenesDir
        {
            get
            {
                string dir = Path.Combine(DataDir, "custom_scenes");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string DownloadsDir
        {
            get
            {
                string dir = Path.Combine(DataDir, "downloads");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string StateFilePath
        {
            get { return Path.Combine(DataDir, "state.json"); }
        }

        public static AppStateData Load()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    string json = File.ReadAllText(StateFilePath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    AppStateData data = ser.Deserialize<AppStateData>(json);
                    if (data != null)
                    {
                        if (data.Settings == null) data.Settings = new AppSettings();
                        if (data.Settings.Clock == null) data.Settings.Clock = new ClockSettings();
                        if (data.Settings.DayNight == null) data.Settings.DayNight = new DayNightSettings();
                        if (data.Settings.DesktopShell == null) data.Settings.DesktopShell = new DesktopShellSettings();
                        if (data.Settings.DesktopShell.Containers == null) data.Settings.DesktopShell.Containers = new List<DesktopContainer>();
                        if (data.Settings.DesktopShell.AutoSortRules == null) data.Settings.DesktopShell.AutoSortRules = new List<AutoSortRule>();
                        if (data.Settings.DesktopShell.Dock == null) data.Settings.DesktopShell.Dock = new DockConfig();
                        if (data.Settings.DesktopShell.TopBar == null) data.Settings.DesktopShell.TopBar = new TopBarConfig();
                        if (data.Settings.DesktopShell.Twm == null) data.Settings.DesktopShell.Twm = new TwmConfig();
                        if (data.Settings.MonitorWallpapers == null) data.Settings.MonitorWallpapers = new Dictionary<string, string>();
                        if (data.Library == null) data.Library = new List<WallpaperItem>();
                        if (data.Playlists == null) data.Playlists = new List<Playlist>();
                        return data;
                    }
                }
            }
            catch { }

            return new AppStateData();
        }

        private static readonly object _saveLock = new object();
        private static System.Threading.Timer _debounceTimer;
        private static AppStateData _pendingData;

        public static void SaveDebounced(AppStateData data, int delayMs = 350)
        {
            if (data == null) return;
            lock (_saveLock)
            {
                _pendingData = data;
                if (_debounceTimer == null)
                {
                    _debounceTimer = new System.Threading.Timer(delegate
                    {
                        Flush();
                    }, null, delayMs, System.Threading.Timeout.Infinite);
                }
                else
                {
                    try { _debounceTimer.Change(delayMs, System.Threading.Timeout.Infinite); }
                    catch { }
                }
            }
        }

        public static void Flush()
        {
            AppStateData toSave = null;
            lock (_saveLock)
            {
                toSave = _pendingData;
                _pendingData = null;
                if (_debounceTimer != null)
                {
                    try { _debounceTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite); }
                    catch { }
                }
            }
            if (toSave != null) Save(toSave);
        }

        public static void Save(AppStateData data)
        {
            lock (_saveLock)
            {
                _pendingData = null;
                try
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    string json = ser.Serialize(data);
                    string tmpPath = StateFilePath + ".tmp";
                    File.WriteAllText(tmpPath, json, new UTF8Encoding(false));
                    File.Copy(tmpPath, StateFilePath, true);
                    try { File.Delete(tmpPath); } catch { }
                }
                catch { }
            }
        }
    }
}
