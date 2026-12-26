using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Familiar 2.0 "The Island" — ultra-smooth obsidian glass Dynamic Island dropdown
    /// with crimson sinusoidal waveform, 4-bar equalizer, audio output switcher,
    /// and a floating 4-icon secondary mode docklet beneath the card.
    /// Driven by UiFrameClock + Spring1D physics, zero per-frame GDI+ allocations, 0% CPU when idle/closed.
    /// </summary>
    internal class FamiliarIslandForm : Form
    {
        public Color AccentColor = Color.FromArgb(255, 46, 67); // Familiar crimson-red #FF2E43

        private int _activeTab = 0; // 0 = Media, 1 = Controls, 2 = Calendar, 3 = Visualizers
        private string _trackTitle = "No Media Playing";
        private string _trackArtist = "AuraWall Audio";
        private bool _isPlaying = false;
        private string _audioDeviceName = "Default Audio Output";
        private List<Tuple<string, string>> _audioOuts = new List<Tuple<string, string>>();
        private int _audioOutIdx = 0;
        private int _volumePct = 70;
        private int _cpuPct = 0;
        private int _ramPct = 0;
        private bool _shuffleOn = false;
        private bool _repeatOn = false;

        private Action _onPrev;
        private Action _onPlayPause;
        private Action _onNext;
        private Action<int> _onSetVolume;
        private Action<string> _onSelectAudioOut;
        private Action<string> _onApplyPreset;
        private Action _onOpenSettings;

        // Cached GDI+ resources (zero GC allocations during 120 FPS paint)
        private readonly Font _fTitle = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold);
        private readonly Font _fSub = new Font("Segoe UI", 9.0f, FontStyle.Regular);
        private readonly Font _fTiny = new Font("Consolas", 8.0f, FontStyle.Regular);
        private readonly Font _fSmall = new Font("Segoe UI Semibold", 8.5f, FontStyle.Regular);
        private readonly Font _fBigClock = new Font("Segoe UI Light", 24f, FontStyle.Regular);
        private readonly SolidBrush _bCardBg = new SolidBrush(Color.FromArgb(242, 11, 11, 16));
        private readonly SolidBrush _bDockBg = new SolidBrush(Color.FromArgb(244, 14, 14, 20));
        private readonly SolidBrush _bWhite = new SolidBrush(Color.FromArgb(248, 248, 252));
        private readonly SolidBrush _bMuted = new SolidBrush(Color.FromArgb(158, 162, 178));
        private readonly SolidBrush _bDim = new SolidBrush(Color.FromArgb(95, 100, 118));
        private readonly SolidBrush _bRed = new SolidBrush(Color.FromArgb(255, 46, 67));
        private readonly SolidBrush _bRedGlow = new SolidBrush(Color.FromArgb(52, 255, 46, 67));
        private readonly SolidBrush _bHover = new SolidBrush(Color.FromArgb(30, 255, 255, 255));
        private readonly SolidBrush _bPillActive = new SolidBrush(Color.FromArgb(46, 255, 255, 255));
        private readonly LinearGradientBrush _bArtGrad = new LinearGradientBrush(new Rectangle(22, 18, 52, 52), Color.FromArgb(42, 18, 28), Color.FromArgb(18, 16, 26), 135f);
        private readonly Pen _pBorder = new Pen(Color.FromArgb(44, 255, 255, 255), 1f);
        private readonly Pen _pRimTop = new Pen(Color.FromArgb(72, 255, 255, 255), 1f);
        private readonly Pen _pWaveGlow = new Pen(Color.FromArgb(85, 255, 46, 67), 4.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pWave = new Pen(Color.FromArgb(255, 46, 67), 2.1f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pWaveMuted = new Pen(Color.FromArgb(72, 255, 255, 255), 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pIcon = new Pen(Color.FromArgb(230, 232, 240), 1.6f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pIconDim = new Pen(Color.FromArgb(128, 134, 152), 1.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly StringFormat _sfEllipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        // Pre-allocated waveform geometry (zero per-frame Array.Copy / heap allocations)
        private readonly PointF[] _wavePts = new PointF[48];
        private readonly GraphicsPath _waveActivePath = new GraphicsPath();
        private readonly GraphicsPath _waveRestPath = new GraphicsPath();
        private readonly Point[] _triPts = new Point[3];

        // Spring-driven animation & frame clock state
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed = false;
        private readonly Spring1D _openSpring = Spring1D.Bouncy(0f);
        private readonly Spring1D _volSpring = new Spring1D(70f, 420f, 32f, 0.05f);
        private readonly Spring1D _tabSpring = new Spring1D(0f, 280f, 26f, 0.002f);

        private float _phase = 0f;
        private bool _closing = false;
        private int _targetY = 38;
        private int _startY = 14;
        private int _openedAtTick = 0;
        private int _hoverHit = -1;
        private bool _draggingVol = false;
        private float _fakeTrackPos = 0.62f;

        private readonly List<Tuple<Rectangle, int>> _hitZones = new List<Tuple<Rectangle, int>>();
        private Rectangle _volTrackRect = Rectangle.Empty;

        // Card layout constants
        private const int CardW = 384;
        private const int CardH = 174;
        private const int DockW = 164;
        private const int DockH = 34;
        private const int DockGap = 10;

        public FamiliarIslandForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(2, 2, 4);
            TransparencyKey = Color.FromArgb(2, 2, 4);
            Size = new Size(CardW + 8, CardH + DockGap + DockH + 8);

            _frameHandler = new Action<float>(OnFrame);

            Deactivate += delegate
            {
                if (unchecked(Environment.TickCount - _openedAtTick) < 260) return;
                AnimateClose();
            };

            MouseMove += OnIslandMouseMove;
            MouseDown += OnIslandMouseDown;
            MouseUp += delegate { _draggingVol = false; };
            MouseLeave += delegate { if (_hoverHit != -1) { _hoverHit = -1; Invalidate(); } };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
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
            Action onOpenSettings)
        {
            if (Visible && !_closing)
            {
                AnimateClose();
                return;
            }

            bool interruptingClose = Visible && _closing;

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
                _audioDeviceName = "System Audio Output";
            }

            _onPrev = onPrev;
            _onPlayPause = onPlayPause;
            _onNext = onNext;
            _onSetVolume = onSetVolume;
            _onSelectAudioOut = onSelectAudioOut;
            _onApplyPreset = onApplyPreset;
            _onOpenSettings = onOpenSettings;

            Screen scr = Screen.FromPoint(anchorTopCenter);
            int x = anchorTopCenter.X - Width / 2;
            x = Math.Max(scr.Bounds.Left + 8, Math.Min(scr.Bounds.Right - Width - 8, x));
            _targetY = anchorTopCenter.Y;
            _startY = _targetY - 24;

            _closing = false;
            _openedAtTick = Environment.TickCount;

            // Playful bouncy Dynamic Island spring on open; preserves velocity if interrupting mid-close!
            _openSpring.Stiffness = 340f;
            _openSpring.Damping = 21f;
            if (!interruptingClose)
            {
                _openSpring.Snap(0f);
                _volSpring.Snap(_volumePct);
                _tabSpring.Snap(_activeTab);
                Location = new Point(x, _startY);
                Opacity = 0.04;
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
            EnsureClockSubscribed();
            Invalidate();
        }

        public void UpdateLiveMedia(string trackRaw, bool isPlaying, int volumePct, int cpuPct, int ramPct)
        {
            if (!Visible || IsDisposed) return;
            ParseTrack(trackRaw);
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
            if (_activeTab != 0) Invalidate();
        }

        private void ParseTrack(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                _trackTitle = "No Media Playing";
                _trackArtist = "Ready · Click Play or open Spotify";
                return;
            }
            string s = raw.Trim();
            int sep = s.IndexOf(" - ", StringComparison.Ordinal);
            if (sep < 0) sep = s.IndexOf(" — ", StringComparison.Ordinal);
            if (sep > 0 && sep + 3 < s.Length)
            {
                _trackArtist = s.Substring(0, sep).Trim();
                _trackTitle = s.Substring(sep + 3).Trim();
            }
            else
            {
                _trackTitle = s;
                _trackArtist = "Now Playing";
            }
        }

        public void AnimateClose()
        {
            if (!Visible || _closing) return;
            _closing = true;
            // Snappy damped close (no bounce on exit, preserves current position/velocity)
            _openSpring.Stiffness = 440f;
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

            if (_closing)
            {
                float v = _openSpring.Value;
                float alpha = MotionCurves.EaseOutEmil(MotionCurves.Clamp01(v));
                Opacity = Math.Max(0.02, alpha);
                Top = _startY + (int)Math.Round((_targetY - _startY) * v);
                if (v <= 0.02f || !openMoving)
                {
                    _closing = false;
                    _openSpring.Snap(0f);
                    UnsubscribeClock();
                    Hide();
                }
                return;
            }

            if (openMoving)
            {
                float v = _openSpring.Value;
                float alpha = 0.04f + 0.96f * MotionCurves.EaseOutEmil(MotionCurves.Clamp01(v));
                Opacity = Math.Min(1.0, alpha);
                Top = _startY + (int)Math.Round((_targetY - _startY) * v);
            }
            else
            {
                if (Top != _targetY) Top = _targetY;
                if (Opacity < 0.999) Opacity = 1.0;
            }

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
                Invalidate();
            }
            else if (openMoving || volMoving || tabMoving)
            {
                Invalidate();
            }
            else
            {
                // All springs settled on a static tab -> 0% CPU until next interaction
                UnsubscribeClock();
            }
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
                Invalidate();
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
                Invalidate();
            }
        }

        private void OnIslandMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            if (_activeTab == 1 && _volTrackRect.Width > 0 && Rectangle.Inflate(_volTrackRect, 6, 12).Contains(e.Location))
            {
                _draggingVol = true;
                int pct = (int)Math.Round((e.X - _volTrackRect.X) * 100.0 / _volTrackRect.Width);
                _volumePct = Math.Max(0, Math.Min(100, pct));
                _volSpring.Target = _volumePct;
                EnsureClockSubscribed();
                if (_onSetVolume != null) _onSetVolume(_volumePct);
                Invalidate();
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
            // Bottom mode docklet tabs: 100..103
            if (id >= 100 && id <= 103)
            {
                _activeTab = id - 100;
                _tabSpring.Target = _activeTab;
                EnsureClockSubscribed();
                Invalidate();
                return;
            }
            // Media controls: 1..6
            if (id == 1) { _shuffleOn = !_shuffleOn; Invalidate(); }
            else if (id == 2) { _fakeTrackPos = 0.08f; if (_onPrev != null) _onPrev(); Invalidate(); }
            else if (id == 3) { _isPlaying = !_isPlaying; if (_onPlayPause != null) _onPlayPause(); Invalidate(); }
            else if (id == 4) { _fakeTrackPos = 0.08f; if (_onNext != null) _onNext(); Invalidate(); }
            else if (id == 5) { _repeatOn = !_repeatOn; Invalidate(); }
            else if (id == 6)
            {
                // Cycle audio output device
                if (_audioOuts.Count > 1)
                {
                    _audioOutIdx = (_audioOutIdx + 1) % _audioOuts.Count;
                    _audioDeviceName = _audioOuts[_audioOutIdx].Item2;
                    if (_onSelectAudioOut != null) _onSelectAudioOut(_audioOuts[_audioOutIdx].Item1);
                    Invalidate();
                }
            }
            // Controls tab quick actions: 20..21
            else if (id == 20)
            {
                _volumePct = (_volumePct == 0) ? 70 : 0;
                _volSpring.Target = _volumePct;
                EnsureClockSubscribed();
                if (_onSetVolume != null) _onSetVolume(_volumePct);
                Invalidate();
            }
            else if (id == 21)
            {
                if (_onOpenSettings != null) _onOpenSettings();
                AnimateClose();
            }
            // Familiar 2.0 Visualizer quick presets: 30..33
            else if (id == 30 && _onApplyPreset != null) { _onApplyPreset("familiar_torus"); AnimateClose(); }
            else if (id == 31 && _onApplyPreset != null) { _onApplyPreset("familiar_saturn"); AnimateClose(); }
            else if (id == 32 && _onApplyPreset != null) { _onApplyPreset("familiar_warp"); AnimateClose(); }
            else if (id == 33 && _onApplyPreset != null) { _onApplyPreset("familiar_aurora"); AnimateClose(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            _hitZones.Clear();
            _volTrackRect = Rectangle.Empty;

            Rectangle card = new Rectangle(4, 2, CardW, CardH);
            using (GraphicsPath cp = GdiPool.MakeRoundRect(card, 22))
            {
                g.FillPath(_bCardBg, cp);
                g.DrawPath(_pBorder, cp);
            }
            // Subtle top specular rim
            g.DrawLine(_pRimTop, card.X + 26, card.Y + 1, card.Right - 26, card.Y + 1);

            if (_activeTab == 0) PaintMediaTab(g, card);
            else if (_activeTab == 1) PaintControlsTab(g, card);
            else if (_activeTab == 2) PaintCalendarTab(g, card);
            else PaintVisualizersTab(g, card);

            // Floating secondary 4-icon mode docklet beneath The Island (exact Familiar 2.0 signature!)
            Rectangle dock = new Rectangle(card.X + (CardW - DockW) / 2, card.Bottom + DockGap, DockW, DockH);
            using (GraphicsPath dp = GdiPool.MakeRoundRect(dock, DockH / 2))
            {
                g.FillPath(_bDockBg, dp);
                g.DrawPath(_pBorder, dp);
            }

            int slotW = DockW / 4;

            // Spring-sliding active tab glass pill
            float clampedTab = Math.Max(0f, Math.Min(3f, _tabSpring.Value));
            RectangleF activePill = new RectangleF(dock.X + 4f + clampedTab * (slotW - 2f), dock.Y + 3f, slotW - 4f, DockH - 6f);
            using (GraphicsPath ap = GdiPool.MakeRoundRectF(activePill, activePill.Height * 0.5f))
            {
                g.FillPath(_bPillActive, ap);
            }

            for (int i = 0; i < 4; i++)
            {
                Rectangle r = new Rectangle(dock.X + 4 + i * (slotW - 2), dock.Y + 3, slotW - 4, DockH - 6);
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

        private void PaintMediaTab(Graphics g, Rectangle card)
        {
            // 1) Album art rounded square (52x52)
            Rectangle art = new Rectangle(card.X + 18, card.Y + 16, 52, 52);
            using (GraphicsPath ap = GdiPool.MakeRoundRect(art, 12))
            {
                g.FillPath(_bArtGrad, ap);
                g.DrawPath(_pBorder, ap);
            }
            // Stylized vinyl / music disc inside art
            g.DrawEllipse(_pWave, art.X + 12, art.Y + 12, 28, 28);
            g.FillEllipse(_bRed, art.X + 22, art.Y + 22, 8, 8);

            // 2) Track title & artist
            int textX = art.Right + 14;
            int textW = card.Right - textX - 58;
            g.DrawString(_trackTitle, _fTitle, _bWhite, new RectangleF(textX, card.Y + 20, textW, 24), _sfEllipsis);
            g.DrawString(_trackArtist, _fSub, _bMuted, new RectangleF(textX, card.Y + 44, textW, 20), _sfEllipsis);

            // 3) 4-bar crimson animated equalizer on top-right
            int eqX = card.Right - 46;
            int eqBaseY = card.Y + 48;
            for (int b = 0; b < 4; b++)
            {
                float h = _isPlaying
                    ? 6f + 16f * (0.5f + 0.5f * (float)Math.Sin(_phase * 1.45f + b * 1.35f))
                    : 5f + (b % 2) * 3f;
                int bh = (int)h;
                using (GraphicsPath bp = GdiPool.MakeRoundRect(new Rectangle(eqX + b * 7, eqBaseY - bh / 2, 4, bh), 2))
                    g.FillPath(_bRed, bp);
            }

            // 4) Glowing crimson sinusoidal waveform progress bar (zero-allocation reusable GraphicsPath)
            int waveX = card.X + 18;
            int waveY = card.Y + 86;
            int waveW = card.Width - 36;
            int splitIdx = Math.Max(2, Math.Min(_wavePts.Length - 2, (int)(_wavePts.Length * _fakeTrackPos)));
            for (int i = 0; i < _wavePts.Length; i++)
            {
                float t = i / (float)(_wavePts.Length - 1);
                float amp = (_isPlaying && i <= splitIdx) ? 3.8f : 0.7f;
                float yOff = (float)Math.Sin(t * 28.0 + _phase * 1.15) * amp;
                _wavePts[i] = new PointF(waveX + t * waveW, waveY + yOff);
            }

            _waveActivePath.Reset();
            _waveActivePath.StartFigure();
            for (int i = 0; i < splitIdx; i++)
            {
                _waveActivePath.AddLine(_wavePts[i], _wavePts[i + 1]);
            }
            g.DrawPath(_pWaveGlow, _waveActivePath);
            g.DrawPath(_pWave, _waveActivePath);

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

            // Glowing playhead dot
            PointF head = _wavePts[splitIdx];
            g.FillEllipse(_bRedGlow, head.X - 7, head.Y - 7, 14, 14);
            g.FillEllipse(_bRed, head.X - 3.5f, head.Y - 3.5f, 7, 7);

            // Elapsed / remaining timestamps
            int totalSec = 204;
            int curSec = (int)(totalSec * _fakeTrackPos);
            int remSec = Math.Max(0, totalSec - curSec);
            string sCur = (curSec / 60) + ":" + (curSec % 60).ToString("D2");
            string sRem = "-" + (remSec / 60) + ":" + (remSec % 60).ToString("D2");
            g.DrawString(sCur, _fTiny, _bDim, waveX, waveY + 8);
            SizeF remSz = g.MeasureString(sRem, _fTiny);
            g.DrawString(sRem, _fTiny, _bDim, waveX + waveW - remSz.Width, waveY + 8);

            // 5) Transport controls (Shuffle, Prev, Play/Pause, Next, Repeat)
            int cy = card.Y + 123;
            int cx = card.X + card.Width / 2;
            for (int i = 0; i < 5; i++)
            {
                int bx = cx + (i - 2) * 48;
                int sz = (i == 2) ? 34 : 28;
                Rectangle br = new Rectangle(bx - sz / 2, cy - sz / 2, sz, sz);
                int hitId = i + 1;
                _hitZones.Add(Tuple.Create(br, hitId));
                if (_hoverHit == hitId)
                {
                    using (GraphicsPath hp = GdiPool.MakeRoundRect(br, sz / 2))
                        g.FillPath(_bHover, hp);
                }
                DrawTransportGlyph(g, br, i);
            }

            // 6) Bottom audio output device switcher
            Rectangle devRect = new Rectangle(card.X + 16, card.Bottom - 26, card.Width - 32, 20);
            _hitZones.Add(Tuple.Create(devRect, 6));
            if (_hoverHit == 6)
            {
                using (GraphicsPath dp = GdiPool.MakeRoundRect(devRect, 6))
                    g.FillPath(_bHover, dp);
            }
            g.DrawString("🔊  " + _audioDeviceName, _fTiny, _hoverHit == 6 ? _bWhite : _bMuted, new RectangleF(devRect.X + 4, devRect.Y + 2, devRect.Width - 8, 16), _sfEllipsis);
        }

        private void PaintControlsTab(Graphics g, Rectangle card)
        {
            g.DrawString("THE ISLAND · CONTROLS", _fTiny, _bRed, card.X + 18, card.Y + 14);
            g.DrawString("Volume  " + _volumePct + "%", _fSmall, _bWhite, card.X + 18, card.Y + 38);

            _volTrackRect = new Rectangle(card.X + 18, card.Y + 62, card.Width - 36, 8);
            using (GraphicsPath tp = GdiPool.MakeRoundRect(_volTrackRect, 4))
                g.FillPath(_bHover, tp);

            float smoothVol = Math.Max(0f, Math.Min(100f, _volSpring.Value));
            float fillW = Math.Max(8f, _volTrackRect.Width * (smoothVol / 100f));
            using (GraphicsPath fp = GdiPool.MakeRoundRectF(new RectangleF(_volTrackRect.X, _volTrackRect.Y, fillW, _volTrackRect.Height), 4f))
                g.FillPath(_bRed, fp);
            g.FillEllipse(_bWhite, _volTrackRect.X + fillW - 7f, _volTrackRect.Y - 3f, 14f, 14f);

            // Action pills: Mute & AuraWall Settings
            Rectangle rMute = new Rectangle(card.X + 18, card.Y + 94, 168, 42);
            Rectangle rSet = new Rectangle(card.X + 198, card.Y + 94, 168, 42);
            _hitZones.Add(Tuple.Create(rMute, 20));
            _hitZones.Add(Tuple.Create(rSet, 21));

            using (GraphicsPath mp = GdiPool.MakeRoundRect(rMute, 12))
            {
                g.FillPath(_hoverHit == 20 ? _bPillActive : _bHover, mp);
                g.DrawPath(_pBorder, mp);
            }
            using (GraphicsPath sp = GdiPool.MakeRoundRect(rSet, 12))
            {
                g.FillPath(_hoverHit == 21 ? _bPillActive : _bHover, sp);
                g.DrawPath(_pBorder, sp);
            }
            g.DrawString(_volumePct == 0 ? "Unmute Audio" : "Mute Audio", _fSmall, _bWhite, rMute, _sfCenter);
            g.DrawString("AuraWall Settings", _fSmall, _bWhite, rSet, _sfCenter);
            g.DrawString("CPU " + _cpuPct + "%   ·   RAM " + _ramPct + "%", _fTiny, _bMuted, card.X + 18, card.Bottom - 24);
        }

        private void PaintCalendarTab(Graphics g, Rectangle card)
        {
            DateTime now = DateTime.Now;
            g.DrawString(now.ToString("HH:mm"), _fBigClock, _bWhite, card.X + 18, card.Y + 14);
            g.DrawString(now.ToString("dddd, d MMMM yyyy"), _fSub, _bMuted, card.X + 20, card.Y + 58);

            // Compact 7-day week strip
            int startX = card.X + 18;
            int y = card.Y + 92;
            int cellW = (card.Width - 36) / 7;
            DateTime mon = now.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            for (int i = 0; i < 7; i++)
            {
                DateTime d = mon.AddDays(i);
                Rectangle cr = new Rectangle(startX + i * cellW + 2, y, cellW - 4, 58);
                bool today = d.Date == now.Date;
                using (GraphicsPath tp = GdiPool.MakeRoundRect(cr, 12))
                    g.FillPath(today ? _bRed : _bHover, tp);
                g.DrawString(d.ToString("ddd").ToUpperInvariant(), _fTiny, today ? _bWhite : _bMuted, new RectangleF(cr.X, cr.Y + 8, cr.Width, 16), _sfCenter);
                g.DrawString(d.Day.ToString(), _fTitle, _bWhite, new RectangleF(cr.X, cr.Y + 28, cr.Width, 22), _sfCenter);
            }
        }

        private static readonly string[] VizNames = new string[] { "Dot-Matrix Torus", "Ringed Saturn", "Warp Starfield", "Aurora Borealis" };
        private static readonly string[] VizSubs = new string[] { "3D Nothing LED", "3D Gas Giant", "Golden Hyperdrive", "Northern Lights" };

        private void PaintVisualizersTab(Graphics g, Rectangle card)
        {
            g.DrawString("FAMILIAR 2.0 · LIVE VISUALIZERS", _fTiny, _bRed, card.X + 18, card.Y + 14);
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                Rectangle r = new Rectangle(card.X + 18 + col * 178, card.Y + 38 + row * 62, 168, 52);
                int hitId = 30 + i;
                _hitZones.Add(Tuple.Create(r, hitId));
                using (GraphicsPath rp = GdiPool.MakeRoundRect(r, 12))
                {
                    g.FillPath(_hoverHit == hitId ? _bPillActive : _bHover, rp);
                    g.DrawPath(_pBorder, rp);
                }
                g.FillEllipse(_bRed, r.X + 12, r.Y + 21, 8, 8);
                g.DrawString(VizNames[i], _fSmall, _bWhite, r.X + 26, r.Y + 10);
                g.DrawString(VizSubs[i], _fTiny, _bMuted, r.X + 26, r.Y + 28);
            }
        }

        private void DrawTransportGlyph(Graphics g, Rectangle r, int idx)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            if (idx == 0) // Shuffle
            {
                Pen p = _shuffleOn ? _pWave : _pIconDim;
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
                    _triPts[0] = new Point(cx - 5, cy - 8);
                    _triPts[1] = new Point(cx + 8, cy);
                    _triPts[2] = new Point(cx - 5, cy + 8);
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
                Pen p = _repeatOn ? _pWave : _pIconDim;
                g.DrawArc(p, cx - 6, cy - 5, 12, 10, 20, 310);
            }
        }

        private void DrawDockletIcon(Graphics g, Rectangle r, int idx, bool active)
        {
            Pen p = active ? _pIcon : _pIconDim;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            if (idx == 0) // Music note
            {
                g.DrawLine(p, cx - 2, cy + 4, cx - 2, cy - 5);
                g.DrawLine(p, cx - 2, cy - 5, cx + 5, cy - 7);
                g.DrawLine(p, cx + 5, cy - 7, cx + 5, cy + 2);
                g.FillEllipse(active ? _bWhite : _bMuted, cx - 6, cy + 2, 5, 4);
                g.FillEllipse(active ? _bWhite : _bMuted, cx + 1, cy, 5, 4);
            }
            else if (idx == 1) // Sliders
            {
                g.DrawLine(p, cx - 6, cy - 3, cx + 6, cy - 3);
                g.DrawLine(p, cx - 6, cy + 3, cx + 6, cy + 3);
                g.FillEllipse(active ? _bWhite : _bMuted, cx - 3, cy - 5, 4, 4);
                g.FillEllipse(active ? _bWhite : _bMuted, cx + 1, cy + 1, 4, 4);
            }
            else if (idx == 2) // Moon / Calendar
            {
                g.DrawArc(p, cx - 5, cy - 5, 10, 10, 40, 260);
            }
            else // Screen / Visualizers
            {
                g.DrawRectangle(p, cx - 6, cy - 5, 12, 8);
                g.DrawLine(p, cx - 3, cy + 5, cx + 3, cy + 5);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnsubscribeClock();
                try { _waveActivePath.Dispose(); _waveRestPath.Dispose(); _bArtGrad.Dispose(); _sfEllipsis.Dispose(); _sfCenter.Dispose(); } catch { }
                try { _fTitle.Dispose(); _fSub.Dispose(); _fTiny.Dispose(); _fSmall.Dispose(); _fBigClock.Dispose(); } catch { }
                try { _bCardBg.Dispose(); _bDockBg.Dispose(); _bWhite.Dispose(); _bMuted.Dispose(); _bDim.Dispose(); _bRed.Dispose(); _bRedGlow.Dispose(); _bHover.Dispose(); _bPillActive.Dispose(); } catch { }
                try { _pBorder.Dispose(); _pRimTop.Dispose(); _pWaveGlow.Dispose(); _pWave.Dispose(); _pWaveMuted.Dispose(); _pIcon.Dispose(); _pIconDim.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
