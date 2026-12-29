using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace AuraWall
{
    /// <summary>
    /// 144Hz Single-Surface Per-Pixel Alpha (UpdateLayeredWindow) Midnight Violet-Obsidian Glass
    /// Control Center &amp; Audio Mixer.
    /// Zero child WinForms controls, zero Form.Region jaggedness, &lt;2ms open time, 0% CPU when closed/settled.
    /// </summary>
    internal class ControlCenterForm : Form
    {
        private enum PanelMode
        {
            ControlCenter = 0,
            VolumeMixer = 1
        }

        private class ToggleTileState
        {
            public string Key;
            public string Title;
            public string Subtitle;
            public string IconKind;
            public string SettingsUri;
            public bool IsActive;
            public int LastManualTick;
            public readonly Spring1D ActiveSpring;
            public readonly Spring1D HoverSpring;
            public readonly Spring1D PressSpring;

            public ToggleTileState(string key, string iconKind, string settingsUri)
            {
                Key = key;
                IconKind = iconKind;
                SettingsUri = settingsUri;
                Title = "";
                Subtitle = "";
                ActiveSpring = Spring1D.Snappy(0f);
                HoverSpring = Spring1D.Snappy(0f);
                PressSpring = Spring1D.Snappy(0f);
            }
        }

        private struct DeviceRowHit
        {
            public RectangleF Rect;
            public AudioDeviceInfo Device;
            public bool IsHeader;
            public string HeaderText;
        }

        // Public API field
        public Color AccentColor = Color.FromArgb(139, 92, 246);

        // Layout constants (incl. feathered drop shadow margins)
        private const int CanvasW = 384;
        private const int ShadowLeft = 16;
        private const int ShadowRight = 16;
        private const int ShadowTop = 12;
        private const int ShadowBottom = 20;
        private const int CardW = CanvasW - ShadowLeft - ShadowRight; // 352
        private const int CardPad = 16;
        private const int ContentX = ShadowLeft + CardPad; // 32
        private const int ContentW = CardW - CardPad * 2;  // 320
        private const float ShellRadius = 24f;

        private const int ModeABaseCanvasH = 520;
        private const int ModeACardBaseH = ModeABaseCanvasH - ShadowTop - ShadowBottom; // 488
        private const int ModeBBaseCanvasH = 380;
        private const int ModeBCardBaseH = ModeBBaseCanvasH - ShadowTop - ShadowBottom; // 348
        private const int MaxDeviceDrawerH = 162;
        private const int PowerDrawerH = 44;
        private const int MaxCanvasH = ModeABaseCanvasH + MaxDeviceDrawerH + PowerDrawerH + 8;

        // Cached WinRT / OS states shared across opens for instant <2ms initial paint
        private static bool _cachedWifiOn = true;
        private static bool _cachedBtOn = false;
        private static bool _cachedHotspotOn = false;
        private static string _cachedWifiSsid = "";
        private static int _radioRefreshBusy = 0;
        private static int _ssidRefreshBusy = 0;

        // Coalesced background volume setters
        private int _pendingSpkVol = -1;
        private int _pendingMicVol = -1;
        private int _spkWorkerBusy = 0;
        private int _micWorkerBusy = 0;
        private int _volPollBusy = 0;
        private int _devRefreshBusy = 0;
        private int _lastSpkInteractTick = 0;
        private int _lastMicInteractTick = 0;

        // Panel state
        private PanelMode _mode = PanelMode.ControlCenter;
        private bool _closing;
        private int _openedAtTicks;
        private Point _anchorTopRight;
        private Rectangle _screenBounds;
        private int _winLeft;
        private int _targetCardTop;
        private int _curCanvasH = ModeABaseCanvasH;

        // Live telemetry & media data
        private int _cpuPct;
        private int _ramPct;
        private string _netTxt = "";
        private string _batTxt = "";
        private string _track = "";
        private bool _isPlaying;
        private List<AudioDeviceInfo> _audioOuts = new List<AudioDeviceInfo>();
        private List<AudioDeviceInfo> _audioIns = new List<AudioDeviceInfo>();
        private List<DeviceBatteryInfo> _devices = new List<DeviceBatteryInfo>();
        private Action _onOpenSettings;
        private Action _onPrev;
        private Action _onPlayPause;
        private Action _onNext;

        // Audio live values
        private int _spkVol = 65;
        private bool _spkMuted;
        private int _micVol = 72;
        private bool _micMuted;
        private bool _audioInitialized;

        // Interactive drawers & confirmations
        private bool _deviceDrawerOpen;
        private bool _powerDrawerOpen;
        private int _armedPowerAction = -1; // 1 = Restart, 2 = Shutdown
        private int _armedPowerTick;
        private float _drawerScrollTarget;
        private float _drawerContentH;
        private float _mixerScrollTarget;
        private float _mixerContentH;

        // Pointer state
        private Point _mousePos = new Point(-9999, -9999);
        private int _dragSlider = 0; // 0=none, 1=spk, 2=mic
        private int _hovTile = -1;
        private int _downTile = -1;
        private bool _hovDevPill;
        private int _hovDrawerRow = -1;
        private int _hovMixerRow = -1;
        private bool _hovSpkMute;
        private bool _hovMicMute;
        private bool _hovSpkTrack;
        private bool _hovMicTrack;
        private int _hovPwrBtn = -1;
        private int _downPwrBtn = -1;
        private int _hovPwrSub = -1;
        private int _hovMediaBtn = -1; // 0=prev, 1=play, 2=next, 3=soundSettings
        private int _downMediaBtn = -1;

        // Computed hit geometry (single source of truth for paint + input)
        private RectangleF _cardRect;
        private readonly RectangleF[] _tileRects = new RectangleF[6];
        private RectangleF _audioCardRect;
        private RectangleF _devPillRect;
        private RectangleF _drawerClipRect;
        private readonly List<DeviceRowHit> _drawerRows = new List<DeviceRowHit>();
        private RectangleF _spkMuteRect;
        private RectangleF _spkTrackRect;
        private RectangleF _spkHitRect;
        private RectangleF _micMuteRect;
        private RectangleF _micTrackRect;
        private RectangleF _micHitRect;
        private RectangleF _teleRect;
        private readonly RectangleF[] _pwrBtnRects = new RectangleF[4];
        private RectangleF _pwrSubClipRect;
        private readonly RectangleF[] _pwrSubRects = new RectangleF[3];

        // Mode B hit geometry
        private RectangleF _mixerCardRect;
        private RectangleF _mixerListClipRect;
        private readonly List<DeviceRowHit> _mixerRows = new List<DeviceRowHit>();
        private RectangleF _mixerSlidersCardRect;
        private RectangleF _npCardRect;
        private readonly RectangleF[] _mediaBtnRects = new RectangleF[4];

        // 144Hz Springs & Frame Clock
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed;
        private readonly Spring1D _openSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _drawerSpring = Spring1D.Fluid(0f);
        private readonly Spring1D _drawerScrollSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _powerDrawerSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _mixerScrollSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _spkVolSpring = new Spring1D(65f, 440f, 36f, 0.08f);
        private readonly Spring1D _micVolSpring = new Spring1D(72f, 440f, 36f, 0.08f);
        private readonly Spring1D _spkMuteSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _micMuteSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _spkKnobSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _micKnobSpring = Spring1D.Snappy(0f);
        private readonly Spring1D _devPillHovSpring = Spring1D.Snappy(0f);
        private readonly Spring1D[] _pwrHovSprings = new Spring1D[4];
        private readonly Spring1D[] _mediaHovSprings = new Spring1D[4];
        private readonly ToggleTileState[] _tiles = new ToggleTileState[6];
        private readonly float[] _eqBars = new float[4] { 0.25f, 0.45f, 0.35f, 0.25f };
        private double _eqPhase;

        // Live sync timer (ONLY active while visible)
        private Timer _volSyncTimer;

        // Reusable 32bpp premultiplied ARGB surface + cached static glass shell & HBITMAP
        private Bitmap _layerBmp;
        private Bitmap _shellCacheBmp;
        private int _shellCacheH = -1;
        private int _shellCacheAccent = 0;
        private int _cachedThemeVer = -1;
        private IntPtr _cachedHBitmap = IntPtr.Zero;
        private bool _contentDirty = true;

        // Cached Fonts & StringFormats (disposed in Dispose)
        private readonly Font _fTitle = new Font("Segoe UI", 11.0f, FontStyle.Bold);
        private readonly Font _fBadge = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        private readonly Font _fTileTitle = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        private readonly Font _fTileSub = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        private readonly Font _fHdrGlyph = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        private readonly Font _fDevice = new Font("Segoe UI", 8.2f, FontStyle.Regular);
        private readonly Font _fDeviceBold = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        private readonly Font _fSection = new Font("Segoe UI", 6.8f, FontStyle.Bold);
        private readonly Font _fSliderLbl = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        private readonly Font _fTabNum = new Font("Consolas", 8.4f, FontStyle.Bold);
        private readonly Font _fTele = new Font("Consolas", 8.2f, FontStyle.Bold);
        private readonly Font _fDockBtn = new Font("Segoe UI", 8.1f, FontStyle.Bold);
        private readonly Font _fTrack = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        private readonly Font _fTrackSub = new Font("Segoe UI", 7.4f, FontStyle.Regular);
        private readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        public ControlCenterForm()
        {
            AccentColor = AuraTheme.Current.Primary;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Size = new Size(CanvasW, ModeABaseCanvasH);

            _frameHandler = new Action<float>(OnFrame);

            _tiles[0] = new ToggleTileState("wifi", "wifi", "ms-settings:network-wifi");
            _tiles[1] = new ToggleTileState("bt", "bt", "ms-settings:bluetooth");
            _tiles[2] = new ToggleTileState("night", "eye", "ms-settings:nightlight");
            _tiles[3] = new ToggleTileState("dark", "moon", "ms-settings:colors");
            _tiles[4] = new ToggleTileState("hdr", "hdr", "ms-settings:display");
            _tiles[5] = new ToggleTileState("hotspot", "hotspot", "ms-settings:network-mobilehotspot");

            for (int i = 0; i < _pwrHovSprings.Length; i++) _pwrHovSprings[i] = Spring1D.Snappy(0f);
            for (int i = 0; i < _mediaHovSprings.Length; i++) _mediaHovSprings[i] = Spring1D.Snappy(0f);

            Deactivate += delegate
            {
                if (_closing) return;
                if (unchecked(Environment.TickCount - _openedAtTicks) < 240) return;
                AnimateClose();
            };

            _volSyncTimer = new Timer();
            _volSyncTimer.Interval = 450;
            _volSyncTimer.Tick += OnVolSyncTick;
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

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Driven exclusively by UpdateLayeredWindow
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Driven exclusively by UpdateLayeredWindow
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _closing = false;
                _dragSlider = 0;
                _armedPowerAction = -1;
                StopClock();
                StopVolSync();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_powerDrawerOpen)
                {
                    _powerDrawerOpen = false;
                    _armedPowerAction = -1;
                    _powerDrawerSpring.Target = 0f;
                    InvalidateContent();
                }
                else if (_deviceDrawerOpen)
                {
                    _deviceDrawerOpen = false;
                    _drawerSpring.Target = 0f;
                    InvalidateContent();
                }
                else
                {
                    AnimateClose();
                }
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        // =========================================================================
        // PUBLIC API
        // =========================================================================

        public void ShowControlCenter(
            Point anchorTopRight,
            int cpuPct,
            int ramPct,
            string netTxt,
            string batTxt,
            List<AudioDeviceInfo> audioOuts,
            List<AudioDeviceInfo> audioIns,
            List<DeviceBatteryInfo> devices,
            Action onOpenSettings)
        {
            if (IsDisposed) return;

            _mode = PanelMode.ControlCenter;
            _anchorTopRight = anchorTopRight;
            _cpuPct = Math.Max(0, Math.Min(100, cpuPct));
            _ramPct = Math.Max(0, Math.Min(100, ramPct));
            _netTxt = netTxt ?? "";
            _batTxt = batTxt ?? "";
            _audioOuts = CloneAudioList(audioOuts);
            _audioIns = CloneAudioList(audioIns);
            _devices = CloneBatteryList(devices);
            _onOpenSettings = onOpenSettings;

            _deviceDrawerOpen = false;
            _powerDrawerOpen = false;
            _armedPowerAction = -1;
            _drawerScrollTarget = 0f;
            _drawerSpring.Snap(0f);
            _drawerScrollSpring.Snap(0f);
            _powerDrawerSpring.Snap(0f);
            ResetPointerState();

            InitControlCenterTiles();
            BeginShowInternal(ModeABaseCanvasH);

            // Non-blocking background sync (keeps open < 2ms!)
            RefreshRadioStatesAsync();
            RefreshWifiSsidAsync();
            PollAudioStateAsync(true);
            if (_audioOuts.Count == 0 || _audioIns.Count == 0)
            {
                RefreshAudioDevicesAsync();
            }
            if (string.IsNullOrEmpty(_netTxt))
            {
                RefreshNetSpeedAsync();
            }
        }

        public void ShowVolumeMixer(
            Point anchorTopRight,
            string track,
            bool isPlaying,
            List<AudioDeviceInfo> audioOuts,
            List<AudioDeviceInfo> audioIns,
            Action onPrev,
            Action onPlayPause,
            Action onNext)
        {
            if (IsDisposed) return;

            _mode = PanelMode.VolumeMixer;
            _anchorTopRight = anchorTopRight;
            _track = track ?? "";
            _isPlaying = isPlaying;
            _audioOuts = CloneAudioList(audioOuts);
            _audioIns = CloneAudioList(audioIns);
            _onPrev = onPrev;
            _onPlayPause = onPlayPause;
            _onNext = onNext;

            _deviceDrawerOpen = false;
            _powerDrawerOpen = false;
            _armedPowerAction = -1;
            _mixerScrollTarget = 0f;
            _drawerSpring.Snap(0f);
            _powerDrawerSpring.Snap(0f);
            _mixerScrollSpring.Snap(0f);
            ResetPointerState();

            BeginShowInternal(ModeBBaseCanvasH);

            // Non-blocking background sync
            PollAudioStateAsync(true);
            if (_audioOuts.Count == 0 && _audioIns.Count == 0)
            {
                RefreshAudioDevicesAsync();
            }
        }

        public void UpdateLiveStats(int cpuPct, int ramPct, string netTxt, string batTxt, string track, bool isPlaying)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        UpdateLiveStats(cpuPct, ramPct, netTxt, batTxt, track, isPlaying);
                    });
                }
                catch { }
                return;
            }

            bool ccChanged = (_cpuPct != cpuPct || _ramPct != ramPct ||
                !string.Equals(_netTxt, netTxt ?? "", StringComparison.Ordinal) ||
                !string.Equals(_batTxt, batTxt ?? "", StringComparison.Ordinal));
            bool mediaChanged = (!string.Equals(_track, track ?? "", StringComparison.Ordinal) || _isPlaying != isPlaying);

            _cpuPct = Math.Max(0, Math.Min(100, cpuPct));
            _ramPct = Math.Max(0, Math.Min(100, ramPct));
            if (netTxt != null) _netTxt = netTxt;
            if (batTxt != null) _batTxt = batTxt;
            if (track != null) _track = track;
            _isPlaying = isPlaying;

            if (!Visible || _closing) return;

            if (_mode == PanelMode.ControlCenter && ccChanged)
            {
                _contentDirty = true;
                if (!_clockSubscribed) RedrawLayered();
            }
            else if (_mode == PanelMode.VolumeMixer && mediaChanged)
            {
                _contentDirty = true;
                if (_isPlaying) EnsureClock();
                else if (!_clockSubscribed) RedrawLayered();
            }
        }

        public void RefreshTheme()
        {
            AccentColor = AuraTheme.Current.Primary;
            _contentDirty = true;
            _cachedThemeVer = -1;
            if (Visible && !IsDisposed && IsHandleCreated)
            {
                RedrawLayered();
            }
        }

        public void AnimateClose()
        {
            if (IsDisposed || !Visible || _closing) return;
            _closing = true;
            _dragSlider = 0;
            _armedPowerAction = -1;
            StopVolSync();
            _openSpring.Stiffness = 540f;
            _openSpring.Damping = 42f;
            _openSpring.Target = 0f;
            EnsureClock();
        }

        // =========================================================================
        // SHOW & CLOCK LIFECYCLE
        // =========================================================================

        private void BeginShowInternal(int baseCanvasH)
        {
            bool wasVisible = Visible;
            _closing = false;
            _openedAtTicks = Environment.TickCount;
            _curCanvasH = baseCanvasH;

            Screen scr = Screen.FromPoint(_anchorTopRight);
            _screenBounds = scr.WorkingArea;
            if (_screenBounds.Width < 300 || _screenBounds.Height < 300) _screenBounds = scr.Bounds;

            int cardH = baseCanvasH - ShadowTop - ShadowBottom;
            int desiredCardLeft = _anchorTopRight.X - CardW;
            int minCardLeft = _screenBounds.Left + 8;
            int maxCardLeft = _screenBounds.Right - CardW - 8;
            if (maxCardLeft < minCardLeft) maxCardLeft = minCardLeft;
            int clampedCardLeft = Math.Max(minCardLeft, Math.Min(maxCardLeft, desiredCardLeft));
            _winLeft = clampedCardLeft - ShadowLeft;

            int desiredCardTop = _anchorTopRight.Y;
            int minCardTop = _screenBounds.Top + 4;
            int maxCardTop = _screenBounds.Bottom - cardH - 8;
            if (maxCardTop < minCardTop) maxCardTop = minCardTop;
            _targetCardTop = Math.Max(minCardTop, Math.Min(maxCardTop, desiredCardTop));

            _openSpring.Stiffness = 440f;
            _openSpring.Damping = 34f;
            if (!wasVisible)
            {
                _openSpring.Snap(0f);
            }
            _openSpring.Target = 1f;

            if (!IsHandleCreated) CreateHandle();
            ComputeLayout();
            _contentDirty = true;
            RedrawLayered();

            if (!Visible)
            {
                Show();
            }
            try
            {
                ShellNative.SetForegroundWindow(this.Handle);
                Activate();
                BringToFront();
            }
            catch { }

            StartVolSync();
            EnsureClock();
        }

        private void InvalidateContent()
        {
            _contentDirty = true;
            EnsureClock();
        }

        private void EnsureClock()
        {
            if (!_clockSubscribed && !IsDisposed)
            {
                _clockSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopClock()
        {
            if (_clockSubscribed)
            {
                _clockSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void StartVolSync()
        {
            if (_volSyncTimer != null && !_volSyncTimer.Enabled && !IsDisposed)
            {
                _volSyncTimer.Start();
            }
        }

        private void StopVolSync()
        {
            if (_volSyncTimer != null && _volSyncTimer.Enabled)
            {
                _volSyncTimer.Stop();
            }
        }

        private void ResetPointerState()
        {
            _dragSlider = 0;
            _hovTile = -1;
            _downTile = -1;
            _hovDevPill = false;
            _hovDrawerRow = -1;
            _hovMixerRow = -1;
            _hovSpkMute = false;
            _hovMicMute = false;
            _hovSpkTrack = false;
            _hovMicTrack = false;
            _hovPwrBtn = -1;
            _downPwrBtn = -1;
            _hovPwrSub = -1;
            _hovMediaBtn = -1;
            _downMediaBtn = -1;
            _devPillHovSpring.Snap(0f);
            _spkKnobSpring.Snap(0f);
            _micKnobSpring.Snap(0f);
            for (int i = 0; i < _tiles.Length; i++)
            {
                _tiles[i].HoverSpring.Snap(0f);
                _tiles[i].PressSpring.Snap(0f);
            }
            for (int i = 0; i < _pwrHovSprings.Length; i++) _pwrHovSprings[i].Snap(0f);
            for (int i = 0; i < _mediaHovSprings.Length; i++) _mediaHovSprings[i].Snap(0f);
            Cursor = Cursors.Default;
        }

        private void OnFrame(float dt)
        {
            if (IsDisposed || !Visible)
            {
                StopClock();
                return;
            }

            bool openMoving = _openSpring.Step(dt);

            if (_closing)
            {
                if (_openSpring.IsSettled || _openSpring.Value <= 0.015f)
                {
                    StopClock();
                    StopVolSync();
                    _closing = false;
                    Hide();
                    return;
                }
                RedrawLayered();
                return;
            }

            bool contentMoving = false;

            // Auto-disarm power confirmation after 4 seconds
            if (_armedPowerAction >= 0 && unchecked(Environment.TickCount - _armedPowerTick) > 4000)
            {
                _armedPowerAction = -1;
                contentMoving = true;
            }

            // Sliders & mute icon springs (shared across both modes)
            _spkVolSpring.Stiffness = (_dragSlider == 1) ? 780f : 420f;
            _spkVolSpring.Damping = (_dragSlider == 1) ? 50f : 35f;
            _spkVolSpring.Target = _spkVol;
            if (_spkVolSpring.Step(dt)) contentMoving = true;

            _micVolSpring.Stiffness = (_dragSlider == 2) ? 780f : 420f;
            _micVolSpring.Damping = (_dragSlider == 2) ? 50f : 35f;
            _micVolSpring.Target = _micVol;
            if (_micVolSpring.Step(dt)) contentMoving = true;

            _spkMuteSpring.Target = _spkMuted ? 1f : 0f;
            if (_spkMuteSpring.Step(dt)) contentMoving = true;

            _micMuteSpring.Target = _micMuted ? 1f : 0f;
            if (_micMuteSpring.Step(dt)) contentMoving = true;

            _spkKnobSpring.Target = (_dragSlider == 1 || _hovSpkTrack) ? 1f : 0f;
            if (_spkKnobSpring.Step(dt)) contentMoving = true;

            _micKnobSpring.Target = (_dragSlider == 2 || _hovMicTrack) ? 1f : 0f;
            if (_micKnobSpring.Step(dt)) contentMoving = true;

            if (_mode == PanelMode.ControlCenter)
            {
                for (int i = 0; i < _tiles.Length; i++)
                {
                    ToggleTileState t = _tiles[i];
                    t.ActiveSpring.Target = t.IsActive ? 1f : 0f;
                    t.HoverSpring.Target = (_hovTile == i) ? 1f : 0f;
                    t.PressSpring.Target = (_downTile == i) ? 1f : 0f;
                    if (t.ActiveSpring.Step(dt)) contentMoving = true;
                    if (t.HoverSpring.Step(dt)) contentMoving = true;
                    if (t.PressSpring.Step(dt)) contentMoving = true;
                }

                _devPillHovSpring.Target = (_hovDevPill || _deviceDrawerOpen) ? 1f : 0f;
                if (_devPillHovSpring.Step(dt)) contentMoving = true;

                _drawerSpring.Target = _deviceDrawerOpen ? 1f : 0f;
                if (_drawerSpring.Step(dt)) contentMoving = true;

                _drawerScrollSpring.Target = _drawerScrollTarget;
                if (_drawerScrollSpring.Step(dt)) contentMoving = true;

                _powerDrawerSpring.Target = _powerDrawerOpen ? 1f : 0f;
                if (_powerDrawerSpring.Step(dt)) contentMoving = true;

                for (int i = 0; i < _pwrHovSprings.Length; i++)
                {
                    _pwrHovSprings[i].Target = (_hovPwrBtn == i || (i == 3 && _powerDrawerOpen)) ? 1f : 0f;
                    if (_pwrHovSprings[i].Step(dt)) contentMoving = true;
                }
            }
            else
            {
                _mixerScrollSpring.Target = _mixerScrollTarget;
                if (_mixerScrollSpring.Step(dt)) contentMoving = true;

                for (int i = 0; i < _mediaHovSprings.Length; i++)
                {
                    _mediaHovSprings[i].Target = (_hovMediaBtn == i) ? 1f : 0f;
                    if (_mediaHovSprings[i].Step(dt)) contentMoving = true;
                }

                // 4-bar equalizer animation (only consumes frames while playing, settles when paused)
                if (_isPlaying)
                {
                    _eqPhase += dt * 7.4;
                    float smooth = 1f - (float)Math.Exp(-dt * 14.0);
                    for (int i = 0; i < 4; i++)
                    {
                        float wave = (float)Math.Abs(Math.Sin(_eqPhase + i * 1.15) * Math.Cos(_eqPhase * 0.55 + i * 0.7));
                        float tgt = 0.22f + 0.76f * wave;
                        _eqBars[i] += (tgt - _eqBars[i]) * smooth;
                    }
                    contentMoving = true;
                }
                else
                {
                    float smooth = 1f - (float)Math.Exp(-dt * 10.0);
                    for (int i = 0; i < 4; i++)
                    {
                        float rest = 0.20f + (i == 1 || i == 2 ? 0.08f : 0f);
                        float diff = rest - _eqBars[i];
                        if (Math.Abs(diff) > 0.006f)
                        {
                            _eqBars[i] += diff * smooth;
                            contentMoving = true;
                        }
                        else
                        {
                            _eqBars[i] = rest;
                        }
                    }
                }
            }

            if (contentMoving)
            {
                ComputeLayout();
                _contentDirty = true;
            }

            if (openMoving || contentMoving || _contentDirty)
            {
                RedrawLayered();
            }

            if (!openMoving && !contentMoving)
            {
                StopClock();
            }
        }

        // =========================================================================
        // OS STATE & REAL DIRECT TOGGLES (ZERO REGRESSIONS)
        // =========================================================================

        private static string LocalizeTileTitle(string key)
        {
            string l = string.IsNullOrEmpty(ShellL10n.Lang) ? "en" : ShellL10n.Lang.ToLowerInvariant();
            if (key == "wifi") return "Wi-Fi";
            if (key == "bt") return "Bluetooth";
            if (key == "night")
            {
                if (l == "uk") return "Нічне світло";
                if (l == "ru") return "Ночной свет";
                return ShellL10n.T("eyeCare");
            }
            if (key == "dark")
            {
                if (l == "uk") return "Темна тема";
                if (l == "ru") return "Тёмная тема";
                return ShellL10n.T("darkMode");
            }
            if (key == "hdr")
            {
                if (l == "uk" || l == "ru") return "HDR Дисплей";
                return ShellL10n.T("hdr");
            }
            if (key == "hotspot") return ShellL10n.T("hotspot");
            return key;
        }

        private static string LocalizeMediaVolLabel()
        {
            string l = string.IsNullOrEmpty(ShellL10n.Lang) ? "en" : ShellL10n.Lang.ToLowerInvariant();
            if (l == "uk") return "Гучність мультимедіа";
            if (l == "ru") return "Громкость мультимедиа";
            if (l == "en") return "Media Volume";
            return ShellL10n.T("defaultMediaVol");
        }

        private static string LocalizeCcTitle()
        {
            string raw = ShellL10n.T("ccTitle");
            string clean = raw.Replace(" AuraWall", "").Replace("AuraWall ", "").Trim();
            return string.IsNullOrEmpty(clean) ? "Control Center" : clean;
        }

        private static string LocalizeMixerTitle()
        {
            string l = string.IsNullOrEmpty(ShellL10n.Lang) ? "en" : ShellL10n.Lang.ToLowerInvariant();
            if (l == "uk") return "Аудіо та гучність";
            if (l == "ru") return "Аудио и громкость";
            if (l == "en") return "Audio & Volume";
            return ShellL10n.T("audioVolume");
        }

        private void InitControlCenterTiles()
        {
            bool isDarkWin = IsWindowsDarkMode();
            bool nightOn = IsNightLightActive();
            bool btOn = _cachedBtOn || (_devices != null && _devices.Count > 0);

            string wifiSub = _cachedWifiOn
                ? (!string.IsNullOrEmpty(_cachedWifiSsid) ? _cachedWifiSsid : ShellL10n.T("active"))
                : ShellL10n.T("off");
            string btSub = btOn
                ? ((_devices != null && _devices.Count > 0 && !string.IsNullOrEmpty(_devices[0].Name)) ? _devices[0].Name : ShellL10n.T("active"))
                : ShellL10n.T("off");

            SetTileInitial(0, LocalizeTileTitle("wifi"), wifiSub, _cachedWifiOn);
            SetTileInitial(1, LocalizeTileTitle("bt"), btSub, btOn);
            SetTileInitial(2, LocalizeTileTitle("night"), nightOn ? ShellL10n.T("active") : ShellL10n.T("off"), nightOn);
            SetTileInitial(3, LocalizeTileTitle("dark"), isDarkWin ? ShellL10n.T("active") : ShellL10n.T("off"), isDarkWin);
            SetTileInitial(4, LocalizeTileTitle("hdr"), _tiles[4].IsActive ? ShellL10n.T("active") : ShellL10n.T("auto"), _tiles[4].IsActive);
            SetTileInitial(5, LocalizeTileTitle("hotspot"), _cachedHotspotOn ? ShellL10n.T("active") : ShellL10n.T("off"), _cachedHotspotOn);
        }

        private void SetTileInitial(int idx, string title, string sub, bool active)
        {
            ToggleTileState t = _tiles[idx];
            t.Title = title;
            t.Subtitle = sub;
            t.IsActive = active;
            t.ActiveSpring.Snap(active ? 1f : 0f);
        }

        private void ExecuteTileToggle(int idx)
        {
            if (idx < 0 || idx >= _tiles.Length) return;
            ToggleTileState t = _tiles[idx];
            bool next = !t.IsActive;
            t.IsActive = next;
            t.LastManualTick = Environment.TickCount;
            t.ActiveSpring.Target = next ? 1f : 0f;

            if (idx == 0) // Wi-Fi
            {
                _cachedWifiOn = next;
                t.Subtitle = next
                    ? (!string.IsNullOrEmpty(_cachedWifiSsid) ? _cachedWifiSsid : ShellL10n.T("active"))
                    : ShellL10n.T("off");
                ToggleRadioAsync("WiFi", next);
            }
            else if (idx == 1) // Bluetooth
            {
                _cachedBtOn = next;
                t.Subtitle = next
                    ? ((_devices != null && _devices.Count > 0 && !string.IsNullOrEmpty(_devices[0].Name)) ? _devices[0].Name : ShellL10n.T("active"))
                    : ShellL10n.T("off");
                ToggleRadioAsync("Bluetooth", next);
            }
            else if (idx == 2) // Night Light
            {
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                ToggleNightLightDirect(next);
            }
            else if (idx == 3) // Dark Mode
            {
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                ToggleDarkModeAsync(next);
            }
            else if (idx == 4) // HDR
            {
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("auto");
                ToggleHdrHotkey();
            }
            else if (idx == 5) // Hotspot
            {
                _cachedHotspotOn = next;
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                ToggleHotspotAsync(next);
            }

            InvalidateContent();
        }

        private const string WinRtAwaitHelper =
            "Add-Type -AssemblyName System.Runtime.WindowsRuntime; " +
            "$asTaskG = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]; " +
            "function Await($op, $t) { $m = $asTaskG.MakeGenericMethod($t); $tk = $m.Invoke($null, @($op)); $tk.Wait(6000) | Out-Null; return $tk.Result }; ";

        private static void RunHiddenPsAsync(string script)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(8000);
                    }
                }
                catch { }
            });
        }

        private static void ToggleRadioAsync(string kind, bool enable)
        {
            string st = enable ? "On" : "Off";
            string ps = WinRtAwaitHelper +
                        "[Windows.Devices.Radios.Radio,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Devices.Radios.RadioState,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Devices.Radios.RadioAccessStatus,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "Await ([Windows.Devices.Radios.Radio]::RequestAccessAsync()) ([Windows.Devices.Radios.RadioAccessStatus]) | Out-Null; " +
                        "$radios = Await ([Windows.Devices.Radios.Radio]::GetRadiosAsync()) ([System.Collections.Generic.IReadOnlyList[Windows.Devices.Radios.Radio]]); " +
                        "foreach ($r in $radios) { if ($r.Kind.ToString() -eq '" + kind + "') { Await ($r.SetStateAsync([Windows.Devices.Radios.RadioState]::" + st + ")) ([Windows.Devices.Radios.RadioAccessStatus]) | Out-Null } }";
            RunHiddenPsAsync(ps);
        }

        private static void ToggleHotspotAsync(bool enable)
        {
            string act = enable ? "StartTetheringAsync()" : "StopTetheringAsync()";
            string ps = WinRtAwaitHelper +
                        "[Windows.Networking.Connectivity.NetworkInformation,Windows.Networking.Connectivity,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                        "$p = [Windows.Networking.Connectivity.NetworkInformation]::GetInternetConnectionProfile(); " +
                        "if ($p) { $m = [Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager]::CreateFromConnectionProfile($p); " +
                        "Await ($m." + act + ") ([Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult]) | Out-Null }";
            RunHiddenPsAsync(ps);
        }

        private static bool IsNightLightActive()
        {
            try
            {
                byte[] data = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate", "Data", null) as byte[];
                if (data != null && data.Length > 24) return data[18] == 0x15;
            }
            catch { }
            return false;
        }

        private static void ToggleNightLightDirect(bool enable)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    const string subKey = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(subKey, true))
                    {
                        if (k == null) return;
                        byte[] data = k.GetValue("Data") as byte[];
                        if (data == null || data.Length < 25) return;
                        bool curOn = data[18] == 0x15;
                        if (curOn == enable) return;
                        List<byte> next = new List<byte>(data);
                        if (enable)
                        {
                            next[18] = 0x15;
                            next.Insert(23, 0x10);
                            next.Insert(24, 0x00);
                        }
                        else
                        {
                            next[18] = 0x13;
                            if (next.Count > 24 && next[23] == 0x10 && next[24] == 0x00) next.RemoveRange(23, 2);
                        }
                        for (int i = 10; i < 15 && i < next.Count; i++)
                        {
                            if (next[i] != 0xFF) { next[i]++; break; }
                        }
                        k.SetValue("Data", next.ToArray(), RegistryValueKind.Binary);
                    }
                }
                catch { }
            });
        }

        private static bool IsWindowsDarkMode()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0);
                if (v is int && (int)v == 1) return false;
            }
            catch { }
            return true;
        }

        private static void ToggleDarkModeAsync(bool enableDark)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int val = enableDark ? 0 : 1;
                    Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", val, RegistryValueKind.DWord);
                    Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", val, RegistryValueKind.DWord);
                    UIntPtr res;
                    SendMessageTimeout(new IntPtr(0xFFFF), 0x001A /* WM_SETTINGCHANGE */, UIntPtr.Zero, "ImmersiveColorSet", 0x0002 /* SMTO_ABORTIFHUNG */, 1500, out res);
                }
                catch { }
            });
        }

        private static void ToggleHdrHotkey()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ShellNative.keybd_event(0x5B, 0, 0, UIntPtr.Zero); // LWin
                    ShellNative.keybd_event(0x12, 0, 0, UIntPtr.Zero); // Alt
                    ShellNative.keybd_event(0x42, 0, 0, UIntPtr.Zero); // B
                    Thread.Sleep(25);
                    ShellNative.keybd_event(0x42, 0, 2, UIntPtr.Zero);
                    ShellNative.keybd_event(0x12, 0, 2, UIntPtr.Zero);
                    ShellNative.keybd_event(0x5B, 0, 2, UIntPtr.Zero);
                }
                catch { }
            });
        }

        private void RefreshRadioStatesAsync()
        {
            if (Interlocked.CompareExchange(ref _radioRefreshBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string ps = WinRtAwaitHelper +
                                "[Windows.Devices.Radios.Radio,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                                "$rs = Await ([Windows.Devices.Radios.Radio]::GetRadiosAsync()) ([System.Collections.Generic.IReadOnlyList[Windows.Devices.Radios.Radio]]); " +
                                "foreach ($r in $rs) { Write-Output ($r.Kind.ToString() + '=' + $r.State.ToString()) }; " +
                                "[Windows.Networking.Connectivity.NetworkInformation,Windows.Networking.Connectivity,ContentType=WindowsRuntime] | Out-Null; " +
                                "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                                "$p = [Windows.Networking.Connectivity.NetworkInformation]::GetInternetConnectionProfile(); " +
                                "if ($p) { $m = [Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager]::CreateFromConnectionProfile($p); Write-Output ('Hotspot=' + $m.TetheringOperationalState.ToString()) }";
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null)
                        {
                            string outTxt = p.StandardOutput.ReadToEnd();
                            p.WaitForExit(6000);
                            if (!string.IsNullOrEmpty(outTxt))
                            {
                                foreach (string line in outTxt.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                                {
                                    if (line.StartsWith("WiFi=", StringComparison.OrdinalIgnoreCase)) _cachedWifiOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                    else if (line.StartsWith("Bluetooth=", StringComparison.OrdinalIgnoreCase)) _cachedBtOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                    else if (line.StartsWith("Hotspot=", StringComparison.OrdinalIgnoreCase)) _cachedHotspotOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                }
                                SafeBeginInvoke(delegate
                                {
                                    if (!Visible || _closing || _mode != PanelMode.ControlCenter) return;
                                    int now = Environment.TickCount;
                                    bool changed = false;
                                    if (_tiles[0].LastManualTick == 0 || unchecked(now - _tiles[0].LastManualTick) > 5000)
                                    {
                                        if (_tiles[0].IsActive != _cachedWifiOn) { _tiles[0].IsActive = _cachedWifiOn; changed = true; }
                                        _tiles[0].Subtitle = _cachedWifiOn ? (!string.IsNullOrEmpty(_cachedWifiSsid) ? _cachedWifiSsid : ShellL10n.T("active")) : ShellL10n.T("off");
                                    }
                                    if (_tiles[1].LastManualTick == 0 || unchecked(now - _tiles[1].LastManualTick) > 5000)
                                    {
                                        bool btActive = _cachedBtOn || (_devices != null && _devices.Count > 0);
                                        if (_tiles[1].IsActive != btActive) { _tiles[1].IsActive = btActive; changed = true; }
                                        _tiles[1].Subtitle = btActive
                                            ? ((_devices != null && _devices.Count > 0 && !string.IsNullOrEmpty(_devices[0].Name)) ? _devices[0].Name : ShellL10n.T("active"))
                                            : ShellL10n.T("off");
                                    }
                                    if (_tiles[5].LastManualTick == 0 || unchecked(now - _tiles[5].LastManualTick) > 5000)
                                    {
                                        if (_tiles[5].IsActive != _cachedHotspotOn) { _tiles[5].IsActive = _cachedHotspotOn; changed = true; }
                                        _tiles[5].Subtitle = _cachedHotspotOn ? ShellL10n.T("active") : ShellL10n.T("off");
                                    }
                                    if (changed) { _contentDirty = true; EnsureClock(); }
                                });
                            }
                        }
                    }
                }
                catch { }
                finally { Interlocked.Exchange(ref _radioRefreshBusy, 0); }
            });
        }

        private void RefreshWifiSsidAsync()
        {
            if (Interlocked.CompareExchange(ref _ssidRefreshBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("netsh.exe", "wlan show interfaces")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };
                    string ssid = "";
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null)
                        {
                            string txt = p.StandardOutput.ReadToEnd();
                            p.WaitForExit(2000);
                            if (!string.IsNullOrEmpty(txt))
                            {
                                string[] lines = txt.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                for (int i = 0; i < lines.Length; i++)
                                {
                                    string ln = lines[i].Trim();
                                    if (ln.StartsWith("SSID", StringComparison.OrdinalIgnoreCase) && !ln.StartsWith("BSSID", StringComparison.OrdinalIgnoreCase))
                                    {
                                        int cIdx = ln.IndexOf(':');
                                        if (cIdx >= 0 && cIdx + 1 < ln.Length)
                                        {
                                            ssid = ln.Substring(cIdx + 1).Trim();
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    _cachedWifiSsid = ssid;
                    if (!string.IsNullOrEmpty(ssid))
                    {
                        SafeBeginInvoke(delegate
                        {
                            if (Visible && !_closing && _mode == PanelMode.ControlCenter && _tiles[0].IsActive)
                            {
                                _tiles[0].Subtitle = ssid;
                                _contentDirty = true;
                                if (!_clockSubscribed) RedrawLayered();
                            }
                        });
                    }
                }
                catch { }
                finally { Interlocked.Exchange(ref _ssidRefreshBusy, 0); }
            });
        }

        private void RefreshNetSpeedAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string spd = ShellNative.GetNetworkSpeedShort();
                    int spIdx = spd.IndexOf(' ');
                    string downOnly = spIdx > 0 ? spd.Substring(0, spIdx) : spd;
                    SafeBeginInvoke(delegate
                    {
                        if (string.IsNullOrEmpty(_netTxt))
                        {
                            _netTxt = downOnly;
                            _contentDirty = true;
                            if (Visible && !_closing && _mode == PanelMode.ControlCenter && !_clockSubscribed)
                                RedrawLayered();
                        }
                    });
                }
                catch { }
            });
        }

        private void RefreshAudioDevicesAsync()
        {
            if (Interlocked.CompareExchange(ref _devRefreshBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<AudioDeviceInfo> outs = CoreAudioVolume.GetAudioDevices(false);
                    List<AudioDeviceInfo> ins = CoreAudioVolume.GetAudioDevices(true);
                    SafeBeginInvoke(delegate
                    {
                        if (outs != null) _audioOuts = outs;
                        if (ins != null) _audioIns = ins;
                        if (Visible && !_closing)
                        {
                            ComputeLayout();
                            _contentDirty = true;
                            if (!_clockSubscribed) RedrawLayered();
                        }
                    });
                }
                catch { }
                finally { Interlocked.Exchange(ref _devRefreshBusy, 0); }
            });
        }

        private void OnVolSyncTick(object sender, EventArgs e)
        {
            if (IsDisposed || !Visible || _closing)
            {
                StopVolSync();
                return;
            }
            PollAudioStateAsync(false);
        }

        private void PollAudioStateAsync(bool snapIfFirst)
        {
            if (Interlocked.CompareExchange(ref _volPollBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int spkP, micP;
                    bool spkM, micM;
                    CoreAudioVolume.GetMasterVolumeAndMute(out spkP, out spkM);
                    CoreAudioVolume.GetMicVolumeAndMute(out micP, out micM);

                    SafeBeginInvoke(delegate
                    {
                        int now = Environment.TickCount;
                        bool changed = false;

                        if (_dragSlider != 1 && (_lastSpkInteractTick == 0 || unchecked(now - _lastSpkInteractTick) > 650))
                        {
                            if (!_audioInitialized || snapIfFirst)
                            {
                                _spkVol = spkP;
                                _spkMuted = spkM;
                                if (!_audioInitialized)
                                {
                                    _spkVolSpring.Snap(spkP);
                                    _spkMuteSpring.Snap(spkM ? 1f : 0f);
                                }
                                changed = true;
                            }
                            else if (_spkVol != spkP || _spkMuted != spkM)
                            {
                                _spkVol = spkP;
                                _spkMuted = spkM;
                                changed = true;
                            }
                        }

                        if (_dragSlider != 2 && (_lastMicInteractTick == 0 || unchecked(now - _lastMicInteractTick) > 650))
                        {
                            if (!_audioInitialized || snapIfFirst)
                            {
                                _micVol = micP;
                                _micMuted = micM;
                                if (!_audioInitialized)
                                {
                                    _micVolSpring.Snap(micP);
                                    _micMuteSpring.Snap(micM ? 1f : 0f);
                                }
                                changed = true;
                            }
                            else if (_micVol != micP || _micMuted != micM)
                            {
                                _micVol = micP;
                                _micMuted = micM;
                                changed = true;
                            }
                        }

                        _audioInitialized = true;
                        if (changed && Visible && !_closing)
                        {
                            _contentDirty = true;
                            EnsureClock();
                        }
                    });
                }
                catch { }
                finally { Interlocked.Exchange(ref _volPollBusy, 0); }
            });
        }

        private void QueueSetMasterVolume(int vol)
        {
            int clamped = Math.Max(0, Math.Min(100, vol));
            _spkVol = clamped;
            _spkMuted = (clamped == 0);
            _lastSpkInteractTick = Environment.TickCount;
            _spkVolSpring.Target = clamped;
            _spkMuteSpring.Target = _spkMuted ? 1f : 0f;
            InvalidateContent();

            Interlocked.Exchange(ref _pendingSpkVol, clamped);
            if (Interlocked.CompareExchange(ref _spkWorkerBusy, 1, 0) == 0)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        while (true)
                        {
                            int v = Interlocked.Exchange(ref _pendingSpkVol, -1);
                            if (v < 0) break;
                            CoreAudioVolume.SetMasterVolume(v);
                        }
                    }
                    catch { }
                    finally { Interlocked.Exchange(ref _spkWorkerBusy, 0); }
                });
            }
        }

        private void QueueSetMicVolume(int vol)
        {
            int clamped = Math.Max(0, Math.Min(100, vol));
            _micVol = clamped;
            _micMuted = (clamped == 0);
            _lastMicInteractTick = Environment.TickCount;
            _micVolSpring.Target = clamped;
            _micMuteSpring.Target = _micMuted ? 1f : 0f;
            InvalidateContent();

            Interlocked.Exchange(ref _pendingMicVol, clamped);
            if (Interlocked.CompareExchange(ref _micWorkerBusy, 1, 0) == 0)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        while (true)
                        {
                            int v = Interlocked.Exchange(ref _pendingMicVol, -1);
                            if (v < 0) break;
                            CoreAudioVolume.SetMicVolume(v);
                        }
                    }
                    catch { }
                    finally { Interlocked.Exchange(ref _micWorkerBusy, 0); }
                });
            }
        }

        private void ToggleMasterMuteAsync()
        {
            bool nextMute = !_spkMuted;
            _spkMuted = nextMute;
            _lastSpkInteractTick = Environment.TickCount;
            _spkMuteSpring.Target = nextMute ? 1f : 0f;
            InvalidateContent();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool actual = CoreAudioVolume.ToggleMasterMute();
                    SafeBeginInvoke(delegate
                    {
                        _spkMuted = actual;
                        _spkMuteSpring.Target = actual ? 1f : 0f;
                        if (Visible && !_closing) InvalidateContent();
                    });
                }
                catch { }
            });
        }

        private void ToggleMicMuteAsync()
        {
            bool nextMute = !_micMuted;
            _micMuted = nextMute;
            _lastMicInteractTick = Environment.TickCount;
            _micMuteSpring.Target = nextMute ? 1f : 0f;
            InvalidateContent();

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool actual = CoreAudioVolume.ToggleMicMute();
                    SafeBeginInvoke(delegate
                    {
                        _micMuted = actual;
                        _micMuteSpring.Target = actual ? 1f : 0f;
                        if (Visible && !_closing) InvalidateContent();
                    });
                }
                catch { }
            });
        }

        private void SwitchAudioDevice(AudioDeviceInfo target)
        {
            if (target == null || string.IsNullOrEmpty(target.Id)) return;

            // Optimistic UI update immediately
            List<AudioDeviceInfo> list = target.IsCapture ? _audioIns : _audioOuts;
            for (int i = 0; i < list.Count; i++)
            {
                list[i].IsDefault = string.Equals(list[i].Id, target.Id, StringComparison.OrdinalIgnoreCase);
            }
            if (_mode == PanelMode.ControlCenter && _deviceDrawerOpen)
            {
                _deviceDrawerOpen = false;
                _drawerSpring.Target = 0f;
            }
            InvalidateContent();

            string devId = target.Id;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool ok = CoreAudioVolume.SetDefaultAudioDevice(devId);
                    if (ok)
                    {
                        List<AudioDeviceInfo> outs = CoreAudioVolume.GetAudioDevices(false);
                        List<AudioDeviceInfo> ins = CoreAudioVolume.GetAudioDevices(true);
                        int spkP, micP;
                        bool spkM, micM;
                        CoreAudioVolume.GetMasterVolumeAndMute(out spkP, out spkM);
                        CoreAudioVolume.GetMicVolumeAndMute(out micP, out micM);

                        SafeBeginInvoke(delegate
                        {
                            if (outs != null) _audioOuts = outs;
                            if (ins != null) _audioIns = ins;
                            _spkVol = spkP;
                            _spkMuted = spkM;
                            _micVol = micP;
                            _micMuted = micM;
                            if (Visible && !_closing)
                            {
                                ComputeLayout();
                                InvalidateContent();
                            }
                        });
                    }
                }
                catch { }
            });
        }

        private void ExecutePowerLock()
        {
            AnimateClose();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!ShellNative.LockWorkStation())
                    {
                        Process.Start(new ProcessStartInfo { FileName = "rundll32.exe", Arguments = "user32.dll,LockWorkStation", UseShellExecute = false, CreateNoWindow = true });
                    }
                }
                catch { }
            });
        }

        private void ExecutePowerSleep()
        {
            AnimateClose();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!Application.SetSuspendState(PowerState.Suspend, false, false))
                    {
                        ShellNative.SetSuspendState(false, false, false);
                    }
                }
                catch { }
            });
        }

        private void ExecutePowerRestart()
        {
            AnimateClose();
            try { Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = "/r /t 0", UseShellExecute = false, CreateNoWindow = true }); } catch { }
        }

        private void ExecutePowerShutdown()
        {
            AnimateClose();
            try { Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = "/s /t 0", UseShellExecute = false, CreateNoWindow = true }); } catch { }
        }

        private void OpenUriAndClose(string uri)
        {
            AnimateClose();
            if (string.IsNullOrEmpty(uri)) return;
            try { Process.Start(new ProcessStartInfo { FileName = uri, UseShellExecute = true }); } catch { }
        }

        private void SafeBeginInvoke(Action act)
        {
            if (act == null || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(act); } catch { }
        }

        private static List<AudioDeviceInfo> CloneAudioList(List<AudioDeviceInfo> src)
        {
            List<AudioDeviceInfo> res = new List<AudioDeviceInfo>();
            if (src == null) return res;
            for (int i = 0; i < src.Count; i++)
            {
                AudioDeviceInfo s = src[i];
                if (s == null) continue;
                res.Add(new AudioDeviceInfo { Id = s.Id, Name = s.Name, IsDefault = s.IsDefault, IsCapture = s.IsCapture });
            }
            return res;
        }

        private static List<DeviceBatteryInfo> CloneBatteryList(List<DeviceBatteryInfo> src)
        {
            List<DeviceBatteryInfo> res = new List<DeviceBatteryInfo>();
            if (src == null) return res;
            for (int i = 0; i < src.Count; i++)
            {
                DeviceBatteryInfo b = src[i];
                if (b == null) continue;
                res.Add(new DeviceBatteryInfo { Name = b.Name, Percent = b.Percent, Kind = b.Kind });
            }
            return res;
        }

        private string GetActiveOutputName()
        {
            for (int i = 0; i < _audioOuts.Count; i++)
            {
                if (_audioOuts[i].IsDefault && !string.IsNullOrEmpty(_audioOuts[i].Name))
                    return _audioOuts[i].Name;
            }
            if (_audioOuts.Count > 0 && !string.IsNullOrEmpty(_audioOuts[0].Name))
                return _audioOuts[0].Name;
            return "Speakers";
        }

        private string GetEffectiveBatteryText()
        {
            if (!string.IsNullOrEmpty(_batTxt)) return _batTxt;
            try
            {
                PowerStatus ps = SystemInformation.PowerStatus;
                bool hasBat = (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f;
                return hasBat ? ((int)Math.Round(ps.BatteryLifePercent * 100f) + "%") : "AC";
            }
            catch { return "AC"; }
        }

        // =========================================================================
        // UNIFIED GEOMETRY & LAYOUT ENGINE
        // =========================================================================

        private float GetTargetDrawerHeight()
        {
            float content = MeasureDeviceDrawerContentHeight();
            if (content < 36f) content = 36f;
            return Math.Min((float)MaxDeviceDrawerH, content + 6f);
        }

        private float MeasureDeviceDrawerContentHeight()
        {
            float h = 4f;
            if (_audioOuts.Count > 0)
            {
                h += 18f; // Output header
                h += _audioOuts.Count * 30f;
            }
            if (_audioIns.Count > 0)
            {
                if (_audioOuts.Count > 0) h += 4f;
                h += 18f; // Input header
                h += _audioIns.Count * 30f;
            }
            if (_audioOuts.Count == 0 && _audioIns.Count == 0) h += 30f;
            return h;
        }

        private void ComputeLayout()
        {
            if (_mode == PanelMode.ControlCenter)
            {
                float drawerT = MotionCurves.Clamp01(_drawerSpring.Value);
                float powerT = MotionCurves.Clamp01(_powerDrawerSpring.Value);
                float drawerH = GetTargetDrawerHeight() * drawerT;
                float powerH = PowerDrawerH * powerT;
                float extraH = drawerH + powerH;

                float cardH = ModeACardBaseH + extraH;
                _curCanvasH = Math.Min(MaxCanvasH, (int)Math.Ceiling(ShadowTop + cardH + ShadowBottom));
                _cardRect = new RectangleF(ShadowLeft, ShadowTop, CardW, cardH);

                // 2x3 Quick Toggle Grid (y = 68..274)
                float gridY = ShadowTop + 56f;
                float tileW = 155f;
                float tileH = 62f;
                float gap = 10f;
                for (int i = 0; i < 6; i++)
                {
                    int col = i % 2;
                    int row = i / 2;
                    _tileRects[i] = new RectangleF(
                        ContentX + col * (tileW + gap),
                        gridY + row * (tileH + gap),
                        tileW,
                        tileH);
                }

                // Recessed Audio Card (y = 284, collapsed H = 136)
                float audioY = gridY + 206f + 10f; // 284
                float audioH = 136f + drawerH;
                _audioCardRect = new RectangleF(ContentX, audioY, ContentW, audioH);

                float innerX = ContentX + 12f;
                float innerW = ContentW - 24f; // 296
                _devPillRect = new RectangleF(innerX, audioY + 10f, innerW, 30f);

                // Inline Audio Device Drawer
                _drawerClipRect = new RectangleF(innerX, _devPillRect.Bottom + 4f, innerW, Math.Max(0f, drawerH - 4f));
                _drawerRows.Clear();
                _drawerContentH = MeasureDeviceDrawerContentHeight();
                float maxScroll = Math.Max(0f, _drawerContentH - Math.Max(1f, _drawerClipRect.Height));
                if (_drawerScrollTarget > maxScroll) _drawerScrollTarget = maxScroll;
                if (_drawerScrollTarget < 0f) _drawerScrollTarget = 0f;

                if (drawerH > 2f)
                {
                    float ry = _drawerClipRect.Y + 2f - _drawerScrollSpring.Value;
                    if (_audioOuts.Count > 0)
                    {
                        _drawerRows.Add(new DeviceRowHit { Rect = new RectangleF(innerX, ry, innerW, 18f), IsHeader = true, HeaderText = ShellL10n.T("outputDevices") });
                        ry += 18f;
                        for (int i = 0; i < _audioOuts.Count; i++)
                        {
                            _drawerRows.Add(new DeviceRowHit { Rect = new RectangleF(innerX, ry, innerW - (maxScroll > 1f ? 8f : 0f), 27f), Device = _audioOuts[i], IsHeader = false });
                            ry += 30f;
                        }
                    }
                    if (_audioIns.Count > 0)
                    {
                        if (_audioOuts.Count > 0) ry += 4f;
                        _drawerRows.Add(new DeviceRowHit { Rect = new RectangleF(innerX, ry, innerW, 18f), IsHeader = true, HeaderText = ShellL10n.T("inputDevices") });
                        ry += 18f;
                        for (int i = 0; i < _audioIns.Count; i++)
                        {
                            _drawerRows.Add(new DeviceRowHit { Rect = new RectangleF(innerX, ry, innerW - (maxScroll > 1f ? 8f : 0f), 27f), Device = _audioIns[i], IsHeader = false });
                            ry += 30f;
                        }
                    }
                }

                // Volume & Mic Sliders inside Audio Card
                float volSectionY = _devPillRect.Bottom + 6f + drawerH; // 330 + drawerH
                float spkSliderY = volSectionY + 16f;
                _spkMuteRect = new RectangleF(innerX, spkSliderY, 24f, 24f);
                _spkTrackRect = new RectangleF(innerX + 30f, spkSliderY, innerW - 30f, 24f);
                _spkHitRect = new RectangleF(innerX + 26f, spkSliderY - 2f, innerW - 24f, 28f);

                float micSectionY = spkSliderY + 28f;
                float micSliderY = micSectionY + 16f;
                _micMuteRect = new RectangleF(innerX, micSliderY, 24f, 24f);
                _micTrackRect = new RectangleF(innerX + 30f, micSliderY, innerW - 30f, 24f);
                _micHitRect = new RectangleF(innerX + 26f, micSliderY - 2f, innerW - 24f, 28f);

                // Telemetry Strip
                float teleY = _audioCardRect.Bottom + 6f;
                _teleRect = new RectangleF(ContentX + 2f, teleY, ContentW - 4f, 22f);

                // Bottom Power Docklet (4 equal-width rounded buttons)
                float dockY = _teleRect.Bottom + 4f;
                float btnGap = 8f;
                float btnW = (ContentW - btnGap * 3f) * 0.25f; // 74px exact
                for (int i = 0; i < 4; i++)
                {
                    _pwrBtnRects[i] = new RectangleF(ContentX + i * (btnW + btnGap), dockY, btnW, 34f);
                }

                // Inline Power Action Strip (expands smoothly below the 4 buttons when Power clicked)
                _pwrSubClipRect = new RectangleF(ContentX, dockY + 42f, ContentW, Math.Max(0f, powerH - 8f));
                float subW = (ContentW - 16f) / 3f;
                for (int i = 0; i < 3; i++)
                {
                    _pwrSubRects[i] = new RectangleF(ContentX + i * (subW + 8f), dockY + 42f, subW, 34f);
                }
            }
            else
            {
                // Mode B: Sleek Volume Mixer & Media Hub (384 x 380)
                _curCanvasH = ModeBBaseCanvasH;
                _cardRect = new RectangleF(ShadowLeft, ShadowTop, CardW, ModeBCardBaseH);

                // Inline Device Switcher Card (y = 62..160, H = 98)
                float devY = ShadowTop + 50f;
                _mixerCardRect = new RectangleF(ContentX, devY, ContentW, 98f);
                _mixerListClipRect = new RectangleF(ContentX + 8f, devY + 6f, ContentW - 16f, 86f);

                // Build combined Outputs + Inputs device list (scrollable if > 3 devices)
                _mixerRows.Clear();
                int totalDevs = _audioOuts.Count + _audioIns.Count;
                _mixerContentH = totalDevs > 0 ? (totalDevs * 30f - 4f) : 26f;
                float maxMixScroll = Math.Max(0f, _mixerContentH - _mixerListClipRect.Height);
                if (_mixerScrollTarget > maxMixScroll) _mixerScrollTarget = maxMixScroll;
                if (_mixerScrollTarget < 0f) _mixerScrollTarget = 0f;

                float my = _mixerListClipRect.Y - _mixerScrollSpring.Value;
                float rowW = _mixerListClipRect.Width - (maxMixScroll > 1f ? 8f : 0f);
                for (int i = 0; i < _audioOuts.Count; i++)
                {
                    _mixerRows.Add(new DeviceRowHit { Rect = new RectangleF(_mixerListClipRect.X, my, rowW, 26f), Device = _audioOuts[i], IsHeader = false });
                    my += 30f;
                }
                for (int i = 0; i < _audioIns.Count; i++)
                {
                    _mixerRows.Add(new DeviceRowHit { Rect = new RectangleF(_mixerListClipRect.X, my, rowW, 26f), Device = _audioIns[i], IsHeader = false });
                    my += 30f;
                }

                // Sliders Card (y = 168..258, H = 90)
                float slCardY = _mixerCardRect.Bottom + 8f;
                _mixerSlidersCardRect = new RectangleF(ContentX, slCardY, ContentW, 90f);
                float innerX = ContentX + 12f;
                float innerW = ContentW - 24f;

                float spkSliderY = slCardY + 21f;
                _spkMuteRect = new RectangleF(innerX, spkSliderY, 24f, 24f);
                _spkTrackRect = new RectangleF(innerX + 30f, spkSliderY, innerW - 30f, 24f);
                _spkHitRect = new RectangleF(innerX + 26f, spkSliderY - 2f, innerW - 24f, 28f);

                float micSliderY = slCardY + 62f;
                _micMuteRect = new RectangleF(innerX, micSliderY, 24f, 24f);
                _micTrackRect = new RectangleF(innerX + 30f, micSliderY, innerW - 30f, 24f);
                _micHitRect = new RectangleF(innerX + 26f, micSliderY - 2f, innerW - 24f, 28f);

                // Now Playing + Sound Settings Card (y = 266..346, H = 80)
                float npY = _mixerSlidersCardRect.Bottom + 8f;
                _npCardRect = new RectangleF(ContentX, npY, ContentW, 80f);
                float btnY = npY + 44f;
                _mediaBtnRects[0] = new RectangleF(ContentX + 12f, btnY, 34f, 26f);  // Prev
                _mediaBtnRects[1] = new RectangleF(ContentX + 52f, btnY, 44f, 26f);  // Play/Pause
                _mediaBtnRects[2] = new RectangleF(ContentX + 102f, btnY, 34f, 26f); // Next
                _mediaBtnRects[3] = new RectangleF(ContentX + 146f, btnY, ContentW - 158f, 26f); // Sound Settings
            }
        }

        // =========================================================================
        // MOUSE INTERACTION & HIT-TESTING
        // =========================================================================

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_closing) return;
            _mousePos = e.Location;

            if (_dragSlider == 1)
            {
                UpdateSliderFromX(1, e.X);
                return;
            }
            if (_dragSlider == 2)
            {
                UpdateSliderFromX(2, e.X);
                return;
            }

            UpdateHoverStates(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_dragSlider != 0) return;
            _mousePos = new Point(-9999, -9999);
            UpdateHoverStates(_mousePos);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_closing) return;
            _mousePos = e.Location;
            PointF pt = new PointF(e.X, e.Y);

            // Clicking outside glass card closes panel cleanly
            if (!_cardRect.Contains(pt))
            {
                AnimateClose();
                return;
            }

            if (e.Button == MouseButtons.Right)
            {
                HandleRightClick(pt);
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            // Slider drag capture
            if (_spkHitRect.Contains(pt))
            {
                _dragSlider = 1;
                Capture = true;
                UpdateSliderFromX(1, e.X);
                return;
            }
            if (_micHitRect.Contains(pt))
            {
                _dragSlider = 2;
                Capture = true;
                UpdateSliderFromX(2, e.X);
                return;
            }

            if (_mode == PanelMode.ControlCenter)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (_tileRects[i].Contains(pt))
                    {
                        _downTile = i;
                        InvalidateContent();
                        return;
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    if (_pwrBtnRects[i].Contains(pt))
                    {
                        _downPwrBtn = i;
                        InvalidateContent();
                        return;
                    }
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    if (_mediaBtnRects[i].Contains(pt))
                    {
                        _downMediaBtn = i;
                        InvalidateContent();
                        return;
                    }
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_closing) return;

            if (_dragSlider != 0)
            {
                _dragSlider = 0;
                Capture = false;
                UpdateHoverStates(e.Location);
                InvalidateContent();
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            PointF pt = new PointF(e.X, e.Y);
            int prevDownTile = _downTile;
            int prevDownPwr = _downPwrBtn;
            int prevDownMedia = _downMediaBtn;
            _downTile = -1;
            _downPwrBtn = -1;
            _downMediaBtn = -1;

            if (prevDownTile >= 0 || prevDownPwr >= 0 || prevDownMedia >= 0)
            {
                InvalidateContent();
            }

            HandleLeftClick(pt, prevDownTile, prevDownPwr, prevDownMedia);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_closing) return;
            PointF pt = new PointF(e.X, e.Y);
            int deltaStep = e.Delta > 0 ? 1 : -1;

            if (_mode == PanelMode.ControlCenter)
            {
                if (_deviceDrawerOpen && _drawerClipRect.Contains(pt))
                {
                    float maxScroll = Math.Max(0f, _drawerContentH - _drawerClipRect.Height);
                    if (maxScroll > 1f)
                    {
                        _drawerScrollTarget = Math.Max(0f, Math.Min(maxScroll, _drawerScrollTarget - deltaStep * 32f));
                        InvalidateContent();
                        return;
                    }
                }

                if (_micHitRect.Contains(pt) || _micMuteRect.Contains(pt))
                {
                    QueueSetMicVolume(_micVol + deltaStep * 4);
                    return;
                }
                if (_spkHitRect.Contains(pt) || _spkMuteRect.Contains(pt) || _audioCardRect.Contains(pt))
                {
                    QueueSetMasterVolume(_spkVol + deltaStep * 4);
                    return;
                }
            }
            else
            {
                if (_mixerListClipRect.Contains(pt))
                {
                    float maxScroll = Math.Max(0f, _mixerContentH - _mixerListClipRect.Height);
                    if (maxScroll > 1f)
                    {
                        _mixerScrollTarget = Math.Max(0f, Math.Min(maxScroll, _mixerScrollTarget - deltaStep * 30f));
                        InvalidateContent();
                        return;
                    }
                }

                if (_micHitRect.Contains(pt) || _micMuteRect.Contains(pt))
                {
                    QueueSetMicVolume(_micVol + deltaStep * 4);
                    return;
                }
                QueueSetMasterVolume(_spkVol + deltaStep * 4);
            }
        }

        private void UpdateHoverStates(Point ptInt)
        {
            PointF pt = new PointF(ptInt.X, ptInt.Y);
            bool changed = false;
            bool overInteractive = false;

            bool newSpkMute = _spkMuteRect.Contains(pt);
            bool newMicMute = _micMuteRect.Contains(pt);
            bool newSpkTrack = _spkHitRect.Contains(pt);
            bool newMicTrack = _micHitRect.Contains(pt);

            if (newSpkMute != _hovSpkMute) { _hovSpkMute = newSpkMute; changed = true; }
            if (newMicMute != _hovMicMute) { _hovMicMute = newMicMute; changed = true; }
            if (newSpkTrack != _hovSpkTrack) { _hovSpkTrack = newSpkTrack; changed = true; }
            if (newMicTrack != _hovMicTrack) { _hovMicTrack = newMicTrack; changed = true; }
            if (newSpkMute || newMicMute || newSpkTrack || newMicTrack) overInteractive = true;

            if (_mode == PanelMode.ControlCenter)
            {
                int newTile = -1;
                for (int i = 0; i < 6; i++)
                {
                    if (_tileRects[i].Contains(pt)) { newTile = i; overInteractive = true; break; }
                }
                if (newTile != _hovTile) { _hovTile = newTile; changed = true; }

                bool newDevPill = _devPillRect.Contains(pt);
                if (newDevPill) overInteractive = true;
                if (newDevPill != _hovDevPill) { _hovDevPill = newDevPill; changed = true; }

                int newDrawerRow = -1;
                if (_drawerSpring.Value > 0.1f && _drawerClipRect.Contains(pt))
                {
                    for (int i = 0; i < _drawerRows.Count; i++)
                    {
                        if (!_drawerRows[i].IsHeader && _drawerRows[i].Rect.Contains(pt))
                        {
                            newDrawerRow = i;
                            overInteractive = true;
                            break;
                        }
                    }
                }
                if (newDrawerRow != _hovDrawerRow) { _hovDrawerRow = newDrawerRow; changed = true; }

                int newPwr = -1;
                for (int i = 0; i < 4; i++)
                {
                    if (_pwrBtnRects[i].Contains(pt)) { newPwr = i; overInteractive = true; break; }
                }
                if (newPwr != _hovPwrBtn) { _hovPwrBtn = newPwr; changed = true; }

                int newPwrSub = -1;
                if (_powerDrawerSpring.Value > 0.1f && _pwrSubClipRect.Contains(pt))
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (_pwrSubRects[i].Contains(pt)) { newPwrSub = i; overInteractive = true; break; }
                    }
                }
                if (newPwrSub != _hovPwrSub) { _hovPwrSub = newPwrSub; changed = true; }
            }
            else
            {
                int newMixRow = -1;
                if (_mixerListClipRect.Contains(pt))
                {
                    for (int i = 0; i < _mixerRows.Count; i++)
                    {
                        if (_mixerRows[i].Rect.Contains(pt)) { newMixRow = i; overInteractive = true; break; }
                    }
                }
                if (newMixRow != _hovMixerRow) { _hovMixerRow = newMixRow; changed = true; }

                int newMedia = -1;
                for (int i = 0; i < 4; i++)
                {
                    if (_mediaBtnRects[i].Contains(pt)) { newMedia = i; overInteractive = true; break; }
                }
                if (newMedia != _hovMediaBtn) { _hovMediaBtn = newMedia; changed = true; }
            }

            Cursor targetCur = overInteractive ? Cursors.Hand : Cursors.Default;
            if (Cursor != targetCur) Cursor = targetCur;

            if (changed)
            {
                _contentDirty = true;
                EnsureClock();
            }
        }

        private void UpdateSliderFromX(int which, int mouseX)
        {
            RectangleF tr = (which == 1) ? _spkTrackRect : _micTrackRect;
            float pad = 7f;
            float usableW = Math.Max(1f, tr.Width - pad * 2f);
            float t = MotionCurves.Clamp01((mouseX - (tr.X + pad)) / usableW);
            int pct = (int)Math.Round(t * 100f);
            if (which == 1) QueueSetMasterVolume(pct);
            else QueueSetMicVolume(pct);
        }

        private void HandleLeftClick(PointF pt, int downTile, int downPwr, int downMedia)
        {
            if (_spkMuteRect.Contains(pt))
            {
                ToggleMasterMuteAsync();
                return;
            }
            if (_micMuteRect.Contains(pt))
            {
                ToggleMicMuteAsync();
                return;
            }

            if (_mode == PanelMode.ControlCenter)
            {
                if (downTile >= 0 && downTile < 6 && _tileRects[downTile].Contains(pt))
                {
                    ExecuteTileToggle(downTile);
                    return;
                }

                if (_devPillRect.Contains(pt))
                {
                    _deviceDrawerOpen = !_deviceDrawerOpen;
                    if (_deviceDrawerOpen)
                    {
                        _powerDrawerOpen = false;
                        _armedPowerAction = -1;
                        _powerDrawerSpring.Target = 0f;
                        RefreshAudioDevicesAsync();
                    }
                    _drawerSpring.Target = _deviceDrawerOpen ? 1f : 0f;
                    InvalidateContent();
                    return;
                }

                if (_drawerSpring.Value > 0.25f && _drawerClipRect.Contains(pt))
                {
                    for (int i = 0; i < _drawerRows.Count; i++)
                    {
                        if (!_drawerRows[i].IsHeader && _drawerRows[i].Rect.Contains(pt))
                        {
                            SwitchAudioDevice(_drawerRows[i].Device);
                            return;
                        }
                    }
                }

                if (downPwr >= 0 && downPwr < 4 && _pwrBtnRects[downPwr].Contains(pt))
                {
                    if (downPwr == 0)
                    {
                        ExecutePowerLock();
                    }
                    else if (downPwr == 1)
                    {
                        ExecutePowerSleep();
                    }
                    else if (downPwr == 2)
                    {
                        AnimateClose();
                        if (_onOpenSettings != null) _onOpenSettings();
                        else try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:", UseShellExecute = true }); } catch { }
                    }
                    else if (downPwr == 3)
                    {
                        _powerDrawerOpen = !_powerDrawerOpen;
                        _armedPowerAction = -1;
                        if (_powerDrawerOpen)
                        {
                            _deviceDrawerOpen = false;
                            _drawerSpring.Target = 0f;
                        }
                        _powerDrawerSpring.Target = _powerDrawerOpen ? 1f : 0f;
                        InvalidateContent();
                    }
                    return;
                }

                if (_powerDrawerSpring.Value > 0.25f && _pwrSubClipRect.Contains(pt))
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (_pwrSubRects[i].Contains(pt))
                        {
                            if (i == 0)
                            {
                                ExecutePowerSleep();
                            }
                            else if (i == 1)
                            {
                                if (_armedPowerAction == 1) ExecutePowerRestart();
                                else { _armedPowerAction = 1; _armedPowerTick = Environment.TickCount; InvalidateContent(); }
                            }
                            else if (i == 2)
                            {
                                if (_armedPowerAction == 2) ExecutePowerShutdown();
                                else { _armedPowerAction = 2; _armedPowerTick = Environment.TickCount; InvalidateContent(); }
                            }
                            return;
                        }
                    }
                }
            }
            else
            {
                if (_mixerListClipRect.Contains(pt))
                {
                    for (int i = 0; i < _mixerRows.Count; i++)
                    {
                        if (_mixerRows[i].Rect.Contains(pt))
                        {
                            SwitchAudioDevice(_mixerRows[i].Device);
                            return;
                        }
                    }
                }

                if (downMedia >= 0 && downMedia < 4 && _mediaBtnRects[downMedia].Contains(pt))
                {
                    if (downMedia == 0)
                    {
                        if (_onPrev != null) _onPrev();
                    }
                    else if (downMedia == 1)
                    {
                        // Instant Optimistic UI Play/Pause flip
                        _isPlaying = !_isPlaying;
                        InvalidateContent();
                        if (_onPlayPause != null) _onPlayPause();
                    }
                    else if (downMedia == 2)
                    {
                        if (_onNext != null) _onNext();
                    }
                    else if (downMedia == 3)
                    {
                        OpenUriAndClose("ms-settings:sound");
                    }
                    return;
                }
            }
        }

        private void HandleRightClick(PointF pt)
        {
            if (_mode == PanelMode.ControlCenter)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (_tileRects[i].Contains(pt))
                    {
                        OpenUriAndClose(_tiles[i].SettingsUri);
                        return;
                    }
                }
                if (_devPillRect.Contains(pt) || _audioCardRect.Contains(pt))
                {
                    OpenUriAndClose("ms-settings:sound");
                    return;
                }
                if (_pwrBtnRects[2].Contains(pt))
                {
                    OpenUriAndClose("ms-settings:");
                    return;
                }
            }
            else
            {
                if (_mediaBtnRects[3].Contains(pt))
                {
                    AnimateClose();
                    try { Process.Start("sndvol.exe"); } catch { }
                    return;
                }
            }
        }

        // =========================================================================
        // SINGLE-SURFACE PER-PIXEL ALPHA RENDERER (UpdateLayeredWindow)
        // =========================================================================

        private static Color BlendColorQuantized(Color a, Color b, float t)
        {
            float q = (float)Math.Round(MotionCurves.Clamp01(t) * 24f) / 24f;
            int alpha = (int)Math.Round(MotionCurves.Lerp(a.A, b.A, q));
            int red = (int)Math.Round(MotionCurves.Lerp(a.R, b.R, q));
            int green = (int)Math.Round(MotionCurves.Lerp(a.G, b.G, q));
            int blue = (int)Math.Round(MotionCurves.Lerp(a.B, b.B, q));
            return Color.FromArgb(
                Math.Max(0, Math.Min(255, alpha)),
                Math.Max(0, Math.Min(255, red)),
                Math.Max(0, Math.Min(255, green)),
                Math.Max(0, Math.Min(255, blue)));
        }

        private void ReleaseCachedHBitmap()
        {
            if (_cachedHBitmap != IntPtr.Zero)
            {
                try { ShellNative.DeleteObject(_cachedHBitmap); } catch { }
                _cachedHBitmap = IntPtr.Zero;
            }
        }

        private void EnsureLayerBitmap()
        {
            if (_layerBmp == null || _layerBmp.Width != CanvasW || _layerBmp.Height != MaxCanvasH)
            {
                ReleaseCachedHBitmap();
                if (_layerBmp != null) _layerBmp.Dispose();
                _layerBmp = new Bitmap(CanvasW, MaxCanvasH, PixelFormat.Format32bppPArgb);
                _contentDirty = true;
            }
        }

        private void EnsureShellCache(int drawH, Color violet)
        {
            int argb = violet.ToArgb();
            int themeVer = AuraTheme.Version;
            if (_shellCacheBmp != null && _shellCacheH == drawH && _shellCacheAccent == argb && _cachedThemeVer == themeVer) return;

            if (_shellCacheBmp == null || _shellCacheBmp.Width != CanvasW || _shellCacheBmp.Height != MaxCanvasH)
            {
                if (_shellCacheBmp != null) _shellCacheBmp.Dispose();
                _shellCacheBmp = new Bitmap(CanvasW, MaxCanvasH, PixelFormat.Format32bppPArgb);
            }

            using (Graphics sg = Graphics.FromImage(_shellCacheBmp))
            {
                sg.SetClip(new Rectangle(0, 0, CanvasW, drawH));
                sg.Clear(Color.Transparent);
                sg.SmoothingMode = SmoothingMode.AntiAlias;
                sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                DrawOuterShadowAndGlass(sg, _cardRect, violet);
            }

            _shellCacheH = drawH;
            _shellCacheAccent = argb;
            _cachedThemeVer = themeVer;
        }

        private void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                EnsureLayerBitmap();
                int drawH = Math.Max(64, Math.Min(MaxCanvasH, _curCanvasH));

                float openRaw = _openSpring.Value;
                float openClamped = MotionCurves.Clamp01(openRaw);
                float easeAlpha = MotionCurves.EaseOutEmil(openClamped);
                byte layerAlpha = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(255f * easeAlpha)));

                // Clamp vertical position when drawer expands near bottom of screen
                int desiredWinTop = _targetCardTop - ShadowTop;
                int maxWinTop = _screenBounds.Bottom - drawH + ShadowBottom - 4;
                if (desiredWinTop > maxWinTop) desiredWinTop = Math.Max(_screenBounds.Top - ShadowTop + 4, maxWinTop);
                int slideOffset = (int)Math.Round(10f * (1f - openRaw));
                int curWinTop = desiredWinTop - slideOffset;

                if (_contentDirty || _cachedHBitmap == IntPtr.Zero || _cachedThemeVer != AuraTheme.Version)
                {
                    Color violet = ShellDesign.ResolveViolet(AccentColor);
                    EnsureShellCache(drawH, violet);

                    using (Graphics g = Graphics.FromImage(_layerBmp))
                    {
                        g.SetClip(new Rectangle(0, 0, CanvasW, drawH));
                        // Blit cached feathered shadow + violet halo + glass shell in one fast memcpy
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImage(_shellCacheBmp, new Rectangle(0, 0, CanvasW, drawH), new Rectangle(0, 0, CanvasW, drawH), GraphicsUnit.Pixel);
                        g.CompositingMode = CompositingMode.SourceOver;

                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                        if (_mode == PanelMode.ControlCenter)
                        {
                            DrawControlCenterBody(g, violet);
                        }
                        else
                        {
                            DrawVolumeMixerBody(g, violet);
                        }
                    }

                    ReleaseCachedHBitmap();
                    _cachedHBitmap = _layerBmp.GetHbitmap(Color.FromArgb(0));
                    _contentDirty = false;
                }

                IntPtr sdc = ShellNative.GetDC(IntPtr.Zero);
                IntPtr mdc = ShellNative.CreateCompatibleDC(sdc);
                IntPtr oldBmp = IntPtr.Zero;
                try
                {
                    oldBmp = ShellNative.SelectObject(mdc, _cachedHBitmap);
                    ShellNative.SIZE sz = new ShellNative.SIZE { cx = CanvasW, cy = drawH };
                    ShellNative.POINT ptSrc = new ShellNative.POINT { x = 0, y = 0 };
                    ShellNative.POINT ptDst = new ShellNative.POINT { x = _winLeft, y = curWinTop };
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION
                    {
                        BlendOp = 0,
                        BlendFlags = 0,
                        SourceConstantAlpha = layerAlpha,
                        AlphaFormat = 1
                    };
                    ShellNative.UpdateLayeredWindow(this.Handle, sdc, ref ptDst, ref sz, mdc, ref ptSrc, 0, ref bf, 2);
                }
                finally
                {
                    if (oldBmp != IntPtr.Zero) ShellNative.SelectObject(mdc, oldBmp);
                    ShellNative.DeleteDC(mdc);
                    ShellNative.ReleaseDC(IntPtr.Zero, sdc);
                }
            }
            catch { }
        }

        private void DrawOuterShadowAndGlass(Graphics g, RectangleF r, Color violet)
        {
            if (r.Width < 16f || r.Height < 16f) return;

            // 1. Soft feathered drop shadow (5 concentric rounded passes shifted downward)
            int[] shAlpha = new int[] { 6, 11, 18, 28, 42 };
            float[] shGrow = new float[] { 13f, 9.5f, 6.5f, 4f, 2f };
            float[] shOffY = new float[] { 7.5f, 5.5f, 4f, 2.5f, 1.5f };
            for (int i = 0; i < shAlpha.Length; i++)
            {
                float gr = shGrow[i];
                RectangleF sr = new RectangleF(r.X - gr, r.Y - gr * 0.5f + shOffY[i], r.Width + gr * 2f, r.Height + gr * 1.4f);
                using (GraphicsPath sp = GdiPool.MakeRoundRectF(sr, ShellRadius + gr * 0.45f))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(shAlpha[i], 0, 0, 0)), sp);
                }
            }

            // 2. Subtle ambient violet halo hugging the shell rim
            RectangleF haloOuter = new RectangleF(r.X - 4.5f, r.Y - 3.5f, r.Width + 9f, r.Height + 8f);
            using (GraphicsPath hp1 = GdiPool.MakeRoundRectF(haloOuter, ShellRadius + 3f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(12, violet)), hp1);
            }
            RectangleF haloInner = new RectangleF(r.X - 1.8f, r.Y - 1.5f, r.Width + 3.6f, r.Height + 3.2f);
            using (GraphicsPath hp2 = GdiPool.MakeRoundRectF(haloInner, ShellRadius + 1.2f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(24, violet)), hp2);
            }

            // 3. Theme-tinted Dark Glass Shell (R=24px)
            AuraThemePalette pal = AuraTheme.Current;
            using (GraphicsPath shellPath = GdiPool.MakeRoundRectF(r, ShellRadius))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    r,
                    Color.FromArgb(246, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(244, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f))
                {
                    g.FillPath(bg, shellPath);
                }

                // Subtle top ambient violet sheen inside the glass
                GraphicsState st = g.Save();
                g.SetClip(shellPath);
                RectangleF sheenR = new RectangleF(r.X, r.Y, r.Width, 92f);
                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    sheenR,
                    Color.FromArgb(18, violet),
                    Color.FromArgb(0, violet),
                    90f))
                {
                    g.FillRectangle(sheen, sheenR);
                }
                g.Restore(st);

                // Luminous 1px #AFA0FF @ 24% outer border
                g.DrawPath(GdiPool.GetPen(ShellDesign.Rim, 1f), shellPath);
            }

            // 4. Crisp top specular inner hairline
            if (r.Width > ShellRadius * 2f + 8f)
            {
                g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), r.X + ShellRadius, r.Y + 1.2f, r.Right - ShellRadius, r.Y + 1.2f);
            }
        }

        private void DrawHeader(Graphics g, string title, string pillText, bool cyanDot, Color violet)
        {
            float hy = ShadowTop + 14f;
            float pillW = 0f;

            if (!string.IsNullOrEmpty(pillText))
            {
                SizeF sz = g.MeasureString(pillText, _fBadge);
                float maxPillW = cyanDot ? 136f : 152f;
                pillW = Math.Max(78f, Math.Min(maxPillW, sz.Width + (cyanDot ? 26f : 20f)));
                RectangleF pr = new RectangleF(ContentX + ContentW - pillW, hy + 2f, pillW, 24f);
                AuraThemePalette pal = AuraTheme.Current;
                using (GraphicsPath pp = GdiPool.MakeRoundRectF(pr, 12f))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(216, pal.GlassCardOpaque.R, pal.GlassCardOpaque.G, pal.GlassCardOpaque.B)), pp);
                    using (LinearGradientBrush gb = new LinearGradientBrush(pr, Color.FromArgb(48, violet), Color.FromArgb(30, pal.Secondary), 0f))
                    {
                        g.FillPath(gb, pp);
                    }
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(110, violet), 1f), pp);
                }

                if (cyanDot)
                {
                    // Soft cyan glow dot
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(68, ShellDesign.Cyan)), pr.X + 7f, pr.Y + 7f, 10f, 10f);
                    g.FillEllipse(GdiPool.GetBrush(ShellDesign.Cyan), pr.X + 9.2f, pr.Y + 9.2f, 5.6f, 5.6f);
                    g.DrawString(pillText, _fBadge, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(pr.X + 19f, pr.Y, pr.Width - 24f, pr.Height), _sfLeft);
                }
                else
                {
                    g.DrawString(pillText, _fBadge, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(pr.X + 8f, pr.Y, pr.Width - 16f, pr.Height), _sfCenter);
                }
            }

            float titleW = Math.Max(60f, ContentW - pillW - 10f);
            g.DrawString(title, _fTitle, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(ContentX, hy, titleW, 28f), _sfLeft);
        }

        // =========================================================================
        // MODE A: CONTROL CENTER RENDERING
        // =========================================================================

        private void DrawControlCenterBody(Graphics g, Color violet)
        {
            DrawHeader(g, LocalizeCcTitle(), "AuraWall OS", true, violet);

            // 2x3 Quick Toggle Grid
            for (int i = 0; i < 6; i++)
            {
                DrawToggleTile(g, _tiles[i], _tileRects[i], violet);
            }

            // Recessed Audio Card (#17142B, R=16px)
            DrawAudioCard(g, violet);

            // Telemetry Strip
            DrawTelemetryStrip(g);

            // Bottom Power Docklet + Optional Inline Power Strip
            DrawPowerDocklet(g, violet);
        }

        private void DrawToggleTile(Graphics g, ToggleTileState t, RectangleF rect, Color violet)
        {
            float act = MotionCurves.Clamp01(t.ActiveSpring.Value);
            float hov = MotionCurves.Clamp01(t.HoverSpring.Value);
            float prs = MotionCurves.Clamp01(t.PressSpring.Value);

            float inset = prs * 1.2f;
            RectangleF r = new RectangleF(rect.X + inset, rect.Y + inset, Math.Max(8f, rect.Width - inset * 2f), Math.Max(8f, rect.Height - inset * 2f));

            Color baseBg = BlendColorQuantized(ShellDesign.GlassCard, ShellDesign.GlassHover, hov);

            using (GraphicsPath gp = GdiPool.MakeRoundRectF(r, 14f))
            {
                g.FillPath(GdiPool.GetBrush(baseBg), gp);

                // Active: Violet -> Cyan diagonal gradient fill (~28% alpha, +hover boost)
                if (act > 0.01f)
                {
                    int ga = Math.Max(1, Math.Min(115, (int)Math.Round((72f + 16f * hov) * act)));
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        r,
                        Color.FromArgb(ga, violet),
                        Color.FromArgb(ga, ShellDesign.Cyan),
                        30f))
                    {
                        g.FillPath(grad, gp);
                    }
                }

                // Border: luminous accent when active, theme rim when inactive
                AuraThemePalette pal = AuraTheme.Current;
                Color bdrCol = (act > 0.04f)
                    ? BlendColorQuantized(ShellDesign.RimSoft, Color.FromArgb(Math.Min(230, (int)(168 + 32 * hov)), violet), act)
                    : BlendColorQuantized(ShellDesign.RimSoft, Color.FromArgb(88, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), hov);
                g.DrawPath(GdiPool.GetPen(bdrCol, 1f), gp);

                // Subtle top specular inner line on active/hovered tile
                float shine = Math.Max(act, hov);
                if (shine > 0.1f && r.Width > 32f)
                {
                    int sa = (int)Math.Round((22f + 26f * shine) / 6f) * 6;
                    g.DrawLine(GdiPool.GetPen(Color.FromArgb(Math.Min(80, sa), pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f), r.X + 14f, r.Y + 1.1f, r.Right - 14f, r.Y + 1.1f);
                }
            }

            // Text (left)
            Color titleCol = (act > 0.35f) ? Color.White : ShellDesign.TextPrimary;
            Color subCol = BlendColorQuantized(ShellDesign.TextMuted, ShellDesign.Cyan, act);
            float midY = r.Y + r.Height * 0.5f;
            float textW = Math.Max(40f, r.Width - 44f);
            g.DrawString(t.Title, _fTileTitle, GdiPool.GetBrush(titleCol), new RectangleF(r.X + 12f, midY - 19f, textW, 20f), _sfLeft);
            g.DrawString(t.Subtitle, _fTileSub, GdiPool.GetBrush(subCol), new RectangleF(r.X + 12f, midY + 1f, textW, 17f), _sfLeft);

            // Crisp minimal vector icon (right)
            Color icoCol = BlendColorQuantized(ShellDesign.TextMuted, ShellDesign.Cyan, act);
            DrawTileIcon(g, t.IconKind, r.Right - 20f, midY, icoCol);
        }

        private void DrawTileIcon(Graphics g, string kind, float cx, float cy, Color fg)
        {
            Pen p = GdiPool.GetRoundPen(fg, 1.6f);
            SolidBrush sb = GdiPool.GetBrush(fg);

            if (kind == "wifi")
            {
                g.DrawArc(p, cx - 8.2f, cy - 4.4f, 16.4f, 16.4f, 225, 90);
                g.DrawArc(p, cx - 5.2f, cy - 1.4f, 10.4f, 10.4f, 225, 90);
                g.FillEllipse(sb, cx - 1.5f, cy + 4.3f, 3.0f, 3.0f);
            }
            else if (kind == "bt")
            {
                g.DrawLine(p, cx, cy - 6.8f, cx, cy + 6.8f);
                g.DrawLine(p, cx, cy - 6.8f, cx + 4.4f, cy - 3.0f);
                g.DrawLine(p, cx + 4.4f, cy - 3.0f, cx - 3.4f, cy + 3.4f);
                g.DrawLine(p, cx, cy + 6.8f, cx + 4.4f, cy + 3.0f);
                g.DrawLine(p, cx + 4.4f, cy + 3.0f, cx - 3.4f, cy - 3.4f);
            }
            else if (kind == "eye")
            {
                g.DrawArc(p, cx - 8.2f, cy - 4.8f, 16.4f, 10.5f, 200, 140);
                g.DrawArc(p, cx - 8.2f, cy - 5.8f, 16.4f, 10.5f, 20, 140);
                g.FillEllipse(sb, cx - 2.3f, cy - 2.3f, 4.6f, 4.6f);
            }
            else if (kind == "moon")
            {
                using (GraphicsPath mp = new GraphicsPath())
                {
                    mp.AddArc(cx - 6.2f, cy - 6.2f, 12.4f, 12.4f, 52f, 240f);
                    mp.AddBezier(
                        cx + 2.32f, cy - 5.75f,
                        cx - 2.45f, cy - 3.60f,
                        cx - 2.15f, cy + 3.35f,
                        cx + 3.82f, cy + 4.88f);
                    mp.CloseFigure();
                    g.FillPath(sb, mp);
                }
            }
            else if (kind == "hdr")
            {
                RectangleF hr = new RectangleF(cx - 13f, cy - 8f, 26f, 16f);
                using (GraphicsPath hp = GdiPool.MakeRoundRectF(hr, 4.5f))
                {
                    g.DrawPath(GdiPool.GetPen(fg, 1.2f), hp);
                }
                g.DrawString("HDR", _fHdrGlyph, sb, hr, _sfCenter);
            }
            else if (kind == "hotspot")
            {
                g.FillEllipse(sb, cx - 1.7f, cy - 1.7f, 3.4f, 3.4f);
                g.DrawArc(p, cx - 4.8f, cy - 4.8f, 9.6f, 9.6f, 140, 260);
                g.DrawArc(p, cx - 8.2f, cy - 8.2f, 16.4f, 16.4f, 140, 260);
            }
        }

        private void DrawRecessedCard(Graphics g, RectangleF r, float radius)
        {
            if (r.Width < 4f || r.Height < 4f) return;
            AuraThemePalette pal = AuraTheme.Current;
            using (GraphicsPath p = GdiPool.MakeRoundRectF(r, radius))
            {
                using (LinearGradientBrush br = new LinearGradientBrush(
                    r,
                    Color.FromArgb(234, pal.GlassCardOpaque.R, pal.GlassCardOpaque.G, pal.GlassCardOpaque.B),
                    Color.FromArgb(232, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    90f))
                {
                    g.FillPath(br, p);
                }
                g.DrawPath(GdiPool.GetPen(ShellDesign.RimSoft, 1f), p);
                if (r.Width > radius * 2f)
                {
                    g.DrawLine(GdiPool.GetPen(Color.FromArgb(28, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f), r.X + radius, r.Y + 1.1f, r.Right - radius, r.Y + 1.1f);
                }
            }
        }

        private void DrawAudioCard(Graphics g, Color violet)
        {
            DrawRecessedCard(g, _audioCardRect, 16f);

            // 1. Clickable Audio Output Device Selector Pill
            AuraThemePalette pal = AuraTheme.Current;
            float pillHov = MotionCurves.Clamp01(_devPillHovSpring.Value);
            Color pillBg = BlendColorQuantized(Color.FromArgb(228, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B), ShellDesign.GlassHover, pillHov);
            Color pillBdr = BlendColorQuantized(ShellDesign.RimSoft, Color.FromArgb(148, violet), pillHov);

            using (GraphicsPath pp = GdiPool.MakeRoundRectF(_devPillRect, 10f))
            {
                g.FillPath(GdiPool.GetBrush(pillBg), pp);
                g.DrawPath(GdiPool.GetPen(pillBdr, 1f), pp);
            }

            // Mini music/audio glyph left
            g.DrawString("♫", _fDeviceBold, GdiPool.GetBrush(ShellDesign.Cyan), new RectangleF(_devPillRect.X + 8f, _devPillRect.Y, 18f, _devPillRect.Height), _sfCenter);

            // Device name center
            string devName = GetActiveOutputName();
            g.DrawString(devName, _fDevice, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(_devPillRect.X + 28f, _devPillRect.Y, Math.Max(40f, _devPillRect.Width - 52f), _devPillRect.Height), _sfLeft);

            // Rotating Cyan chevron right
            float chevCx = _devPillRect.Right - 15f;
            float chevCy = _devPillRect.Y + _devPillRect.Height * 0.5f;
            float chevAngle = 180f * MotionCurves.Clamp01(_drawerSpring.Value);
            GraphicsState cs = g.Save();
            g.TranslateTransform(chevCx, chevCy);
            g.RotateTransform(chevAngle);
            Pen chevPen = GdiPool.GetRoundPen(ShellDesign.Cyan, 1.65f);
            g.DrawLine(chevPen, -3.8f, -1.6f, 0f, 2.2f);
            g.DrawLine(chevPen, 0f, 2.2f, 3.8f, -1.6f);
            g.Restore(cs);

            // 2. Smooth Inline Device Drawer (when expanding/open)
            if (_drawerClipRect.Height > 2f)
            {
                DrawAudioDeviceDrawer(g, violet);
            }

            // 3. Volume Slider Section
            float volLblY = _spkMuteRect.Y - 16f;
            DrawSliderRow(
                g,
                LocalizeMediaVolLabel(),
                _spkVol,
                _spkVolSpring.Value,
                _spkMuted,
                _spkMuteSpring.Value,
                _spkKnobSpring.Value,
                _hovSpkMute,
                false,
                volLblY,
                _spkMuteRect,
                _spkTrackRect,
                violet);

            // 4. Microphone Slider Section
            float micLblY = _micMuteRect.Y - 16f;
            DrawSliderRow(
                g,
                ShellL10n.T("mic"),
                _micVol,
                _micVolSpring.Value,
                _micMuted,
                _micMuteSpring.Value,
                _micKnobSpring.Value,
                _hovMicMute,
                true,
                micLblY,
                _micMuteRect,
                _micTrackRect,
                violet);
        }

        private void DrawAudioDeviceDrawer(Graphics g, Color violet)
        {
            if (_drawerClipRect.Width <= 6f || _drawerClipRect.Height <= 6f) return;

            AuraThemePalette pal = AuraTheme.Current;
            using (GraphicsPath well = GdiPool.MakeRoundRectF(_drawerClipRect, 10f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(196, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B)), well);

                GraphicsState st = g.Save();
                RectangleF innerClip = new RectangleF(_drawerClipRect.X + 1f, _drawerClipRect.Y + 2f, _drawerClipRect.Width - 2f, Math.Max(1f, _drawerClipRect.Height - 4f));
                g.SetClip(well);
                g.IntersectClip(innerClip);

                for (int i = 0; i < _drawerRows.Count; i++)
                {
                    DeviceRowHit item = _drawerRows[i];
                    if (item.Rect.Bottom < innerClip.Top - 2f || item.Rect.Top > innerClip.Bottom + 2f)
                        continue;

                    if (item.IsHeader)
                    {
                        g.DrawString(item.HeaderText, _fSection, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(item.Rect.X + 8f, item.Rect.Y + 1f, item.Rect.Width - 16f, item.Rect.Height), _sfLeft);
                    }
                    else if (item.Device != null)
                    {
                        DrawDeviceListRow(g, item.Rect, item.Device, i == _hovDrawerRow, violet);
                    }
                }

                // Thin Primary->Secondary scrollbar when content overflows
                float maxScroll = Math.Max(0f, _drawerContentH - _drawerClipRect.Height);
                if (maxScroll > 1f && _drawerClipRect.Height > 20f)
                {
                    DrawScrollbar(g, _drawerClipRect, _drawerContentH, _drawerScrollSpring.Value, violet);
                }

                g.Restore(st);

                // Draw crisp outer well border on top so scrolled rows never break the rounded rim
                g.DrawPath(GdiPool.GetPen(Color.FromArgb(34, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f), well);
            }
        }

        private void DrawDeviceListRow(Graphics g, RectangleF r, AudioDeviceInfo dev, bool isHov, Color violet)
        {
            if (r.Width < 12f || r.Height < 10f) return;

            AuraThemePalette pal = AuraTheme.Current;
            RectangleF pillR = new RectangleF(r.X + 3f, r.Y, Math.Max(8f, r.Width - 6f), r.Height);
            using (GraphicsPath rp = GdiPool.MakeRoundRectF(pillR, 8f))
            {
                if (dev.IsDefault)
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(225, pal.GlassCardOpaque.R, pal.GlassCardOpaque.G, pal.GlassCardOpaque.B)), rp);
                    using (LinearGradientBrush gb = new LinearGradientBrush(pillR, Color.FromArgb(isHov ? 88 : 68, violet), Color.FromArgb(isHov ? 76 : 56, ShellDesign.Cyan), 0f))
                    {
                        g.FillPath(gb, rp);
                    }
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(148, violet), 1f), rp);
                }
                else if (isHov)
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassHover), rp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(62, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f), rp);
                }
                else
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(140, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B)), rp);
                }
            }

            // Active status dot / icon left
            float cx = pillR.X + 13f;
            float cy = pillR.Y + pillR.Height * 0.5f;
            if (dev.IsDefault)
            {
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(65, ShellDesign.Cyan)), cx - 5f, cy - 5f, 10f, 10f);
                g.FillEllipse(GdiPool.GetBrush(ShellDesign.Cyan), cx - 2.8f, cy - 2.8f, 5.6f, 5.6f);
            }
            else if (dev.IsCapture)
            {
                Pen mp = GdiPool.GetRoundPen(ShellDesign.TextMuted, 1.3f);
                g.DrawRectangle(mp, cx - 2f, cy - 4.5f, 4f, 5.5f);
                g.DrawArc(mp, cx - 3.8f, cy - 2f, 7.6f, 5.5f, 0, 180);
                g.DrawLine(mp, cx, cy + 3.5f, cx, cy + 5.2f);
            }
            else
            {
                g.DrawEllipse(GdiPool.GetPen(Color.FromArgb(110, pal.TextMuted.R, pal.TextMuted.G, pal.TextMuted.B), 1.25f), cx - 2.8f, cy - 2.8f, 5.6f, 5.6f);
            }

            string tag = dev.IsDefault ? ShellL10n.T("active") : (dev.IsCapture ? "MIC" : "OUT");
            float tagW = dev.IsDefault ? 56f : 32f;
            Color nameCol = dev.IsDefault ? Color.White : (isHov ? ShellDesign.TextPrimary : pal.TextSecondary);
            g.DrawString(dev.Name ?? "Audio", dev.IsDefault ? _fDeviceBold : _fDevice, GdiPool.GetBrush(nameCol),
                new RectangleF(pillR.X + 24f, pillR.Y, Math.Max(30f, pillR.Width - 28f - tagW), pillR.Height), _sfLeft);

            Color tagCol = dev.IsDefault ? ShellDesign.Cyan : ShellDesign.TextDim;
            g.DrawString(tag, _fSection, GdiPool.GetBrush(tagCol),
                new RectangleF(pillR.Right - tagW - 6f, pillR.Y, tagW, pillR.Height), _sfRight);
        }

        private void DrawScrollbar(Graphics g, RectangleF clip, float contentH, float scrollY, Color violet)
        {
            float ratio = clip.Height / Math.Max(1f, contentH);
            float thumbH = Math.Max(22f, clip.Height * ratio);
            float maxScroll = Math.Max(1f, contentH - clip.Height);
            float frac = MotionCurves.Clamp01(scrollY / maxScroll);
            float thumbY = clip.Y + 3f + frac * (clip.Height - 6f - thumbH);
            RectangleF tr = new RectangleF(clip.Right - 5f, thumbY, 3.2f, thumbH);
            using (GraphicsPath tp = GdiPool.MakeRoundRectF(tr, 1.6f))
            using (LinearGradientBrush tb = new LinearGradientBrush(tr, violet, ShellDesign.Cyan, 90f))
            {
                g.FillPath(tb, tp);
            }
        }

        private void DrawSliderRow(
            Graphics g,
            string label,
            int targetPct,
            float springPct,
            bool isMuted,
            float muteAnim,
            float knobHov,
            bool muteHover,
            bool isMic,
            float lblY,
            RectangleF muteRect,
            RectangleF trackRect,
            Color violet)
        {
            // Label left + tabular % right
            g.DrawString(label, _fSliderLbl, GdiPool.GetBrush(ShellDesign.TextMuted),
                new RectangleF(muteRect.X, lblY, trackRect.Right - muteRect.X - 44f, 16f), _sfLeft);
            Color pctCol = isMuted ? ShellDesign.DangerText : ShellDesign.TextPrimary;
            g.DrawString(targetPct + "%", _fTabNum, GdiPool.GetBrush(pctCol),
                new RectangleF(trackRect.Right - 44f, lblY, 44f, 16f), _sfRight);

            // Mute icon button
            DrawMuteIcon(g, muteRect, isMic, MotionCurves.Clamp01(muteAnim), muteHover);

            // 8px pill track
            float pad = 7f;
            float trackH = 8f;
            float cy = trackRect.Y + trackRect.Height * 0.5f;
            RectangleF tr = new RectangleF(trackRect.X + pad, cy - trackH * 0.5f, Math.Max(10f, trackRect.Width - pad * 2f), trackH);

            float frac = MotionCurves.Clamp01(springPct / 100f);
            float fillW = tr.Width * frac;

            AuraThemePalette pal = AuraTheme.Current;
            using (GraphicsPath tp = GdiPool.MakeRoundRectF(tr, trackH * 0.5f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(200, pal.GlassHoverOpaque.R, pal.GlassHoverOpaque.G, pal.GlassHoverOpaque.B)), tp);

                if (fillW > 1f)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(tp);
                    if (isMuted)
                    {
                        g.FillRectangle(GdiPool.GetBrush(Color.FromArgb(185, ShellDesign.Danger)), tr.X, tr.Y, fillW, tr.Height);
                    }
                    else
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(tr, violet, ShellDesign.Cyan, 0f))
                        {
                            g.FillRectangle(gb, tr.X, tr.Y, fillW, tr.Height);
                        }
                    }
                    g.Restore(st);
                }

                g.DrawPath(GdiPool.GetPen(Color.FromArgb(34, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f), tp);
            }

            // Crisp 14px white knob (expands to 15.6px on hover/drag) with 2px Violet ring
            float knobDia = 14f + 1.8f * MotionCurves.Clamp01(knobHov);
            float kx = tr.X + fillW;
            float kr = knobDia * 0.5f;

            // Soft knob halo & shadow
            if (knobHov > 0.05f)
            {
                int ha = Math.Max(8, (int)(52 * knobHov));
                Color haloC = isMuted ? ShellDesign.Danger : violet;
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(ha, haloC)), kx - kr - 3f, cy - kr - 3f, knobDia + 6f, knobDia + 6f);
            }
            g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(88, 0, 0, 0)), kx - kr, cy - kr + 1.4f, knobDia, knobDia);
            g.FillEllipse(GdiPool.GetBrush(Color.White), kx - kr, cy - kr, knobDia, knobDia);
            g.DrawEllipse(GdiPool.GetPen(isMuted ? ShellDesign.Danger : violet, 2f), kx - kr, cy - kr, knobDia, knobDia);
        }

        private void DrawMuteIcon(Graphics g, RectangleF r, bool isMic, float muteAnim, bool isHov)
        {
            if (isHov)
            {
                Color rb = AuraTheme.Current.RimBase;
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(44, rb.R, rb.G, rb.B)), r.X + 1f, r.Y + 1f, r.Width - 2f, r.Height - 2f);
            }

            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;
            Color icoCol = BlendColorQuantized(ShellDesign.TextPrimary, ShellDesign.Danger, muteAnim);

            if (isMic)
            {
                Pen mp = GdiPool.GetRoundPen(icoCol, 1.55f);
                g.DrawRectangle(mp, cx - 2.4f, cy - 6.4f, 4.8f, 7.2f);
                g.DrawArc(mp, cx - 4.8f, cy - 3.0f, 9.6f, 7.2f, 0, 180);
                g.DrawLine(mp, cx, cy + 4.2f, cx, cy + 6.8f);
                g.DrawLine(mp, cx - 2.6f, cy + 6.8f, cx + 2.6f, cy + 6.8f);
            }
            else
            {
                PointF[] spk = new PointF[]
                {
                    new PointF(cx - 7.0f, cy - 2.4f),
                    new PointF(cx - 3.4f, cy - 2.4f),
                    new PointF(cx + 0.6f, cy - 6.0f),
                    new PointF(cx + 0.6f, cy + 6.0f),
                    new PointF(cx - 3.4f, cy + 2.4f),
                    new PointF(cx - 7.0f, cy + 2.4f)
                };
                g.FillPolygon(GdiPool.GetBrush(icoCol), spk);

                float waveA = Math.Max(0f, 1f - muteAnim * 1.45f);
                if (waveA > 0.03f)
                {
                    int wa = (int)Math.Round((225f * waveA) / 10f) * 10;
                    Pen wp = GdiPool.GetRoundPen(Color.FromArgb(Math.Max(10, Math.Min(230, wa)), ShellDesign.Cyan), 1.45f);
                    float s1 = 1f - muteAnim * 0.25f;
                    g.DrawArc(wp, cx + 0.5f, cy - 3.8f * s1, 4.8f * s1, 7.6f * s1, -55, 110);
                    g.DrawArc(wp, cx + 1.8f, cy - 6.4f * s1, 7.4f * s1, 12.8f * s1, -55, 110);
                }
            }

            if (muteAnim > 0.02f)
            {
                float x1 = cx - 7.2f;
                float y1 = cy - 7.2f;
                float x2 = x1 + 14.4f * muteAnim;
                float y2 = y1 + 14.4f * muteAnim;
                g.DrawLine(GdiPool.GetRoundPen(ShellDesign.GlassCardOpaque, 3.2f), x1, y1, x2, y2);
                g.DrawLine(GdiPool.GetRoundPen(ShellDesign.Danger, 1.8f), x1, y1, x2, y2);
            }
        }

        private void DrawTelemetryStrip(Graphics g)
        {
            string leftTxt = "CPU " + _cpuPct + "% · RAM " + _ramPct + "%";
            string bat = GetEffectiveBatteryText();
            string rightTxt = string.IsNullOrEmpty(_netTxt) ? bat : (_netTxt + " · " + bat);

            g.DrawString(leftTxt, _fTele, GdiPool.GetBrush(ShellDesign.TextMuted),
                new RectangleF(_teleRect.X, _teleRect.Y, _teleRect.Width * 0.52f, _teleRect.Height), _sfLeft);
            g.DrawString(rightTxt, _fTele, GdiPool.GetBrush(ShellDesign.Cyan),
                new RectangleF(_teleRect.X + _teleRect.Width * 0.44f, _teleRect.Y, _teleRect.Width * 0.56f, _teleRect.Height), _sfRight);
        }

        private void DrawPowerDocklet(Graphics g, Color violet)
        {
            string[] labels = new string[]
            {
                ShellL10n.T("lock"),
                ShellL10n.T("sleep"),
                ShellL10n.T("settingsShort"),
                ShellL10n.T("powerShort")
            };

            for (int i = 0; i < 4; i++)
            {
                bool isDanger = (i == 3);
                float hov = MotionCurves.Clamp01(_pwrHovSprings[i].Value);
                float inset = (_downPwrBtn == i) ? 1.0f : 0f;
                RectangleF r = new RectangleF(_pwrBtnRects[i].X + inset, _pwrBtnRects[i].Y + inset, _pwrBtnRects[i].Width - inset * 2f, _pwrBtnRects[i].Height - inset * 2f);

                using (GraphicsPath bp = GdiPool.MakeRoundRectF(r, 11f))
                {
                    if (isDanger)
                    {
                        // Crimson-tinted Power button (#F43F5E @ 22% fill & border, brightens smoothly on hover/open)
                        g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), bp);
                        int fillA = (int)Math.Round(56f + 38f * hov);
                        int bdrA = (int)Math.Round(96f + 95f * hov);
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(fillA, ShellDesign.Danger)), bp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(bdrA, ShellDesign.Danger), 1f), bp);
                    }
                    else
                    {
                        Color fill = BlendColorQuantized(ShellDesign.GlassCard, ShellDesign.GlassHover, hov);
                        Color bdr = BlendColorQuantized(ShellDesign.RimSoft, Color.FromArgb(148, violet), hov);
                        g.FillPath(GdiPool.GetBrush(fill), bp);
                        g.DrawPath(GdiPool.GetPen(bdr, 1f), bp);
                    }
                }

                Color fg = isDanger
                    ? (hov > 0.5f ? Color.White : ShellDesign.DangerText)
                    : (hov > 0.4f ? Color.White : ShellDesign.TextPrimary);
                g.DrawString(labels[i], _fDockBtn, GdiPool.GetBrush(fg), r, _sfCenter);
            }

            // Inline Power Action Strip (Sleep / Restart / Shutdown with 2-click safety arming)
            if (_pwrSubClipRect.Height > 2f)
            {
                GraphicsState st = g.Save();
                g.SetClip(_pwrSubClipRect);

                string[] subLbls = new string[]
                {
                    ShellL10n.T("sleep"),
                    (_armedPowerAction == 1) ? (ShellL10n.T("restart") + "?") : ShellL10n.T("restart"),
                    (_armedPowerAction == 2) ? (ShellL10n.T("shutdown") + "?") : ShellL10n.T("shutdown")
                };

                for (int i = 0; i < 3; i++)
                {
                    RectangleF sr = _pwrSubRects[i];
                    bool isHov = (_hovPwrSub == i);
                    bool isArmed = (_armedPowerAction == i);
                    bool isShut = (i == 2);

                    using (GraphicsPath sp = GdiPool.MakeRoundRectF(sr, 10f))
                    {
                        if (isArmed)
                        {
                            Color armCol = isShut ? ShellDesign.Danger : violet;
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(205, armCol)), sp);
                            g.DrawPath(GdiPool.GetPen(Color.White, 1.1f), sp);
                        }
                        else if (isShut)
                        {
                            g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), sp);
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(isHov ? 88 : 52, ShellDesign.Danger)), sp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(isHov ? 185 : 105, ShellDesign.Danger), 1f), sp);
                        }
                        else
                        {
                            g.FillPath(GdiPool.GetBrush(isHov ? ShellDesign.GlassHover : ShellDesign.GlassCard), sp);
                            g.DrawPath(GdiPool.GetPen(isHov ? Color.FromArgb(145, violet) : ShellDesign.RimSoft, 1f), sp);
                        }
                    }

                    Color fg = isArmed ? Color.White : (isShut ? ShellDesign.DangerText : (isHov ? Color.White : ShellDesign.TextPrimary));
                    g.DrawString(subLbls[i], _fDockBtn, GdiPool.GetBrush(fg), sr, _sfCenter);
                }

                g.Restore(st);
            }
        }

        // =========================================================================
        // MODE B: AUDIO & MEDIA HUB RENDERING (384 x 380)
        // =========================================================================

        private string GetActiveOutputBadgeText()
        {
            string full = GetActiveOutputName();
            if (full.Length <= 18) return full;
            int paren = full.IndexOf(" (", StringComparison.Ordinal);
            if (paren > 0)
            {
                string prefix = full.Substring(0, paren).Trim();
                int close = full.IndexOf(')', paren + 2);
                string inside = (close > paren + 2) ? full.Substring(paren + 2, close - paren - 2).Trim() : "";
                if (!string.IsNullOrEmpty(inside) && inside.Length <= 20 &&
                    (prefix.Equals("Speakers", StringComparison.OrdinalIgnoreCase) ||
                     prefix.Equals("Headphones", StringComparison.OrdinalIgnoreCase) ||
                     prefix.Equals("Динамики", StringComparison.OrdinalIgnoreCase) ||
                     prefix.Equals("Динаміки", StringComparison.OrdinalIgnoreCase)))
                {
                    return inside;
                }
                if (prefix.Length >= 4) return prefix;
            }
            return full;
        }

        private void DrawVolumeMixerBody(Graphics g, Color violet)
        {
            string outBadge = GetActiveOutputBadgeText();
            DrawHeader(g, LocalizeMixerTitle(), outBadge, true, violet);

            // 1. Inline Scrollable Audio Output & Input Switcher Card
            DrawRecessedCard(g, _mixerCardRect, 15f);
            DrawMixerDeviceList(g, violet);

            // 2. Master Volume + Microphone Sliders Card
            DrawRecessedCard(g, _mixerSlidersCardRect, 15f);
            DrawSliderRow(
                g,
                LocalizeMediaVolLabel(),
                _spkVol,
                _spkVolSpring.Value,
                _spkMuted,
                _spkMuteSpring.Value,
                _spkKnobSpring.Value,
                _hovSpkMute,
                false,
                _spkMuteRect.Y - 15f,
                _spkMuteRect,
                _spkTrackRect,
                violet);

            DrawSliderRow(
                g,
                ShellL10n.T("mic"),
                _micVol,
                _micVolSpring.Value,
                _micMuted,
                _micMuteSpring.Value,
                _micKnobSpring.Value,
                _hovMicMute,
                true,
                _micMuteRect.Y - 15f,
                _micMuteRect,
                _micTrackRect,
                violet);

            // 3. Compact Now Playing Card + Animated 4-bar Equalizer + Sound Settings
            DrawNowPlayingCard(g, violet);
        }

        private void DrawMixerDeviceList(Graphics g, Color violet)
        {
            GraphicsState st = g.Save();
            g.SetClip(_mixerListClipRect);

            if (_mixerRows.Count == 0)
            {
                g.DrawString("Speakers", _fDevice, GdiPool.GetBrush(ShellDesign.TextMuted), _mixerListClipRect, _sfCenter);
            }
            else
            {
                for (int i = 0; i < _mixerRows.Count; i++)
                {
                    DeviceRowHit item = _mixerRows[i];
                    if (item.Rect.Bottom < _mixerListClipRect.Top - 2f || item.Rect.Top > _mixerListClipRect.Bottom + 2f)
                        continue;
                    if (item.Device != null)
                    {
                        DrawDeviceListRow(g, item.Rect, item.Device, i == _hovMixerRow, violet);
                    }
                }
            }

            float maxScroll = Math.Max(0f, _mixerContentH - _mixerListClipRect.Height);
            if (maxScroll > 1f)
            {
                DrawScrollbar(g, _mixerListClipRect, _mixerContentH, _mixerScrollSpring.Value, violet);
            }

            g.Restore(st);
        }

        private void DrawNowPlayingCard(Graphics g, Color violet)
        {
            DrawRecessedCard(g, _npCardRect, 15f);

            // Subtle ambient top wash inside Now Playing card
            using (GraphicsPath npPath = GdiPool.MakeRoundRectF(_npCardRect, 15f))
            {
                GraphicsState st = g.Save();
                g.SetClip(npPath);
                RectangleF washR = new RectangleF(_npCardRect.X, _npCardRect.Y, _npCardRect.Width, 38f);
                using (LinearGradientBrush wash = new LinearGradientBrush(washR, Color.FromArgb(30, violet), Color.FromArgb(0, ShellDesign.Cyan), 90f))
                {
                    g.FillRectangle(wash, washR);
                }
                g.Restore(st);
            }

            // Animated 4-bar Primary -> Secondary Equalizer box
            AuraThemePalette pal = AuraTheme.Current;
            RectangleF eqBox = new RectangleF(_npCardRect.X + 12f, _npCardRect.Y + 9f, 28f, 28f);
            using (GraphicsPath ep = GdiPool.MakeRoundRectF(eqBox, 8f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(228, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B)), ep);
                g.DrawPath(GdiPool.GetPen(_isPlaying ? Color.FromArgb(128, violet) : ShellDesign.RimSoft, 1f), ep);
            }

            float barW = 3.2f;
            float barGap = 2.6f;
            float totalEqW = barW * 4f + barGap * 3f;
            float eqStartX = eqBox.X + (eqBox.Width - totalEqW) * 0.5f;
            float eqMaxH = 16f;
            float eqBaseY = eqBox.Bottom - 6f;

            for (int i = 0; i < 4; i++)
            {
                float h = Math.Max(3f, eqMaxH * MotionCurves.Clamp01(_eqBars[i]));
                RectangleF br = new RectangleF(eqStartX + i * (barW + barGap), eqBaseY - h, barW, h);
                using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 1.5f))
                using (LinearGradientBrush gb = new LinearGradientBrush(
                    new RectangleF(br.X, eqBaseY - eqMaxH, barW, eqMaxH),
                    ShellDesign.Cyan,
                    violet,
                    90f))
                {
                    g.FillPath(gb, bp);
                }
            }

            // Track title + Play/Pause status
            string dispTrack = string.IsNullOrEmpty(_track) ? ShellL10n.T("idle") : _track;
            string dispStatus = _isPlaying ? ShellL10n.T("playing") : ShellL10n.T("paused");
            float textX = eqBox.Right + 10f;
            float textW = Math.Max(60f, _npCardRect.Right - textX - 12f);

            g.DrawString(dispTrack, _fTrack, GdiPool.GetBrush(ShellDesign.TextPrimary),
                new RectangleF(textX, _npCardRect.Y + 8f, textW, 17f), _sfLeft);
            g.DrawString(dispStatus, _fTrackSub, GdiPool.GetBrush(_isPlaying ? ShellDesign.Cyan : ShellDesign.TextMuted),
                new RectangleF(textX, _npCardRect.Y + 24f, textW, 14f), _sfLeft);

            // Transport buttons (Prev, Play/Pause, Next) + Sound Settings button
            for (int i = 0; i < 4; i++)
            {
                float hov = MotionCurves.Clamp01(_mediaHovSprings[i].Value);
                float inset = (_downMediaBtn == i) ? 0.9f : 0f;
                RectangleF r = new RectangleF(_mediaBtnRects[i].X + inset, _mediaBtnRects[i].Y + inset, _mediaBtnRects[i].Width - inset * 2f, _mediaBtnRects[i].Height - inset * 2f);
                bool isPlayPrimary = (i == 1);

                using (GraphicsPath bp = GdiPool.MakeRoundRectF(r, 9f))
                {
                    if (isPlayPrimary)
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(
                            r,
                            Color.FromArgb(_isPlaying ? 235 : (int)(135 + 80 * hov), violet),
                            Color.FromArgb(_isPlaying ? 235 : (int)(115 + 80 * hov), ShellDesign.Cyan),
                            0f))
                        {
                            g.FillPath(gb, bp);
                        }
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(145, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f), bp);
                    }
                    else
                    {
                        Color fill = BlendColorQuantized(Color.FromArgb(220, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B), ShellDesign.GlassHover, hov);
                        Color bdr = BlendColorQuantized(ShellDesign.RimSoft, Color.FromArgb(148, violet), hov);
                        g.FillPath(GdiPool.GetBrush(fill), bp);
                        g.DrawPath(GdiPool.GetPen(bdr, 1f), bp);
                    }
                }

                if (i < 3)
                {
                    DrawMediaGlyph(g, r, i, _isPlaying, isPlayPrimary ? Color.White : (hov > 0.4f ? Color.White : ShellDesign.TextPrimary));
                }
                else
                {
                    g.DrawString(ShellL10n.T("soundSettings"), _fDockBtn,
                        GdiPool.GetBrush(hov > 0.4f ? Color.White : ShellDesign.TextPrimary), r, _sfCenter);
                }
            }
        }

        private void DrawMediaGlyph(Graphics g, RectangleF r, int idx, bool isPlaying, Color fg)
        {
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;
            SolidBrush sb = GdiPool.GetBrush(fg);

            if (idx == 0) // Prev
            {
                g.FillRectangle(sb, cx - 5.2f, cy - 4.4f, 1.8f, 8.8f);
                PointF[] tri = new PointF[]
                {
                    new PointF(cx - 2.6f, cy),
                    new PointF(cx + 4.4f, cy - 4.4f),
                    new PointF(cx + 4.4f, cy + 4.4f)
                };
                g.FillPolygon(sb, tri);
            }
            else if (idx == 1) // Play / Pause
            {
                if (isPlaying)
                {
                    g.FillRectangle(sb, cx - 4.0f, cy - 4.8f, 2.8f, 9.6f);
                    g.FillRectangle(sb, cx + 1.2f, cy - 4.8f, 2.8f, 9.6f);
                }
                else
                {
                    PointF[] tri = new PointF[]
                    {
                        new PointF(cx - 3.6f, cy - 5.2f),
                        new PointF(cx + 5.2f, cy),
                        new PointF(cx - 3.6f, cy + 5.2f)
                    };
                    g.FillPolygon(sb, tri);
                }
            }
            else if (idx == 2) // Next
            {
                PointF[] tri = new PointF[]
                {
                    new PointF(cx - 4.4f, cy - 4.4f),
                    new PointF(cx + 2.6f, cy),
                    new PointF(cx - 4.4f, cy + 4.4f)
                };
                g.FillPolygon(sb, tri);
                g.FillRectangle(sb, cx + 3.4f, cy - 4.4f, 1.8f, 8.8f);
            }
        }

        // =========================================================================
        // CLEANUP (ZERO GDI / TIMER / FONT LEAKS)
        // =========================================================================

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopClock();
                StopVolSync();
                if (_volSyncTimer != null)
                {
                    try { _volSyncTimer.Dispose(); } catch { }
                    _volSyncTimer = null;
                }
                ReleaseCachedHBitmap();
                if (_shellCacheBmp != null)
                {
                    try { _shellCacheBmp.Dispose(); } catch { }
                    _shellCacheBmp = null;
                }
                if (_layerBmp != null)
                {
                    try { _layerBmp.Dispose(); } catch { }
                    _layerBmp = null;
                }
                _fTitle.Dispose();
                _fBadge.Dispose();
                _fTileTitle.Dispose();
                _fTileSub.Dispose();
                _fHdrGlyph.Dispose();
                _fDevice.Dispose();
                _fDeviceBold.Dispose();
                _fSection.Dispose();
                _fSliderLbl.Dispose();
                _fTabNum.Dispose();
                _fTele.Dispose();
                _fDockBtn.Dispose();
                _fTrack.Dispose();
                _fTrackSub.Dispose();
                _sfLeft.Dispose();
                _sfRight.Dispose();
                _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
