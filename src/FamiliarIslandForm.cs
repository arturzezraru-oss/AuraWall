using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// AuraWall "Aura Island" — midnight violet-obsidian translucent glass Dynamic Island
    /// with per-pixel alpha UpdateLayeredWindow rendering (zero jagged TransparencyKey edges),
    /// dynamic AccentColor (Electric Violet -> Electric Cyan glow), localized UI via ShellL10n.Lang,
    /// UiFrameClock + Spring1D interruptible physics, and 5 floating-capsule modes:
    /// 0 = Media, 1 = File Shelf (NotchNook), 2 = Clipboard Vault (DynamicWin),
    /// 3 = Focus / Pomodoro & Calendar, 4 = Controls & 3D Visualizers.
    /// </summary>
    internal class FamiliarIslandForm : Form
    {
        public Color AccentColor = Color.FromArgb(139, 92, 246);     // Electric Violet #8B5CF6
        public Color SecondaryAccent = Color.FromArgb(56, 189, 248); // Electric Cyan #38BDF8
        public Action<string[]> OnConvertFiles;

        // Persistent lightweight session stores for File Shelf, Clipboard Vault & Lyrics Cache
        private static readonly List<string> _shelfFiles = new List<string>();
        private static readonly List<string> _clipHistory = new List<string>();
        private static readonly Dictionary<string, string> _lyricsCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> _lyricsInFlight = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _lyricsLock = new object();
        private const int MaxShelfFiles = 6;
        private const int MaxClipItems = 6;
        private const float LyricLineH = 16.5f;
        private const float LyricViewportH = 72f;

        private sealed class TimeoutWebClient : WebClient
        {
            private readonly int _timeoutMs;

            public TimeoutWebClient(int timeoutMs)
            {
                _timeoutMs = timeoutMs;
            }

            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest req = base.GetWebRequest(address);
                if (req != null)
                {
                    req.Timeout = _timeoutMs;
                    HttpWebRequest http = req as HttpWebRequest;
                    if (http != null)
                    {
                        http.ReadWriteTimeout = _timeoutMs;
                        http.UserAgent = "AuraWall/1.0 (Desktop Music Lyrics)";
                    }
                }
                return req;
            }
        }

        // Persistent Focus / Pomodoro state (stays accurate at 0% CPU even while Island is hidden)
        private static int _focusPresetMin = 25;
        private static float _focusTotalSec = 25f * 60f;
        private static float _focusPausedRemainSec = 25f * 60f;
        private static bool _focusRunning = false;
        private static DateTime _focusEndUtc = DateTime.MinValue;
        private static readonly int[] FocusPresets = new int[] { 5, 15, 25, 45 };

        private int _activeTab = 0; // 0=Media, 1=Shelf, 2=Clipboard, 3=Focus/Cal, 4=Controls/Setups
        private string _trackTitle = "";
        private string _trackArtist = "";
        private string _rawTitle = "";
        private string _rawArtist = "";
        private bool _hasRealTrack = false;
        private bool _isPlaying = false;
        private string _audioDeviceName = "";
        private List<Tuple<string, string>> _audioOuts = new List<Tuple<string, string>>();
        private int _audioOutIdx = 0;
        private int _volumePct = 70;
        private int _cpuPct = 0;
        private int _ramPct = 0;
        private bool _shuffleOn = false;
        private bool _repeatOn = false;
        private bool _dragOver = false;

        // Lyrics state for Tab 0 ("Music + Lyrics. NO ALT+TAB.")
        private bool _lyricsMode = false;
        private bool _lyricsLoading = false;
        private string _lyricsKeyLoaded = "";
        private string[] _lyricsLines = new string[0];
        private float _lyricsMaxScroll = 0f;

        private Action _onPrev;
        private Action _onPlayPause;
        private Action _onNext;
        private Action<int> _onSetVolume;
        private Action<string> _onSelectAudioOut;
        private Action<string> _onApplyPreset;
        private Action<string> _onApplySetup;
        private Action _onOpenSettings;

        // Per-pixel layered surface (zero TransparencyKey jaggies)
        private Bitmap _layerBmp;

        // Cached GDI+ resources (zero GC allocations during 120 FPS render)
        private readonly Font _fTitle = new Font("Segoe UI Semibold", 11.2f, FontStyle.Bold);
        private readonly Font _fSub = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        private readonly Font _fTiny = new Font("Consolas", 7.8f, FontStyle.Regular);
        private readonly Font _fTinyBold = new Font("Consolas", 7.6f, FontStyle.Bold);
        private readonly Font _fSmall = new Font("Segoe UI Semibold", 8.4f, FontStyle.Regular);
        private readonly Font _fLyric = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private readonly Font _fLyricBold = new Font("Segoe UI Semibold", 8.7f, FontStyle.Bold);
        private readonly Font _fBigClock = new Font("Segoe UI Light", 22f, FontStyle.Regular);
        private readonly Font _fTimer = new Font("Consolas", 11.0f, FontStyle.Bold);

        private readonly SolidBrush _bWhite = new SolidBrush(Color.FromArgb(246, 245, 255));
        private SolidBrush _bMuted;
        private SolidBrush _bDim;
        private SolidBrush _bWell;
        private SolidBrush _bHover;
        private SolidBrush _bPillActive;
        private readonly SolidBrush _bShadowOuter = new SolidBrush(Color.FromArgb(32, 4, 3, 12));
        private readonly SolidBrush _bShadowInner = new SolidBrush(Color.FromArgb(62, 5, 4, 16));

        private Pen _pGlassRim;
        private Pen _pRimTop;
        private Pen _pWellBorder;
        private Pen _pWaveMuted;
        private readonly Pen _pIcon = new Pen(Color.FromArgb(238, 236, 255), 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private Pen _pIconDim;
        private Pen _pDashed;

        private readonly StringFormat _sfEllipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfLeftMid = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        // Cached gradient brushes (invalidated only if AuraTheme.Version or AccentColor/SecondaryAccent changes)
        private Color _cachedAccent1 = Color.Empty;
        private Color _cachedAccent2 = Color.Empty;
        private int _cachedThemeVer = -1;
        private LinearGradientBrush _bCardGrad;
        private LinearGradientBrush _bDockGrad;
        private LinearGradientBrush _bArtGrad;
        private LinearGradientBrush _bAccentGradH;
        private LinearGradientBrush _bAccentGradV;
        private Pen _pAccentWave;
        private Pen _pAccentWaveGlow;
        private Pen _pFocusArc;

        // Pre-allocated waveform geometry (zero per-frame Array.Copy / heap allocations)
        private readonly PointF[] _wavePts = new PointF[48];
        private readonly GraphicsPath _waveActivePath = new GraphicsPath();
        private readonly GraphicsPath _waveRestPath = new GraphicsPath();
        private readonly Point[] _triPts = new Point[3];

        // Spring-driven animation & UiFrameClock state
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed = false;
        private readonly Spring1D _openSpring = Spring1D.Bouncy(0f);
        private readonly Spring1D _volSpring = new Spring1D(70f, 420f, 32f, 0.05f);
        private readonly Spring1D _tabSpring = new Spring1D(0f, 320f, 28f, 0.002f);
        private readonly Spring1D _copiedSpring = Spring1D.Bouncy(0f);
        private readonly Spring1D _lyricsSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _lyricsScrollSpring = new Spring1D(0f, 340f, 28f, 0.25f);
        private float _copiedHoldSec = 0f;

        private float _phase = 0f;
        private bool _closing = false;
        private int _targetY = 38;
        private int _startY = 14;
        private int _openedAtTick = 0;
        private int _hoverHit = -1;
        private bool _draggingVol = false;
        private float _fakeTrackPos = 0.62f;
        private string _mediaSourceName = "";
        private int _realPosSec = 0;
        private int _realDurSec = 0;
        private DateTime _realPosAnchorUtc = DateTime.MinValue;
        private Bitmap _mediaThumb = null;
        public Action<string> OnSelectMediaSource = null;

        public void SetMediaMetadata(string sourceName, int posSec, int durSec, Bitmap thumbnail)
        {
            _mediaSourceName = sourceName ?? "";
            _realPosSec = Math.Max(0, posSec);
            _realDurSec = Math.Max(0, durSec);
            _realPosAnchorUtc = DateTime.UtcNow;
            _mediaThumb = thumbnail;
            if (_realDurSec > 0)
            {
                _fakeTrackPos = Math.Max(0.02f, Math.Min(0.99f, (float)_realPosSec / (float)_realDurSec));
            }
            if (Visible && !IsDisposed && _activeTab == 0) RedrawLayered();
        }

        private readonly List<Tuple<Rectangle, int>> _hitZones = new List<Tuple<Rectangle, int>>();
        private Rectangle _volTrackRect = Rectangle.Empty;

        // Layout constants (with 12px outer padding for soft glass drop shadow + ambient glow)
        private const int Pad = 12;
        private const int CardW = 408;
        private const int CardH = 198;
        private const int DockW = 224;
        private const int DockH = 36;
        private const int DockGap = 10;

        public FamiliarIslandForm()
        {
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            SecondaryAccent = pal.Secondary;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AllowDrop = true;
            Size = new Size(CardW + Pad * 2, CardH + DockGap + DockH + Pad * 2);

            _frameHandler = new Action<float>(OnFrame);

            Deactivate += delegate
            {
                if (_dragOver) return;
                if (unchecked(Environment.TickCount - _openedAtTick) < 260) return;
                AnimateClose();
            };

            MouseMove += OnIslandMouseMove;
            MouseDown += OnIslandMouseDown;
            MouseUp += delegate { _draggingVol = false; };
            MouseWheel += OnIslandMouseWheel;
            MouseLeave += delegate { if (_hoverHit != -1) { _hoverHit = -1; RedrawLayered(); } };

            DragEnter += OnIslandDragEnter;
            DragOver += OnIslandDragOver;
            DragLeave += OnIslandDragLeave;
            DragDrop += OnIslandDragDrop;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x00080000; // WS_EX_TOOLWINDOW | WS_EX_LAYERED
                return cp;
            }
        }

        private static string T(string en, string ru, string uk)
        {
            string lang = ShellL10n.Lang ?? "en";
            if (string.Equals(lang, "uk", StringComparison.OrdinalIgnoreCase)) return uk;
            if (string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase)) return ru;
            return en;
        }

        private static CultureInfo GetLangCulture()
        {
            string lang = ShellL10n.Lang ?? "en";
            try
            {
                if (string.Equals(lang, "uk", StringComparison.OrdinalIgnoreCase)) return CultureInfo.GetCultureInfo("uk-UA");
                if (string.Equals(lang, "ru", StringComparison.OrdinalIgnoreCase)) return CultureInfo.GetCultureInfo("ru-RU");
            }
            catch { }
            return CultureInfo.InvariantCulture;
        }

        public void RefreshTheme()
        {
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            SecondaryAccent = pal.Secondary;
            _cachedThemeVer = -1;
            if (Visible && !IsDisposed && IsHandleCreated)
            {
                RedrawLayered();
            }
        }

        private void DisposeThemeResources()
        {
            try { if (_bCardGrad != null) { _bCardGrad.Dispose(); _bCardGrad = null; } } catch { }
            try { if (_bDockGrad != null) { _bDockGrad.Dispose(); _bDockGrad = null; } } catch { }
            try { if (_bMuted != null) { _bMuted.Dispose(); _bMuted = null; } } catch { }
            try { if (_bDim != null) { _bDim.Dispose(); _bDim = null; } } catch { }
            try { if (_bWell != null) { _bWell.Dispose(); _bWell = null; } } catch { }
            try { if (_bHover != null) { _bHover.Dispose(); _bHover = null; } } catch { }
            try { if (_bPillActive != null) { _bPillActive.Dispose(); _bPillActive = null; } } catch { }
            try { if (_pGlassRim != null) { _pGlassRim.Dispose(); _pGlassRim = null; } } catch { }
            try { if (_pRimTop != null) { _pRimTop.Dispose(); _pRimTop = null; } } catch { }
            try { if (_pWellBorder != null) { _pWellBorder.Dispose(); _pWellBorder = null; } } catch { }
            try { if (_pWaveMuted != null) { _pWaveMuted.Dispose(); _pWaveMuted = null; } } catch { }
            try { if (_pIconDim != null) { _pIconDim.Dispose(); _pIconDim = null; } } catch { }
            try { if (_pDashed != null) { _pDashed.Dispose(); _pDashed = null; } } catch { }
        }

        private void EnsureAccentResources()
        {
            int ver = AuraTheme.Version;
            bool themeDirty = (_cachedThemeVer != ver || _bCardGrad == null);
            bool accentDirty = (_cachedAccent1 != AccentColor || _cachedAccent2 != SecondaryAccent || _bAccentGradH == null);
            if (!themeDirty && !accentDirty)
                return;

            AuraThemePalette pal = AuraTheme.Current;
            Rectangle card = new Rectangle(Pad, Pad, CardW, CardH);

            if (themeDirty)
            {
                _cachedThemeVer = ver;
                DisposeThemeResources();

                _bCardGrad = new LinearGradientBrush(
                    card,
                    Color.FromArgb(228, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(238, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f);
                Rectangle dock = new Rectangle(Pad + (CardW - DockW) / 2, card.Bottom + DockGap, DockW, DockH);
                _bDockGrad = new LinearGradientBrush(
                    dock,
                    Color.FromArgb(226, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(236, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f);

                _bMuted = new SolidBrush(pal.TextMuted);
                _bDim = new SolidBrush(pal.TextDim);
                _bWell = new SolidBrush(Color.FromArgb(156, pal.BgVoid.R, pal.BgVoid.G, pal.BgVoid.B));
                _bHover = new SolidBrush(Color.FromArgb(36, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B));
                _bPillActive = new SolidBrush(Color.FromArgb(56, pal.Primary.R, pal.Primary.G, pal.Primary.B));

                _pGlassRim = new Pen(Color.FromArgb(66, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pRimTop = new Pen(Color.FromArgb(108, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f);
                _pWellBorder = new Pen(Color.FromArgb(40, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pWaveMuted = new Pen(Color.FromArgb(68, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                _pIconDim = new Pen(Color.FromArgb(136, pal.TextMuted.R, pal.TextMuted.G, pal.TextMuted.B), 1.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                _pDashed = new Pen(Color.FromArgb(95, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1.2f) { DashStyle = DashStyle.Dash };
            }

            if (accentDirty || themeDirty)
            {
                _cachedAccent1 = AccentColor;
                _cachedAccent2 = SecondaryAccent;
                DisposeAccentResources();

                Rectangle artRect = new Rectangle(card.X + 18, card.Y + 18, 54, 54);
                _bArtGrad = new LinearGradientBrush(
                    artRect,
                    Color.FromArgb(145, AccentColor.R / 2 + 18, AccentColor.G / 2 + 12, AccentColor.B / 2 + 28),
                    Color.FromArgb(215, pal.GlassCardOpaque.R, pal.GlassCardOpaque.G, pal.GlassCardOpaque.B),
                    135f);

                _bAccentGradH = new LinearGradientBrush(
                    new Rectangle(card.X + 18, card.Y, CardW - 36, 40),
                    AccentColor,
                    SecondaryAccent,
                    0f);

                _bAccentGradV = new LinearGradientBrush(
                    new Rectangle(card.Right - 56, card.Y + 24, 40, 40),
                    SecondaryAccent,
                    AccentColor,
                    90f);

                _pAccentWave = new Pen(_bAccentGradH, 2.2f)
                {
                    LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                _pAccentWaveGlow = new Pen(Color.FromArgb(72, AccentColor), 5.2f)
                {
                    LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                _pFocusArc = new Pen(_bAccentGradH, 4.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
            }
        }

        private void DisposeAccentResources()
        {
            try { if (_bArtGrad != null) { _bArtGrad.Dispose(); _bArtGrad = null; } } catch { }
            try { if (_bAccentGradH != null) { _bAccentGradH.Dispose(); _bAccentGradH = null; } } catch { }
            try { if (_bAccentGradV != null) { _bAccentGradV.Dispose(); _bAccentGradV = null; } } catch { }
            try { if (_pAccentWave != null) { _pAccentWave.Dispose(); _pAccentWave = null; } } catch { }
            try { if (_pAccentWaveGlow != null) { _pAccentWaveGlow.Dispose(); _pAccentWaveGlow = null; } } catch { }
            try { if (_pFocusArc != null) { _pFocusArc.Dispose(); _pFocusArc = null; } } catch { }
        }

        private void EnsureClockSubscribed()
        {
            if (!_clockSubscribed && !IsDisposed)
            {
                _clockSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void UnsubscribeClock()
        {
            if (_clockSubscribed)
            {
                _clockSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _closing = false;
                UnsubscribeClock();
            }
        }

        private static void TryCaptureClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText()) return;
                string txt = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(txt)) return;
                string trimmed = txt.Trim();
                if (trimmed.Length > 2000) trimmed = trimmed.Substring(0, 2000);

                for (int i = 0; i < _clipHistory.Count; i++)
                {
                    if (string.Equals(_clipHistory[i], trimmed, StringComparison.Ordinal))
                    {
                        if (i == 0) return;
                        _clipHistory.RemoveAt(i);
                        break;
                    }
                }
                _clipHistory.Insert(0, trimmed);
                while (_clipHistory.Count > MaxClipItems)
                {
                    _clipHistory.RemoveAt(_clipHistory.Count - 1);
                }
            }
            catch { }
        }

        private static float GetFocusRemainingSec()
        {
            if (!_focusRunning) return _focusPausedRemainSec;
            double rem = (_focusEndUtc - DateTime.UtcNow).TotalSeconds;
            if (rem <= 0.0)
            {
                _focusRunning = false;
                _focusPausedRemainSec = 0f;
                return 0f;
            }
            return (float)rem;
        }

        public void ShowIsland(
            Point anchorTopCenter,
            string trackRaw,
            bool isPlaying,
            int volumePct,
            int cpuPct,
            int ramPct,
            List<Tuple<string, string>> audioOuts,
            Action onPrev,
            Action onPlayPause,
            Action onNext,
            Action<int> onSetVolume,
            Action<string> onSelectAudioOut,
            Action<string> onApplyPreset,
            Action onOpenSettings,
            Action<string[]> onConvertFiles = null,
            Action<string> onApplySetup = null)
        {
            if (Visible && !_closing)
            {
                AnimateClose();
                return;
            }

            bool interruptingClose = Visible && _closing;

            TryCaptureClipboard();
            ParseTrack(trackRaw);
            _isPlaying = isPlaying;
            _volumePct = Math.Max(0, Math.Min(100, volumePct));
            _cpuPct = cpuPct;
            _ramPct = ramPct;
            _audioOuts = audioOuts ?? new List<Tuple<string, string>>();
            if (_audioOuts.Count > 0)
            {
                if (_audioOutIdx >= _audioOuts.Count) _audioOutIdx = 0;
                _audioDeviceName = _audioOuts[_audioOutIdx].Item2;
            }
            else
            {
                _audioDeviceName = T("System Audio Output", "Системный вывод звука", "Системний вивід звуку");
            }

            _onPrev = onPrev;
            _onPlayPause = onPlayPause;
            _onNext = onNext;
            _onSetVolume = onSetVolume;
            _onSelectAudioOut = onSelectAudioOut;
            _onApplyPreset = onApplyPreset;
            _onApplySetup = onApplySetup;
            _onOpenSettings = onOpenSettings;
            if (onConvertFiles != null) OnConvertFiles = onConvertFiles;
            if (_lyricsMode) RequestLyricsForCurrentTrack();

            Screen scr = Screen.FromPoint(anchorTopCenter);
            int x = anchorTopCenter.X - Width / 2;
            x = Math.Max(scr.Bounds.Left + 4, Math.Min(scr.Bounds.Right - Width - 4, x));
            _targetY = anchorTopCenter.Y - Pad + 4;
            _startY = _targetY - 22;

            _closing = false;
            _openedAtTick = Environment.TickCount;

            // Playful bouncy Dynamic Island spring on open; preserves velocity if interrupting mid-close!
            _openSpring.Stiffness = 340f;
            _openSpring.Damping = 22f;
            if (!interruptingClose)
            {
                _openSpring.Snap(0.02f);
                _volSpring.Snap(_volumePct);
                _tabSpring.Snap(_activeTab);
                Location = new Point(x, _startY);
                Show();
            }
            else
            {
                Left = x;
                _volSpring.Target = _volumePct;
            }
            _openSpring.Target = 1f;

            BringToFront();
            Win32Desktop.ForceForegroundWindow(this.Handle);
            RedrawLayered();
            EnsureClockSubscribed();
        }

        public void UpdateLiveMedia(string trackRaw, bool isPlaying, int volumePct, int cpuPct, int ramPct)
        {
            if (!Visible || IsDisposed) return;
            string prevKey = MakeLyricsKey(_rawArtist, _rawTitle);
            ParseTrack(trackRaw);
            string nextKey = MakeLyricsKey(_rawArtist, _rawTitle);
            if (_lyricsMode && !string.Equals(prevKey, nextKey, StringComparison.Ordinal))
            {
                RequestLyricsForCurrentTrack();
            }
            _isPlaying = isPlaying;
            if (!_draggingVol)
            {
                int clamped = Math.Max(0, Math.Min(100, volumePct));
                if (clamped != _volumePct)
                {
                    _volumePct = clamped;
                    _volSpring.Target = _volumePct;
                    EnsureClockSubscribed();
                }
            }
            _cpuPct = cpuPct;
            _ramPct = ramPct;
            if (_activeTab != 0) RedrawLayered();
        }

        private void ParseTrack(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                _hasRealTrack = false;
                _rawArtist = "";
                _rawTitle = "";
                _trackTitle = T("No Media Playing", "Нет активного медиа", "Медіа не відтворюється");
                _trackArtist = T("YouTube · Browsers · Spotify · VLC", "YouTube · Браузеры · Spotify · VLC", "YouTube · Браузери · Spotify · VLC");
                return;
            }
            _hasRealTrack = true;
            string s = raw.Trim();
            int sep = s.IndexOf(" - ", StringComparison.Ordinal);
            if (sep < 0) sep = s.IndexOf(" — ", StringComparison.Ordinal);
            if (sep > 0 && sep + 3 < s.Length)
            {
                _rawArtist = s.Substring(0, sep).Trim();
                _rawTitle = s.Substring(sep + 3).Trim();
                _trackArtist = _rawArtist;
                _trackTitle = _rawTitle;
            }
            else
            {
                _rawArtist = "";
                _rawTitle = s;
                _trackTitle = s;
                _trackArtist = T("Now Playing", "Сейчас играет", "Зараз грає");
            }
        }

        private static string MakeLyricsKey(string artist, string title)
        {
            string a = (artist ?? "").Trim().ToLowerInvariant();
            string t = (title ?? "").Trim().ToLowerInvariant();
            return a + "\n" + t;
        }

        private void RequestLyricsForCurrentTrack()
        {
            if (!_hasRealTrack || string.IsNullOrWhiteSpace(_rawTitle))
            {
                _lyricsLoading = false;
                _lyricsKeyLoaded = "";
                _lyricsLines = new string[0];
                _lyricsMaxScroll = 0f;
                _lyricsScrollSpring.Snap(0f);
                return;
            }

            string artist = _rawArtist ?? "";
            string title = _rawTitle ?? "";
            string key = MakeLyricsKey(artist, title);

            string cached;
            bool alreadyInFlight = false;
            lock (_lyricsLock)
            {
                if (_lyricsCache.TryGetValue(key, out cached))
                {
                    _lyricsLoading = false;
                    if (!string.Equals(_lyricsKeyLoaded, key, StringComparison.Ordinal))
                    {
                        ApplyLyricsText(key, cached);
                    }
                    return;
                }
                if (_lyricsInFlight.Contains(key))
                {
                    alreadyInFlight = true;
                }
                else
                {
                    _lyricsInFlight.Add(key);
                }
            }

            _lyricsLoading = true;
            _lyricsKeyLoaded = key;
            _lyricsLines = new string[0];
            _lyricsMaxScroll = 0f;
            _lyricsScrollSpring.Snap(0f);

            if (alreadyInFlight) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                string fetched = "";
                try
                {
                    try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                    string url = "https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(artist) +
                                 "&track_name=" + Uri.EscapeDataString(title);
                    using (TimeoutWebClient wc = new TimeoutWebClient(3000))
                    {
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString(url);
                        string plain = ExtractJsonStringField(json, "plainLyrics");
                        if (string.IsNullOrWhiteSpace(plain))
                        {
                            string synced = ExtractJsonStringField(json, "syncedLyrics");
                            if (!string.IsNullOrWhiteSpace(synced))
                            {
                                plain = StripLrcTimestamps(synced);
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(plain))
                        {
                            fetched = plain.Trim();
                        }
                    }
                }
                catch
                {
                    fetched = "";
                }
                finally
                {
                    lock (_lyricsLock)
                    {
                        _lyricsCache[key] = fetched;
                        _lyricsInFlight.Remove(key);
                    }
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(OnLyricsFetchCompleted));
                    }
                }
                catch { }
            });
        }

        private void OnLyricsFetchCompleted()
        {
            if (IsDisposed) return;
            string currentKey = MakeLyricsKey(_rawArtist, _rawTitle);
            string cached;
            bool found;
            lock (_lyricsLock)
            {
                found = _lyricsCache.TryGetValue(currentKey, out cached);
            }
            if (found)
            {
                _lyricsLoading = false;
                ApplyLyricsText(currentKey, cached);
                RedrawLayered();
            }
        }

        private void ApplyLyricsText(string key, string rawLyrics)
        {
            bool changed = !string.Equals(_lyricsKeyLoaded, key, StringComparison.Ordinal);
            _lyricsKeyLoaded = key;

            if (string.IsNullOrWhiteSpace(rawLyrics))
            {
                _lyricsLines = new string[0];
                _lyricsMaxScroll = 0f;
                _lyricsScrollSpring.Snap(0f);
                return;
            }

            List<string> wrapped = new List<string>();
            string[] rawLines = rawLyrics.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            bool prevEmpty = true;
            for (int i = 0; i < rawLines.Length; i++)
            {
                string line = rawLines[i].Trim();
                if (line.Length == 0)
                {
                    if (!prevEmpty && wrapped.Count > 0)
                    {
                        wrapped.Add("");
                        prevEmpty = true;
                    }
                    continue;
                }
                prevEmpty = false;
                WrapLyricLine(line, 44, wrapped);
            }

            _lyricsLines = wrapped.ToArray();
            float totalH = _lyricsLines.Length * LyricLineH;
            _lyricsMaxScroll = Math.Max(0f, totalH - LyricViewportH + 8f);
            if (changed || _lyricsScrollSpring.Target > _lyricsMaxScroll)
            {
                _lyricsScrollSpring.Snap(0f);
            }
        }

        private static void WrapLyricLine(string line, int maxChars, List<string> dest)
        {
            if (line.Length <= maxChars)
            {
                dest.Add(line);
                return;
            }
            int pos = 0;
            while (pos < line.Length)
            {
                int rem = line.Length - pos;
                if (rem <= maxChars)
                {
                    dest.Add(line.Substring(pos).Trim());
                    break;
                }
                int cut = line.LastIndexOf(' ', pos + maxChars, maxChars);
                if (cut <= pos) cut = pos + maxChars;
                string seg = line.Substring(pos, cut - pos).Trim();
                if (seg.Length > 0) dest.Add(seg);
                pos = cut;
                while (pos < line.Length && line[pos] == ' ') pos++;
            }
        }

        private static string StripLrcTimestamps(string synced)
        {
            StringBuilder sb = new StringBuilder(synced.Length);
            string[] lines = synced.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                int idx = 0;
                while (idx < ln.Length && ln[idx] == '[')
                {
                    int close = ln.IndexOf(']', idx);
                    if (close < 0) break;
                    idx = close + 1;
                }
                string text = (idx < ln.Length) ? ln.Substring(idx).Trim() : "";
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(text);
            }
            return sb.ToString();
        }

        private static string ExtractJsonStringField(string json, string fieldName)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(fieldName)) return null;
            string token = "\"" + fieldName + "\"";
            int searchFrom = 0;
            while (searchFrom < json.Length)
            {
                int keyPos = json.IndexOf(token, searchFrom, StringComparison.Ordinal);
                if (keyPos < 0) return null;
                int p = keyPos + token.Length;
                while (p < json.Length && char.IsWhiteSpace(json[p])) p++;
                if (p >= json.Length || json[p] != ':')
                {
                    searchFrom = keyPos + token.Length;
                    continue;
                }
                p++;
                while (p < json.Length && char.IsWhiteSpace(json[p])) p++;
                if (p >= json.Length) return null;

                if (json[p] == 'n') return null; // null literal
                if (json[p] != '"') return null;
                p++; // skip opening quote

                StringBuilder sb = new StringBuilder();
                while (p < json.Length)
                {
                    char c = json[p++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\' && p < json.Length)
                    {
                        char esc = json[p++];
                        if (esc == '"') sb.Append('"');
                        else if (esc == '\\') sb.Append('\\');
                        else if (esc == '/') sb.Append('/');
                        else if (esc == 'n') sb.Append('\n');
                        else if (esc == 'r') sb.Append('\r');
                        else if (esc == 't') sb.Append('\t');
                        else if (esc == 'b') sb.Append('\b');
                        else if (esc == 'f') sb.Append('\f');
                        else if (esc == 'u' && p + 4 <= json.Length)
                        {
                            int code;
                            if (int.TryParse(json.Substring(p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                sb.Append((char)code);
                                p += 4;
                            }
                        }
                        else sb.Append(esc);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }
            return null;
        }

        private void OnIslandMouseWheel(object sender, MouseEventArgs e)
        {
            if (_activeTab != 0 || !_lyricsMode || _lyricsMaxScroll <= 0f) return;
            float delta = (e.Delta > 0) ? -33f : 33f;
            float next = _lyricsScrollSpring.Target + delta;
            if (next < 0f) next = 0f;
            else if (next > _lyricsMaxScroll) next = _lyricsMaxScroll;
            _lyricsScrollSpring.Target = next;
            EnsureClockSubscribed();
        }

        public void AnimateClose()
        {
            if (!Visible || _closing) return;
            _closing = true;
            // Snappy damped close (no bounce on exit, preserves current position/velocity)
            _openSpring.Stiffness = 460f;
            _openSpring.Damping = 34f;
            _openSpring.Target = 0f;
            EnsureClockSubscribed();
        }

        private void OnFrame(float dt)
        {
            if (IsDisposed || !Visible)
            {
                UnsubscribeClock();
                return;
            }

            bool openMoving = _openSpring.Step(dt);
            bool volMoving = _volSpring.Step(dt);
            bool tabMoving = _tabSpring.Step(dt);
            bool lyricsMoving = _lyricsSpring.Step(dt);
            bool lyricsScrollMoving = _lyricsScrollSpring.Step(dt);

            if (_copiedHoldSec > 0f)
            {
                _copiedHoldSec -= dt;
                if (_copiedHoldSec <= 0f)
                {
                    _copiedHoldSec = 0f;
                    _copiedSpring.Target = 0f;
                }
            }
            bool copiedMoving = _copiedSpring.Step(dt) || _copiedHoldSec > 0f;

            if (_closing)
            {
                float v = _openSpring.Value;
                Top = _startY + (int)Math.Round((_targetY - _startY) * v);
                if (v <= 0.03f || !openMoving)
                {
                    _closing = false;
                    _openSpring.Snap(0f);
                    UnsubscribeClock();
                    Hide();
                    return;
                }
                RedrawLayered();
                return;
            }

            if (openMoving)
            {
                Top = _startY + (int)Math.Round((_targetY - _startY) * _openSpring.Value);
            }
            else if (Top != _targetY)
            {
                Top = _targetY;
            }

            bool liveTick = false;
            if (_activeTab == 0)
            {
                if (_isPlaying)
                {
                    _phase += 9.6f * dt;
                    _fakeTrackPos += 0.027f * dt;
                    if (_fakeTrackPos > 0.96f) _fakeTrackPos = 0.08f;
                }
                else
                {
                    _phase += 1.8f * dt;
                }
                liveTick = true;
            }
            else if (_activeTab == 3 && _focusRunning)
            {
                GetFocusRemainingSec();
                liveTick = true;
            }

            if (openMoving || volMoving || tabMoving || copiedMoving || lyricsMoving || lyricsScrollMoving || liveTick)
            {
                RedrawLayered();
            }
            else
            {
                // All springs settled on a static tab -> 0% CPU until next interaction
                UnsubscribeClock();
            }
        }

        private void OnIslandDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                _dragOver = true;
                if (_activeTab != 1)
                {
                    _activeTab = 1;
                    _tabSpring.Target = 1f;
                    EnsureClockSubscribed();
                }
                RedrawLayered();
            }
        }

        private void OnIslandDragOver(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnIslandDragLeave(object sender, EventArgs e)
        {
            if (_dragOver)
            {
                _dragOver = false;
                RedrawLayered();
            }
        }

        private void OnIslandDragDrop(object sender, DragEventArgs e)
        {
            _dragOver = false;
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (dropped != null)
                {
                    for (int i = 0; i < dropped.Length; i++)
                    {
                        string path = dropped[i];
                        if (string.IsNullOrWhiteSpace(path)) continue;
                        if (!File.Exists(path) && !Directory.Exists(path)) continue;

                        for (int j = _shelfFiles.Count - 1; j >= 0; j--)
                        {
                            if (string.Equals(_shelfFiles[j], path, StringComparison.OrdinalIgnoreCase))
                                _shelfFiles.RemoveAt(j);
                        }
                        _shelfFiles.Insert(0, path);
                        while (_shelfFiles.Count > MaxShelfFiles)
                        {
                            _shelfFiles.RemoveAt(_shelfFiles.Count - 1);
                        }
                    }
                }
            }
            _activeTab = 1;
            _tabSpring.Target = 1f;
            EnsureClockSubscribed();
            RedrawLayered();
        }

        private void OnIslandMouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingVol && _volTrackRect.Width > 0)
            {
                int pct = (int)Math.Round((e.X - _volTrackRect.X) * 100.0 / _volTrackRect.Width);
                _volumePct = Math.Max(0, Math.Min(100, pct));
                _volSpring.Target = _volumePct;
                EnsureClockSubscribed();
                if (_onSetVolume != null) _onSetVolume(_volumePct);
                RedrawLayered();
                return;
            }

            int found = -1;
            for (int i = 0; i < _hitZones.Count; i++)
            {
                if (_hitZones[i].Item1.Contains(e.Location))
                {
                    found = _hitZones[i].Item2;
                    break;
                }
            }
            if (found != _hoverHit)
            {
                _hoverHit = found;
                Cursor = (found >= 0) ? Cursors.Hand : Cursors.Default;
                RedrawLayered();
            }
        }

        private void OnIslandMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            if (_activeTab == 4 && _volTrackRect.Width > 0 && Rectangle.Inflate(_volTrackRect, 6, 12).Contains(e.Location))
            {
                _draggingVol = true;
                int pct = (int)Math.Round((e.X - _volTrackRect.X) * 100.0 / _volTrackRect.Width);
                _volumePct = Math.Max(0, Math.Min(100, pct));
                _volSpring.Target = _volumePct;
                EnsureClockSubscribed();
                if (_onSetVolume != null) _onSetVolume(_volumePct);
                RedrawLayered();
                return;
            }

            for (int i = 0; i < _hitZones.Count; i++)
            {
                if (_hitZones[i].Item1.Contains(e.Location))
                {
                    HandleHit(_hitZones[i].Item2);
                    return;
                }
            }
        }

        private void HandleHit(int id)
        {
            // Bottom 5-icon capsule docklet tabs: 100..104
            if (id >= 100 && id <= 104)
            {
                _activeTab = id - 100;
                _tabSpring.Target = _activeTab;
                if (_activeTab == 2) TryCaptureClipboard();
                EnsureClockSubscribed();
                RedrawLayered();
                return;
            }

            // Tab 0 Media controls: 1..7
            if (id == 1) { _shuffleOn = !_shuffleOn; RedrawLayered(); return; }
            if (id == 2) { _fakeTrackPos = 0.08f; if (_onPrev != null) _onPrev(); RedrawLayered(); return; }
            if (id == 3) { _isPlaying = !_isPlaying; if (_onPlayPause != null) _onPlayPause(); RedrawLayered(); return; }
            if (id == 4) { _fakeTrackPos = 0.08f; if (_onNext != null) _onNext(); RedrawLayered(); return; }
            if (id == 5) { _repeatOn = !_repeatOn; RedrawLayered(); return; }
            if (id == 6)
            {
                if (_audioOuts.Count > 1)
                {
                    _audioOutIdx = (_audioOutIdx + 1) % _audioOuts.Count;
                    _audioDeviceName = _audioOuts[_audioOutIdx].Item2;
                    if (_onSelectAudioOut != null) _onSelectAudioOut(_audioOuts[_audioOutIdx].Item1);
                    RedrawLayered();
                }
                return;
            }
            if (id == 7)
            {
                _lyricsMode = !_lyricsMode;
                _lyricsSpring.Target = _lyricsMode ? 1f : 0f;
                if (_lyricsMode) RequestLyricsForCurrentTrack();
                EnsureClockSubscribed();
                RedrawLayered();
                return;
            }

            // Tab 1 File Shelf actions: 200..205 open, 210..215 convert, 220..225 remove, 230 clear all
            if (id == 230)
            {
                _shelfFiles.Clear();
                RedrawLayered();
                return;
            }
            if (id >= 200 && id < 206)
            {
                int idx = id - 200;
                if (idx < _shelfFiles.Count)
                {
                    try { Process.Start(new ProcessStartInfo(_shelfFiles[idx]) { UseShellExecute = true }); } catch { }
                    AnimateClose();
                }
                return;
            }
            if (id >= 210 && id < 216)
            {
                int idx = id - 210;
                if (idx < _shelfFiles.Count && OnConvertFiles != null)
                {
                    string path = _shelfFiles[idx];
                    AnimateClose();
                    OnConvertFiles(new string[] { path });
                }
                return;
            }
            if (id >= 220 && id < 226)
            {
                int idx = id - 220;
                if (idx < _shelfFiles.Count)
                {
                    _shelfFiles.RemoveAt(idx);
                    RedrawLayered();
                }
                return;
            }

            // Tab 2 Clipboard Vault actions: 300..305 copy item, 310 clear history
            if (id == 310)
            {
                _clipHistory.Clear();
                RedrawLayered();
                return;
            }
            if (id >= 300 && id < 306)
            {
                int idx = id - 300;
                if (idx < _clipHistory.Count)
                {
                    try
                    {
                        Clipboard.SetText(_clipHistory[idx]);
                        _copiedSpring.Snap(0f);
                        _copiedSpring.Target = 1f;
                        _copiedHoldSec = 1.15f;
                        EnsureClockSubscribed();
                    }
                    catch { }
                    RedrawLayered();
                }
                return;
            }

            // Tab 3 Focus / Pomodoro actions: 400..403 presets, 410 Start/Pause, 411 Reset
            if (id >= 400 && id <= 403)
            {
                _focusPresetMin = FocusPresets[id - 400];
                _focusTotalSec = _focusPresetMin * 60f;
                _focusPausedRemainSec = _focusTotalSec;
                _focusRunning = false;
                RedrawLayered();
                return;
            }
            if (id == 410)
            {
                if (_focusRunning)
                {
                    _focusPausedRemainSec = GetFocusRemainingSec();
                    _focusRunning = false;
                }
                else
                {
                    if (_focusPausedRemainSec <= 1f) _focusPausedRemainSec = _focusTotalSec;
                    _focusEndUtc = DateTime.UtcNow.AddSeconds(_focusPausedRemainSec);
                    _focusRunning = true;
                    EnsureClockSubscribed();
                }
                RedrawLayered();
                return;
            }
            if (id == 411)
            {
                _focusRunning = false;
                _focusPausedRemainSec = _focusTotalSec;
                RedrawLayered();
                return;
            }

            // Tab 4 Controls & One-Click Setups: 20 Mute, 21 Settings, 30..33 Setups
            if (id == 20)
            {
                _volumePct = (_volumePct == 0) ? 70 : 0;
                _volSpring.Target = _volumePct;
                EnsureClockSubscribed();
                if (_onSetVolume != null) _onSetVolume(_volumePct);
                RedrawLayered();
                return;
            }
            if (id == 21)
            {
                if (_onOpenSettings != null) _onOpenSettings();
                AnimateClose();
                return;
            }
            if (id == 30) { ApplySetup("setup_violet"); }
            else if (id == 31) { ApplySetup("setup_ribbons"); }
            else if (id == 32) { ApplySetup("setup_cyan"); }
            else if (id == 33) { ApplySetup("setup_minimal"); }
        }

        private void ApplySetup(string setupId)
        {
            if (_onApplySetup != null) _onApplySetup(setupId);
            else if (_onApplyPreset != null) _onApplyPreset(setupId);
            AnimateClose();
        }

        private void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                EnsureAccentResources();

                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                }

                float openClamped = MotionCurves.Clamp01(_openSpring.Value);
                float easeAlpha = MotionCurves.EaseOutEmil(openClamped);
                byte layerAlpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(255f * easeAlpha)));

                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    _hitZones.Clear();
                    _volTrackRect = Rectangle.Empty;

                    Rectangle card = new Rectangle(Pad, Pad, CardW, CardH);

                    // Soft feathered obsidian + violet ambient outer drop glow (zero jagged edges)
                    using (GraphicsPath shOut = GdiPool.MakeRoundRect(new Rectangle(card.X - 4, card.Y + 2, card.Width + 8, card.Height + 7), 27))
                        g.FillPath(_bShadowOuter, shOut);
                    using (GraphicsPath shIn = GdiPool.MakeRoundRect(new Rectangle(card.X - 2, card.Y + 2, card.Width + 4, card.Height + 4), 25))
                        g.FillPath(_bShadowInner, shIn);
                    using (GraphicsPath glowRim = GdiPool.MakeRoundRect(new Rectangle(card.X - 1, card.Y - 1, card.Width + 2, card.Height + 2), 24))
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(30, AccentColor), 2.2f), glowRim);

                    // Main Midnight Violet-Obsidian translucent glass body
                    using (GraphicsPath cp = GdiPool.MakeRoundRect(card, 23))
                    {
                        g.FillPath(_bCardGrad, cp);
                        g.DrawPath(_dragOver ? GdiPool.GetPen(SecondaryAccent, 1.6f) : _pGlassRim, cp);
                    }
                    // Luminous top glass specular rim
                    g.DrawLine(_pRimTop, card.X + 28, card.Y + 1, card.Right - 28, card.Y + 1);

                    if (_activeTab == 0) PaintMediaTab(g, card);
                    else if (_activeTab == 1) PaintShelfTab(g, card);
                    else if (_activeTab == 2) PaintClipboardTab(g, card);
                    else if (_activeTab == 3) PaintFocusCalendarTab(g, card);
                    else PaintControlsVisualizersTab(g, card);

                    // Floating 5-icon secondary capsule docklet beneath the card
                    Rectangle dock = new Rectangle(card.X + (CardW - DockW) / 2, card.Bottom + DockGap, DockW, DockH);
                    using (GraphicsPath dSh = GdiPool.MakeRoundRect(new Rectangle(dock.X - 2, dock.Y + 2, dock.Width + 4, dock.Height + 4), (DockH + 4) / 2))
                        g.FillPath(_bShadowInner, dSh);
                    using (GraphicsPath dp = GdiPool.MakeRoundRect(dock, DockH / 2))
                    {
                        g.FillPath(_bDockGrad, dp);
                        g.DrawPath(_pGlassRim, dp);
                    }
                    g.DrawLine(_pRimTop, dock.X + 20, dock.Y + 1, dock.Right - 20, dock.Y + 1);

                    float slotW = (dock.Width - 8f) / 5f;
                    float clampedTab = Math.Max(0f, Math.Min(4f, _tabSpring.Value));
                    RectangleF activePill = new RectangleF(dock.X + 4f + clampedTab * slotW, dock.Y + 4f, slotW, DockH - 8f);
                    using (GraphicsPath ap = GdiPool.MakeRoundRectF(activePill, activePill.Height * 0.5f))
                    {
                        g.FillPath(_bPillActive, ap);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(115, AccentColor), 1f), ap);
                    }

                    for (int i = 0; i < 5; i++)
                    {
                        Rectangle r = new Rectangle((int)Math.Round(dock.X + 4f + i * slotW), dock.Y + 4, (int)Math.Round(slotW), DockH - 8);
                        int hitId = 100 + i;
                        _hitZones.Add(Tuple.Create(r, hitId));
                        if (_activeTab != i && _hoverHit == hitId)
                        {
                            using (GraphicsPath sp = GdiPool.MakeRoundRect(r, r.Height / 2))
                                g.FillPath(_bHover, sp);
                        }
                        DrawDockletIcon(g, r, i, _activeTab == i);
                    }
                }

                // Present via UpdateLayeredWindow
                IntPtr sdc = ShellNative.GetDC(IntPtr.Zero);
                IntPtr mdc = ShellNative.CreateCompatibleDC(sdc);
                IntPtr hbBmp = IntPtr.Zero, ob = IntPtr.Zero;
                try
                {
                    hbBmp = _layerBmp.GetHbitmap(Color.FromArgb(0));
                    ob = ShellNative.SelectObject(mdc, hbBmp);
                    ShellNative.SIZE sz = new ShellNative.SIZE { cx = Width, cy = Height };
                    ShellNative.POINT src = new ShellNative.POINT { x = 0, y = 0 };
                    ShellNative.POINT dst = new ShellNative.POINT { x = Left, y = Top };
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = layerAlpha, AlphaFormat = 1 };
                    ShellNative.UpdateLayeredWindow(this.Handle, sdc, ref dst, ref sz, mdc, ref src, 0, ref bf, 2);
                }
                finally
                {
                    if (ob != IntPtr.Zero) ShellNative.SelectObject(mdc, ob);
                    if (hbBmp != IntPtr.Zero) ShellNative.DeleteObject(hbBmp);
                    ShellNative.DeleteDC(mdc);
                    ShellNative.ReleaseDC(IntPtr.Zero, sdc);
                }
            }
            catch { }
        }

        private void PaintMediaTab(Graphics g, Rectangle card)
        {
            // 1) Album art rounded square (54x54) — real YouTube/Spotify/Browser cover when available, else Violet -> Cyan disc glow
            Rectangle art = new Rectangle(card.X + 18, card.Y + 18, 54, 54);
            using (GraphicsPath ap = GdiPool.MakeRoundRect(art, 13))
            {
                if (_mediaThumb != null)
                {
                    GraphicsState artSaved = g.Save();
                    try
                    {
                        g.SetClip(ap);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(_mediaThumb, art);
                    }
                    catch { g.FillPath(_bArtGrad, ap); }
                    finally { g.Restore(artSaved); }
                    g.DrawPath(_pGlassRim, ap);
                }
                else
                {
                    g.FillPath(_bArtGrad, ap);
                    g.DrawPath(_pGlassRim, ap);
                    g.DrawEllipse(GdiPool.GetPen(Color.FromArgb(190, SecondaryAccent), 2f), art.X + 12, art.Y + 12, 30, 30);
                    g.DrawEllipse(GdiPool.GetPen(Color.FromArgb(130, AccentColor), 1.4f), art.X + 17, art.Y + 17, 20, 20);
                    g.FillEllipse(GdiPool.GetBrush(AccentColor), art.X + 23, art.Y + 23, 8, 8);
                }
            }

            // 2) Track title & artist (with active browser/player source badge)
            int textX = art.Right + 14;
            int textW = card.Right - textX - 58;
            g.DrawString(_trackTitle, _fTitle, _bWhite, new RectangleF(textX, card.Y + 21, textW, 24), _sfEllipsis);
            string subLine = !string.IsNullOrEmpty(_mediaSourceName) && _hasRealTrack
                ? (_trackArtist + "  ·  " + _mediaSourceName)
                : _trackArtist;
            g.DrawString(subLine, _fSub, _bMuted, new RectangleF(textX, card.Y + 45, textW, 20), _sfEllipsis);

            // 3) 4-bar Violet -> Cyan animated equalizer on top-right
            int eqX = card.Right - 48;
            int eqBaseY = card.Y + 50;
            for (int b = 0; b < 4; b++)
            {
                float h = _isPlaying
                    ? 6f + 18f * (0.5f + 0.5f * (float)Math.Sin(_phase * 1.45f + b * 1.35f))
                    : 5f + (b % 2) * 3f;
                int bh = (int)h;
                using (GraphicsPath bp = GdiPool.MakeRoundRect(new Rectangle(eqX + b * 7, eqBaseY - bh / 2, 4, bh), 2))
                    g.FillPath(_bAccentGradV, bp);
            }

            float lyricsT = MotionCurves.Clamp01(_lyricsSpring.Value);
            if (lyricsT >= 0.45f)
            {
                // 4-5) Smooth scrollable Lyrics viewport ("Music + Lyrics. NO ALT+TAB.")
                float slideY = (1f - lyricsT) * 10f;
                Rectangle box = new Rectangle(card.X + 16, card.Y + 78 + (int)Math.Round(slideY), card.Width - 32, 84);
                using (GraphicsPath lp = GdiPool.MakeRoundRect(box, 12))
                {
                    g.FillPath(_bWell, lp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(72, AccentColor), 1f), lp);
                }

                if (!_hasRealTrack)
                {
                    g.DrawString(
                        T("Play a song to view lyrics", "Включите трек для текста", "Увімкніть трек для тексту"),
                        _fSmall, _bMuted, box, _sfCenter);
                }
                else if (_lyricsLoading)
                {
                    g.DrawString(
                        T("Searching lyrics...", "Поиск текста песни...", "Пошук тексту пісні..."),
                        _fSmall, GdiPool.GetBrush(SecondaryAccent), box, _sfCenter);
                }
                else if (_lyricsLines.Length == 0)
                {
                    g.DrawString(
                        T("No lyrics found for this track", "Текст для этого трека не найден", "Текст для цього треку не знайдено"),
                        _fSmall, _bMuted, box, _sfCenter);
                }
                else
                {
                    Rectangle clipRect = new Rectangle(box.X + 10, box.Y + 6, box.Width - 24, box.Height - 12);
                    GraphicsState saved = g.Save();
                    try
                    {
                        g.SetClip(clipRect);
                        float scrollY = _lyricsScrollSpring.Value;
                        int firstLine = Math.Max(0, (int)Math.Floor(scrollY / LyricLineH) - 1);
                        int lastLine = Math.Min(_lyricsLines.Length - 1, firstLine + 7);
                        float focusY = clipRect.Y + clipRect.Height * 0.34f;

                        for (int i = firstLine; i <= lastLine; i++)
                        {
                            float ly = clipRect.Y + i * LyricLineH - scrollY;
                            if (ly + LyricLineH < clipRect.Y || ly > clipRect.Bottom) continue;
                            string line = _lyricsLines[i];
                            if (line.Length == 0) continue;

                            float dist = Math.Abs((ly + LyricLineH * 0.5f) - focusY);
                            Font lineFont = (dist < 11f) ? _fLyricBold : _fLyric;
                            Brush lineBrush = (dist < 11f) ? _bWhite : ((dist < 28f) ? _bMuted : _bDim);
                            g.DrawString(line, lineFont, lineBrush, new RectangleF(clipRect.X, ly, clipRect.Width, LyricLineH + 2f), _sfEllipsis);
                        }
                    }
                    finally
                    {
                        g.Restore(saved);
                    }

                    // Sleek thin scrollbar pill on right edge
                    if (_lyricsMaxScroll > 0.5f)
                    {
                        int trackX = box.Right - 7;
                        int trackY = box.Y + 8;
                        int trackH = box.Height - 16;
                        Color rb = AuraTheme.Current.RimBase;
                        g.FillRectangle(GdiPool.GetBrush(Color.FromArgb(34, rb.R, rb.G, rb.B)), trackX, trackY, 3, trackH);
                        float frac = MotionCurves.Clamp01(_lyricsScrollSpring.Value / _lyricsMaxScroll);
                        int thumbH = Math.Max(14, (int)Math.Round(trackH * (LyricViewportH / (LyricViewportH + _lyricsMaxScroll))));
                        int thumbY = trackY + (int)Math.Round((trackH - thumbH) * frac);
                        using (GraphicsPath tp = GdiPool.MakeRoundRect(new Rectangle(trackX, thumbY, 3, thumbH), 1))
                            g.FillPath(GdiPool.GetBrush(SecondaryAccent), tp);
                    }
                }
            }
            else
            {
                // 4) Glowing Violet -> Cyan sinusoidal waveform progress bar (zero-allocation reusable GraphicsPath)
                int waveX = card.X + 18;
                int waveY = card.Y + 96;
                int waveW = card.Width - 36;
                int splitIdx = Math.Max(2, Math.Min(_wavePts.Length - 2, (int)(_wavePts.Length * _fakeTrackPos)));
                for (int i = 0; i < _wavePts.Length; i++)
                {
                    float t = i / (float)(_wavePts.Length - 1);
                    float amp = (_isPlaying && i <= splitIdx) ? 4.0f : 0.7f;
                    float yOff = (float)Math.Sin(t * 28.0 + _phase * 1.15) * amp;
                    _wavePts[i] = new PointF(waveX + t * waveW, waveY + yOff);
                }

                _waveActivePath.Reset();
                _waveActivePath.StartFigure();
                for (int i = 0; i < splitIdx; i++)
                {
                    _waveActivePath.AddLine(_wavePts[i], _wavePts[i + 1]);
                }
                g.DrawPath(_pAccentWaveGlow, _waveActivePath);
                g.DrawPath(_pAccentWave, _waveActivePath);

                if (splitIdx < _wavePts.Length - 1)
                {
                    _waveRestPath.Reset();
                    _waveRestPath.StartFigure();
                    for (int i = splitIdx; i < _wavePts.Length - 1; i++)
                    {
                        _waveRestPath.AddLine(_wavePts[i], _wavePts[i + 1]);
                    }
                    g.DrawPath(_pWaveMuted, _waveRestPath);
                }

                // Glowing Electric Cyan playhead orb
                PointF head = _wavePts[splitIdx];
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(62, SecondaryAccent)), head.X - 7.5f, head.Y - 7.5f, 15f, 15f);
                g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), head.X - 3.5f, head.Y - 3.5f, 7f, 7f);

                // Elapsed / remaining timestamps (real SMTC timeline when available!)
                int totalSec = _realDurSec > 0 ? _realDurSec : 204;
                int curSec;
                if (_realDurSec > 0)
                {
                    double liveSec = _realPosSec + (_isPlaying && _realPosAnchorUtc != DateTime.MinValue ? Math.Max(0.0, (DateTime.UtcNow - _realPosAnchorUtc).TotalSeconds) : 0.0);
                    curSec = Math.Max(0, Math.Min(totalSec, (int)Math.Round(liveSec)));
                    _fakeTrackPos = Math.Max(0.02f, Math.Min(0.99f, (float)curSec / (float)totalSec));
                }
                else
                {
                    curSec = (int)(totalSec * _fakeTrackPos);
                }
                int remSec = Math.Max(0, totalSec - curSec);
                string sCur = (curSec / 60) + ":" + (curSec % 60).ToString("D2");
                string sRem = "-" + (remSec / 60) + ":" + (remSec % 60).ToString("D2");
                g.DrawString(sCur, _fTiny, _bDim, waveX, waveY + 9);
                SizeF remSz = g.MeasureString(sRem, _fTiny);
                g.DrawString(sRem, _fTiny, _bDim, waveX + waveW - remSz.Width, waveY + 9);

                // 5) Transport controls (Shuffle, Prev, Play/Pause, Next, Repeat)
                int cy = card.Y + 138;
                int cx = card.X + card.Width / 2;
                for (int i = 0; i < 5; i++)
                {
                    int bx = cx + (i - 2) * 50;
                    int sz = (i == 2) ? 36 : 30;
                    Rectangle br = new Rectangle(bx - sz / 2, cy - sz / 2, sz, sz);
                    int hitId = i + 1;
                    _hitZones.Add(Tuple.Create(br, hitId));
                    if (i == 2)
                    {
                        using (GraphicsPath pp = GdiPool.MakeRoundRect(br, sz / 2))
                        {
                            g.FillPath(_hoverHit == hitId ? _bPillActive : _bHover, pp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(110, AccentColor), 1f), pp);
                        }
                    }
                    else if (_hoverHit == hitId)
                    {
                        using (GraphicsPath hp = GdiPool.MakeRoundRect(br, sz / 2))
                            g.FillPath(_bHover, hp);
                    }
                    DrawTransportGlyph(g, br, i);
                }
            }

            // 6) Bottom row: audio output device switcher (left) + compact transport (when lyrics ON) + Lyrics pill button (right)
            Rectangle lyricsBtn = new Rectangle(card.Right - 84, card.Bottom - 28, 68, 20);
            int devW = _lyricsMode ? (card.Width - 186) : (card.Width - 108);
            Rectangle devRect = new Rectangle(card.X + 16, card.Bottom - 28, devW, 20);
            _hitZones.Add(Tuple.Create(devRect, 6));
            _hitZones.Add(Tuple.Create(lyricsBtn, 7));

            if (_hoverHit == 6)
            {
                using (GraphicsPath dp = GdiPool.MakeRoundRect(devRect, 7))
                    g.FillPath(_bHover, dp);
            }
            g.DrawString("🔊  " + _audioDeviceName, _fTiny, _hoverHit == 6 ? _bWhite : _bMuted, new RectangleF(devRect.X + 6, devRect.Y + 2, devRect.Width - 10, 16), _sfEllipsis);

            if (_lyricsMode)
            {
                // Compact Prev / Play-Pause / Next controls right next to Lyrics pill
                int miniStartX = devRect.Right + 6;
                for (int m = 0; m < 3; m++)
                {
                    Rectangle mr = new Rectangle(miniStartX + m * 24, card.Bottom - 28, 22, 20);
                    int mHit = 2 + m; // reuses Prev(2), PlayPause(3), Next(4)
                    _hitZones.Add(Tuple.Create(mr, mHit));
                    if (_hoverHit == mHit)
                    {
                        using (GraphicsPath mp = GdiPool.MakeRoundRect(mr, 6))
                            g.FillPath(_bHover, mp);
                    }
                    DrawMiniTransportGlyph(g, mr, m);
                }
            }

            using (GraphicsPath lpBtn = GdiPool.MakeRoundRect(lyricsBtn, 10))
            {
                g.FillPath(_lyricsMode ? _bPillActive : (_hoverHit == 7 ? _bHover : _bWell), lpBtn);
                g.DrawPath(_lyricsMode
                    ? GdiPool.GetPen(Color.FromArgb(150, SecondaryAccent), 1f)
                    : (_hoverHit == 7 ? GdiPool.GetPen(Color.FromArgb(115, AccentColor), 1f) : _pWellBorder), lpBtn);
            }
            string lyricsLbl = T("♪ Lyrics", "♪ Текст", "♪ Текст");
            g.DrawString(lyricsLbl, _fTinyBold, _lyricsMode ? GdiPool.GetBrush(SecondaryAccent) : (_hoverHit == 7 ? _bWhite : _bMuted), lyricsBtn, _sfCenter);
        }

        private void PaintShelfTab(Graphics g, Rectangle card)
        {
            string header = T("FILE SHELF · DROP TRAY", "ПОЛКА ФАЙЛОВ · ЛОТОК", "ПОЛИЦЯ ФАЙЛІВ · ЛОТОК");
            g.DrawString(header, _fTinyBold, GdiPool.GetBrush(SecondaryAccent), card.X + 18, card.Y + 14);

            string countLbl = _shelfFiles.Count + "/" + MaxShelfFiles;
            g.DrawString(countLbl, _fTiny, _bDim, card.Right - 96, card.Y + 14);

            if (_shelfFiles.Count > 0)
            {
                Rectangle clearBtn = new Rectangle(card.Right - 68, card.Y + 11, 50, 18);
                _hitZones.Add(Tuple.Create(clearBtn, 230));
                using (GraphicsPath cp = GdiPool.MakeRoundRect(clearBtn, 6))
                    g.FillPath(_hoverHit == 230 ? _bPillActive : _bHover, cp);
                g.DrawString(T("Clear", "Очист.", "Очист."), _fTiny, _bMuted, clearBtn, _sfCenter);
            }

            if (_shelfFiles.Count == 0)
            {
                Rectangle dropBox = new Rectangle(card.X + 18, card.Y + 40, card.Width - 36, card.Height - 58);
                using (GraphicsPath dp = GdiPool.MakeRoundRect(dropBox, 14))
                {
                    g.FillPath(_dragOver ? _bHover : _bWell, dp);
                    g.DrawPath(_dragOver ? GdiPool.GetPen(SecondaryAccent, 1.5f) : _pDashed, dp);
                }
                g.DrawString(
                    T("Drop files here to stage (up to 6)", "Перетащите файлы сюда (до 6)", "Перетягніть файли сюди (до 6)"),
                    _fSmall, _bWhite, new RectangleF(dropBox.X, dropBox.Y + 44, dropBox.Width, 22), _sfCenter);
                g.DrawString(
                    T("Click to open · ⚡ Quick Convert · × Remove", "Клик — открыть · ⚡ Конверт · × Убрать", "Клік — відкрити · ⚡ Конверт · × Прибрати"),
                    _fTiny, _bMuted, new RectangleF(dropBox.X, dropBox.Y + 68, dropBox.Width, 18), _sfCenter);
                return;
            }

            int startX = card.X + 18;
            int startY = card.Y + 40;
            int colW = (card.Width - 44) / 2;
            int rowH = 42;
            int gap = 8;

            for (int i = 0; i < _shelfFiles.Count && i < MaxShelfFiles; i++)
            {
                int col = i % 2;
                int row = i / 2;
                Rectangle tile = new Rectangle(startX + col * (colW + gap), startY + row * (rowH + 6), colW, rowH);
                int openId = 200 + i;
                int convId = 210 + i;
                int remId = 220 + i;

                Rectangle remBtn = new Rectangle(tile.Right - 22, tile.Y + 10, 18, 22);
                Rectangle convBtn = new Rectangle(tile.Right - 44, tile.Y + 10, 20, 22);
                Rectangle openArea = new Rectangle(tile.X, tile.Y, tile.Width - (OnConvertFiles != null ? 46 : 24), tile.Height);

                // Register small action buttons BEFORE tile open area so hit-test prioritizes them
                _hitZones.Add(Tuple.Create(remBtn, remId));
                if (OnConvertFiles != null) _hitZones.Add(Tuple.Create(convBtn, convId));
                _hitZones.Add(Tuple.Create(openArea, openId));

                using (GraphicsPath tp = GdiPool.MakeRoundRect(tile, 10))
                {
                    g.FillPath(_hoverHit == openId ? _bHover : _bWell, tp);
                    g.DrawPath(_hoverHit == openId ? GdiPool.GetPen(Color.FromArgb(120, AccentColor), 1f) : _pWellBorder, tp);
                }

                // Accent dot + filename + extension
                g.FillEllipse(GdiPool.GetBrush(AccentColor), tile.X + 9, tile.Y + 17, 6, 6);
                string fileName = Path.GetFileName(_shelfFiles[i]);
                if (string.IsNullOrEmpty(fileName)) fileName = _shelfFiles[i];
                int nameW = Math.Max(40, openArea.Width - 22);
                g.DrawString(fileName, _fSmall, _bWhite, new RectangleF(tile.X + 20, tile.Y + 5, nameW, 18), _sfEllipsis);
                string ext = Path.GetExtension(fileName);
                string subInfo = string.IsNullOrEmpty(ext) ? T("Folder", "Папка", "Папка") : ext.TrimStart('.').ToUpperInvariant();
                g.DrawString(subInfo, _fTiny, _bDim, new RectangleF(tile.X + 20, tile.Y + 23, nameW, 14), _sfEllipsis);

                if (OnConvertFiles != null)
                {
                    if (_hoverHit == convId)
                    {
                        using (GraphicsPath bp = GdiPool.MakeRoundRect(convBtn, 5))
                            g.FillPath(_bPillActive, bp);
                    }
                    g.DrawString("⚡", _fTinyBold, GdiPool.GetBrush(SecondaryAccent), convBtn, _sfCenter);
                }

                if (_hoverHit == remId)
                {
                    using (GraphicsPath bp = GdiPool.MakeRoundRect(remBtn, 5))
                        g.FillPath(_bHover, bp);
                }
                g.DrawString("×", _fSmall, _hoverHit == remId ? _bWhite : _bMuted, remBtn, _sfCenter);
            }
        }

        private void PaintClipboardTab(Graphics g, Rectangle card)
        {
            string header = T("CLIPBOARD VAULT", "БУФЕР ОБМЕНА", "БУФЕР ОБМІНУ");
            g.DrawString(header, _fTinyBold, GdiPool.GetBrush(SecondaryAccent), card.X + 18, card.Y + 14);

            // Spring "Copied!" badge
            float copiedVal = MotionCurves.Clamp01(_copiedSpring.Value);
            if (copiedVal > 0.05f)
            {
                int badgeA = (int)Math.Round(225f * copiedVal);
                Rectangle badge = new Rectangle(card.X + 142, card.Y + 10, 92, 18);
                using (GraphicsPath bp = GdiPool.MakeRoundRect(badge, 9))
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(badgeA, AccentColor)), bp);
                g.DrawString(T("Copied!", "Скопировано!", "Скопійовано!"), _fTinyBold, _bWhite, badge, _sfCenter);
            }

            if (_clipHistory.Count > 0)
            {
                Rectangle clearBtn = new Rectangle(card.Right - 68, card.Y + 11, 50, 18);
                _hitZones.Add(Tuple.Create(clearBtn, 310));
                using (GraphicsPath cp = GdiPool.MakeRoundRect(clearBtn, 6))
                    g.FillPath(_hoverHit == 310 ? _bPillActive : _bHover, cp);
                g.DrawString(T("Clear", "Очист.", "Очист."), _fTiny, _bMuted, clearBtn, _sfCenter);
            }

            if (_clipHistory.Count == 0)
            {
                Rectangle emptyBox = new Rectangle(card.X + 18, card.Y + 40, card.Width - 36, card.Height - 58);
                using (GraphicsPath ep = GdiPool.MakeRoundRect(emptyBox, 14))
                {
                    g.FillPath(_bWell, ep);
                    g.DrawPath(_pWellBorder, ep);
                }
                g.DrawString(
                    T("No text clips captured yet", "Пока нет сохранённых записей", "Поки немає збережених записів"),
                    _fSmall, _bWhite, new RectangleF(emptyBox.X, emptyBox.Y + 44, emptyBox.Width, 22), _sfCenter);
                g.DrawString(
                    T("Copy text anywhere and open Aura Island", "Скопируйте текст и откройте Aura Island", "Скопіюйте текст і відкрийте Aura Island"),
                    _fTiny, _bMuted, new RectangleF(emptyBox.X, emptyBox.Y + 68, emptyBox.Width, 18), _sfCenter);
                return;
            }

            int rowY = card.Y + 38;
            int rowH = 23;
            for (int i = 0; i < _clipHistory.Count && i < MaxClipItems; i++)
            {
                Rectangle rr = new Rectangle(card.X + 18, rowY + i * (rowH + 2), card.Width - 36, rowH);
                int hitId = 300 + i;
                _hitZones.Add(Tuple.Create(rr, hitId));
                using (GraphicsPath rp = GdiPool.MakeRoundRect(rr, 7))
                {
                    g.FillPath(_hoverHit == hitId ? _bHover : _bWell, rp);
                    if (_hoverHit == hitId)
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(115, SecondaryAccent), 1f), rp);
                }
                g.DrawString((i + 1).ToString(), _fTinyBold, GdiPool.GetBrush(i == 0 ? SecondaryAccent : AccentColor), new RectangleF(rr.X + 6, rr.Y, 16, rr.Height), _sfCenter);
                string preview = _clipHistory[i].Replace("\r", " ").Replace("\n", " ");
                g.DrawString(preview, _fTiny, _hoverHit == hitId ? _bWhite : _bMuted, new RectangleF(rr.X + 24, rr.Y, rr.Width - 32, rr.Height), _sfLeftMid);
            }
        }

        private void PaintFocusCalendarTab(Graphics g, Rectangle card)
        {
            DateTime now = DateTime.Now;
            CultureInfo ci = GetLangCulture();

            // Left column: Digital Clock + Localized Date + 7-day Calendar Strip
            g.DrawString(now.ToString("HH:mm"), _fBigClock, _bWhite, card.X + 18, card.Y + 14);
            string dateText = now.ToString("ddd, d MMM", ci);
            g.DrawString(dateText, _fSub, _bMuted, card.X + 20, card.Y + 54);

            int calX = card.X + 16;
            int calY = card.Y + 86;
            int calW = 204;
            int cellW = calW / 7;
            DateTime mon = now.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            for (int i = 0; i < 7; i++)
            {
                DateTime d = mon.AddDays(i);
                Rectangle cr = new Rectangle(calX + i * cellW + 1, calY, cellW - 2, 54);
                bool today = d.Date == now.Date;
                using (GraphicsPath tp = GdiPool.MakeRoundRect(cr, 9))
                {
                    g.FillPath(today ? (Brush)_bAccentGradV : _bWell, tp);
                    if (!today) g.DrawPath(_pWellBorder, tp);
                }
                string dow = d.ToString("ddd", ci);
                if (dow.Length > 2) dow = dow.Substring(0, 2);
                g.DrawString(dow.ToUpper(ci), _fTiny, today ? _bWhite : _bDim, new RectangleF(cr.X, cr.Y + 7, cr.Width, 14), _sfCenter);
                g.DrawString(d.Day.ToString(), _fSmall, _bWhite, new RectangleF(cr.X, cr.Y + 25, cr.Width, 20), _sfCenter);
            }

            // Subtle vertical divider
            g.DrawLine(_pWellBorder, card.X + 228, card.Y + 18, card.X + 228, card.Bottom - 18);

            // Right column: Focus / Pomodoro circular progress ring + presets + Start/Pause/Reset
            int rx = card.X + 236;
            int rw = card.Right - rx - 14;
            g.DrawString(T("FOCUS TIMER", "ФОКУС-ТАЙМЕР", "ФОКУС-ТАЙМЕР"), _fTinyBold, GdiPool.GetBrush(SecondaryAccent), rx + 2, card.Y + 14);

            // 4 Preset pills: 5m, 15m, 25m, 45m
            string minSuffix = T("m", "м", "хв");
            int pillW = (rw - 9) / 4;
            for (int i = 0; i < 4; i++)
            {
                Rectangle pr = new Rectangle(rx + i * (pillW + 3), card.Y + 32, pillW, 19);
                int hitId = 400 + i;
                _hitZones.Add(Tuple.Create(pr, hitId));
                bool sel = (_focusPresetMin == FocusPresets[i]);
                using (GraphicsPath pp = GdiPool.MakeRoundRect(pr, 6))
                {
                    g.FillPath(sel ? _bPillActive : (_hoverHit == hitId ? _bHover : _bWell), pp);
                    if (sel) g.DrawPath(GdiPool.GetPen(Color.FromArgb(140, AccentColor), 1f), pp);
                }
                g.DrawString(FocusPresets[i] + minSuffix, _fTiny, sel ? _bWhite : _bMuted, pr, _sfCenter);
            }

            // Glowing circular progress ring
            float remSec = GetFocusRemainingSec();
            float frac = (_focusTotalSec > 0f) ? MotionCurves.Clamp01(remSec / _focusTotalSec) : 0f;
            int ringSz = 78;
            Rectangle ringRect = new Rectangle(rx + (rw - ringSz) / 2, card.Y + 59, ringSz, ringSz);
            Color rbRing = AuraTheme.Current.RimBase;
            g.DrawEllipse(GdiPool.GetPen(Color.FromArgb(42, rbRing.R, rbRing.G, rbRing.B), 4.2f), ringRect);
            if (frac > 0.005f)
            {
                g.DrawArc(GdiPool.GetRoundPen(Color.FromArgb(55, AccentColor), 8f), ringRect, -90f, 360f * frac);
                g.DrawArc(_pFocusArc, ringRect, -90f, 360f * frac);
            }

            int remInt = (int)Math.Ceiling(remSec);
            string timeText = (remInt / 60).ToString("D2") + ":" + (remInt % 60).ToString("D2");
            g.DrawString(timeText, _fTimer, _bWhite, ringRect, _sfCenter);

            // Start/Pause + Reset controls
            Rectangle btnPlay = new Rectangle(rx, card.Bottom - 36, rw - 44, 24);
            Rectangle btnReset = new Rectangle(btnPlay.Right + 6, card.Bottom - 36, 38, 24);
            _hitZones.Add(Tuple.Create(btnPlay, 410));
            _hitZones.Add(Tuple.Create(btnReset, 411));

            using (GraphicsPath bp = GdiPool.MakeRoundRect(btnPlay, 8))
            {
                g.FillPath(_hoverHit == 410 ? _bPillActive : _bHover, bp);
                g.DrawPath(GdiPool.GetPen(Color.FromArgb(130, _focusRunning ? SecondaryAccent : AccentColor), 1f), bp);
            }
            string playLbl = _focusRunning ? T("Pause", "Пауза", "Пауза") : T("Start", "Старт", "Старт");
            g.DrawString(playLbl, _fTinyBold, _bWhite, btnPlay, _sfCenter);

            using (GraphicsPath rp = GdiPool.MakeRoundRect(btnReset, 8))
            {
                g.FillPath(_hoverHit == 411 ? _bPillActive : _bWell, rp);
                g.DrawPath(_pWellBorder, rp);
            }
            g.DrawString("↻", _fSmall, _bMuted, btnReset, _sfCenter);
        }

        private void PaintControlsVisualizersTab(Graphics g, Rectangle card)
        {
            g.DrawString(T("CONTROLS & ONE-CLICK SETUPS", "УПРАВЛЕНИЕ И СЕТАПЫ", "КЕРУВАННЯ ТА СЕТАПИ"), _fTinyBold, GdiPool.GetBrush(SecondaryAccent), card.X + 18, card.Y + 13);
            g.DrawString("CPU " + _cpuPct + "% · RAM " + _ramPct + "%", _fTiny, _bDim, card.Right - 122, card.Y + 13);

            // Smooth spring Volume bar + Mute + Settings
            g.DrawString(T("Vol", "Звук", "Звук") + " " + _volumePct + "%", _fTiny, _bWhite, card.X + 18, card.Y + 35);
            _volTrackRect = new Rectangle(card.X + 76, card.Y + 38, card.Width - 208, 7);
            using (GraphicsPath tp = GdiPool.MakeRoundRect(_volTrackRect, 4))
                g.FillPath(_bWell, tp);

            float smoothVol = Math.Max(0f, Math.Min(100f, _volSpring.Value));
            float fillW = Math.Max(7f, _volTrackRect.Width * (smoothVol / 100f));
            using (GraphicsPath fp = GdiPool.MakeRoundRectF(new RectangleF(_volTrackRect.X, _volTrackRect.Y, fillW, _volTrackRect.Height), 3.5f))
                g.FillPath(_bAccentGradH, fp);
            g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(72, SecondaryAccent)), _volTrackRect.X + fillW - 9f, _volTrackRect.Y - 5f, 18f, 18f);
            g.FillEllipse(_bWhite, _volTrackRect.X + fillW - 6f, _volTrackRect.Y - 2.5f, 12f, 12f);

            Rectangle rMute = new Rectangle(card.Right - 120, card.Y + 31, 48, 22);
            Rectangle rSet = new Rectangle(card.Right - 66, card.Y + 31, 48, 22);
            _hitZones.Add(Tuple.Create(rMute, 20));
            _hitZones.Add(Tuple.Create(rSet, 21));

            using (GraphicsPath mp = GdiPool.MakeRoundRect(rMute, 7))
            {
                g.FillPath(_hoverHit == 20 ? _bPillActive : _bWell, mp);
                g.DrawPath(_pWellBorder, mp);
            }
            g.DrawString(_volumePct == 0 ? "🔇" : "🔊", _fTiny, _bWhite, rMute, _sfCenter);

            using (GraphicsPath sp = GdiPool.MakeRoundRect(rSet, 7))
            {
                g.FillPath(_hoverHit == 21 ? _bPillActive : _bWell, sp);
                g.DrawPath(_pWellBorder, sp);
            }
            g.DrawString("⚙", _fSmall, _bWhite, rSet, _sfCenter);

            // 2x2 One-Click Full Desktop Setup cards ("One click. NEW SETUP.")
            string activeKey = AuraTheme.Current.Key ?? "";
            int activeSetupIdx = -1;
            if (string.Equals(activeKey, "violet", StringComparison.OrdinalIgnoreCase)) activeSetupIdx = 0;
            else if (string.Equals(activeKey, "magenta", StringComparison.OrdinalIgnoreCase)) activeSetupIdx = 1;
            else if (string.Equals(activeKey, "ice", StringComparison.OrdinalIgnoreCase)) activeSetupIdx = 2;
            else if (string.Equals(activeKey, "silver", StringComparison.OrdinalIgnoreCase)) activeSetupIdx = 3;

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                Rectangle r = new Rectangle(card.X + 18 + col * 190, card.Y + 64 + row * 60, 182, 52);
                int hitId = 30 + i;
                _hitZones.Add(Tuple.Create(r, hitId));
                Color dotCol = GetSetupColor(i);
                bool isActiveSetup = (i == activeSetupIdx);
                using (GraphicsPath rp = GdiPool.MakeRoundRect(r, 12))
                {
                    g.FillPath(_hoverHit == hitId ? _bHover : _bWell, rp);
                    if (isActiveSetup)
                    {
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(36, dotCol)), rp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(215, dotCol), 1.4f), rp);
                    }
                    else
                    {
                        g.DrawPath(_hoverHit == hitId ? GdiPool.GetPen(Color.FromArgb(165, dotCol), 1f) : _pWellBorder, rp);
                    }
                }

                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(62, dotCol)), r.X + 9, r.Y + 18, 14, 14);
                g.FillEllipse(GdiPool.GetBrush(dotCol), r.X + 12, r.Y + 21, 8, 8);

                if (isActiveSetup)
                {
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(68, dotCol)), r.Right - 16, r.Y + 7, 10, 10);
                    g.FillEllipse(GdiPool.GetBrush(dotCol), r.Right - 13.5f, r.Y + 9.5f, 5f, 5f);
                }

                string name = GetSetupName(i);
                string sub = GetSetupSub(i);
                g.DrawString(name, _fSmall, _bWhite, new RectangleF(r.X + 28, r.Y + 9, r.Width - (isActiveSetup ? 44 : 34), 18), _sfEllipsis);
                g.DrawString(sub, _fTiny, _bMuted, new RectangleF(r.X + 28, r.Y + 28, r.Width - 34, 15), _sfEllipsis);
            }
        }

        private static Color GetSetupColor(int idx)
        {
            if (idx == 0) return Color.FromArgb(139, 92, 246);  // Aura Violet
            if (idx == 1) return Color.FromArgb(232, 121, 249); // Neon Ribbons (#E879F9)
            if (idx == 2) return Color.FromArgb(56, 189, 248);  // Glacial Ice (#38BDF8)
            return Color.FromArgb(226, 232, 240);               // Platinum Silver (#E2E8F0)
        }

        private static string GetSetupName(int idx)
        {
            if (idx == 0) return "Aura Violet";
            if (idx == 1) return "Neon Ribbons";
            if (idx == 2) return "Cosmic Cyan";
            return "Minimal Focus";
        }

        private static string GetSetupSub(int idx)
        {
            if (idx == 0) return T("Torus 3D · Violet", "Тор 3D · Фиолетовый", "Тор 3D · Фіолетовий");
            if (idx == 1) return T("Energy Ribbons · Magenta", "Ленты · Маджента", "Стрічки · Маджента");
            if (idx == 2) return T("Saturn 3D · Glacial Ice", "Сатурн 3D · Лёд", "Сатурн 3D · Лід");
            return T("Platinum Silver · Focus", "Платиновый фокус", "Платиновий фокус");
        }

        private void DrawMiniTransportGlyph(Graphics g, Rectangle r, int idx)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            if (idx == 0) // Prev
            {
                g.FillRectangle(_bMuted, cx - 5, cy - 4, 2, 8);
                _triPts[0] = new Point(cx + 4, cy - 4);
                _triPts[1] = new Point(cx - 2, cy);
                _triPts[2] = new Point(cx + 4, cy + 4);
                g.FillPolygon(_bMuted, _triPts);
            }
            else if (idx == 1) // Play / Pause
            {
                if (_isPlaying)
                {
                    g.FillRectangle(_bWhite, cx - 3, cy - 4, 2, 8);
                    g.FillRectangle(_bWhite, cx + 1, cy - 4, 2, 8);
                }
                else
                {
                    _triPts[0] = new Point(cx - 3, cy - 4);
                    _triPts[1] = new Point(cx + 4, cy);
                    _triPts[2] = new Point(cx - 3, cy + 4);
                    g.FillPolygon(_bWhite, _triPts);
                }
            }
            else // Next
            {
                _triPts[0] = new Point(cx - 4, cy - 4);
                _triPts[1] = new Point(cx + 2, cy);
                _triPts[2] = new Point(cx - 4, cy + 4);
                g.FillPolygon(_bMuted, _triPts);
                g.FillRectangle(_bMuted, cx + 3, cy - 4, 2, 8);
            }
        }

        private void DrawTransportGlyph(Graphics g, Rectangle r, int idx)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            if (idx == 0) // Shuffle
            {
                Pen p = _shuffleOn ? GdiPool.GetRoundPen(SecondaryAccent, 1.8f) : _pIconDim;
                g.DrawLine(p, cx - 7, cy - 4, cx + 7, cy + 4);
                g.DrawLine(p, cx - 7, cy + 4, cx + 7, cy - 4);
            }
            else if (idx == 1) // Prev
            {
                g.DrawLine(_pIcon, cx - 6, cy - 5, cx - 6, cy + 5);
                _triPts[0] = new Point(cx + 6, cy - 5);
                _triPts[1] = new Point(cx - 3, cy);
                _triPts[2] = new Point(cx + 6, cy + 5);
                g.DrawPolygon(_pIcon, _triPts);
            }
            else if (idx == 2) // Play / Pause
            {
                if (_isPlaying)
                {
                    g.FillRectangle(_bWhite, cx - 5, cy - 7, 3, 14);
                    g.FillRectangle(_bWhite, cx + 2, cy - 7, 3, 14);
                }
                else
                {
                    _triPts[0] = new Point(cx - 4, cy - 7);
                    _triPts[1] = new Point(cx + 7, cy);
                    _triPts[2] = new Point(cx - 4, cy + 7);
                    g.FillPolygon(_bWhite, _triPts);
                }
            }
            else if (idx == 3) // Next
            {
                g.DrawLine(_pIcon, cx + 6, cy - 5, cx + 6, cy + 5);
                _triPts[0] = new Point(cx - 6, cy - 5);
                _triPts[1] = new Point(cx + 3, cy);
                _triPts[2] = new Point(cx - 6, cy + 5);
                g.DrawPolygon(_pIcon, _triPts);
            }
            else if (idx == 4) // Repeat
            {
                Pen p = _repeatOn ? GdiPool.GetRoundPen(SecondaryAccent, 1.8f) : _pIconDim;
                g.DrawArc(p, cx - 6, cy - 5, 12, 10, 20, 310);
            }
        }

        private void DrawDockletIcon(Graphics g, Rectangle r, int idx, bool active)
        {
            Pen p = active ? _pIcon : _pIconDim;
            Brush b = active ? _bWhite : _bMuted;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;

            if (idx == 0) // Media note
            {
                g.DrawLine(p, cx - 2, cy + 4, cx - 2, cy - 5);
                g.DrawLine(p, cx - 2, cy - 5, cx + 5, cy - 7);
                g.DrawLine(p, cx + 5, cy - 7, cx + 5, cy + 2);
                g.FillEllipse(b, cx - 6, cy + 2, 5, 4);
                g.FillEllipse(b, cx + 1, cy, 5, 4);
            }
            else if (idx == 1) // File Shelf tray
            {
                g.DrawRectangle(p, cx - 6, cy - 4, 12, 9);
                g.DrawLine(p, cx - 6, cy - 1, cx - 2, cy - 1);
                g.DrawLine(p, cx + 2, cy - 1, cx + 6, cy - 1);
                if (_shelfFiles.Count > 0)
                    g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), cx + 4, cy - 7, 4, 4);
            }
            else if (idx == 2) // Clipboard Vault
            {
                g.DrawRectangle(p, cx - 5, cy - 5, 10, 11);
                g.DrawLine(p, cx - 2, cy - 6, cx + 2, cy - 6);
                g.DrawLine(p, cx - 2, cy - 1, cx + 2, cy - 1);
                g.DrawLine(p, cx - 2, cy + 2, cx + 2, cy + 2);
            }
            else if (idx == 3) // Focus / Pomodoro clock
            {
                g.DrawEllipse(p, cx - 6, cy - 6, 12, 12);
                g.DrawLine(p, cx, cy, cx, cy - 3);
                g.DrawLine(p, cx, cy, cx + 3, cy + 1);
                if (_focusRunning)
                    g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), cx + 4, cy - 7, 4, 4);
            }
            else // Controls & 3D Visualizers sliders
            {
                g.DrawLine(p, cx - 6, cy - 3, cx + 6, cy - 3);
                g.DrawLine(p, cx - 6, cy + 3, cx + 6, cy + 3);
                g.FillEllipse(b, cx - 3, cy - 5, 4, 4);
                g.FillEllipse(b, cx + 1, cy + 1, 4, 4);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnsubscribeClock();
                DisposeAccentResources();
                DisposeThemeResources();
                try { if (_layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; } } catch { }
                try { _waveActivePath.Dispose(); _waveRestPath.Dispose(); _sfEllipsis.Dispose(); _sfCenter.Dispose(); _sfLeftMid.Dispose(); } catch { }
                try { _fTitle.Dispose(); _fSub.Dispose(); _fTiny.Dispose(); _fTinyBold.Dispose(); _fSmall.Dispose(); _fLyric.Dispose(); _fLyricBold.Dispose(); _fBigClock.Dispose(); _fTimer.Dispose(); } catch { }
                try { _bWhite.Dispose(); _bShadowOuter.Dispose(); _bShadowInner.Dispose(); } catch { }
                try { _pIcon.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
