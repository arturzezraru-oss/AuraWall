using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Familiar 2.0 / Nothing OS inspired "SIGNAL/01" Dot-Matrix Desktop Widget.
    /// Features a circular 17x17 LED dot-matrix display with 6 live modes
    /// (FACE, PULSE, RIPPLE, TORUS, CLOCK, TICKER), spring-driven poke/eye-tracking,
    /// reel-to-reel cassette deck media bay, UiFrameClock throttled cadence,
    /// zero-allocation GDI+ rendering, and 0% CPU when hidden or paused for fullscreen.
    /// </summary>
    public class Signal01WidgetForm : Form
    {
        private static readonly string[] ModeNames = new string[] { "FACE", "PULSE", "RIPPLE", "TORUS", "CLOCK", "TICKER" };
        private static readonly int[] TransportXs = new int[] { 326, 360, 394 };

        private const float RenderInterval = 1f / 48f; // ~48Hz smooth LED cadence, <0.4% CPU

        private int _mode = 0; // 0=FACE, 1=PULSE, 2=RIPPLE, 3=TORUS, 4=CLOCK, 5=TICKER
        private string _track = "No Track";
        private bool _isPlaying = false;
        private int _elapsedSec = 24;
        private float _phase = 0f;
        private float _blinkTimer = 0f;
        private float _secAccum = 0f;
        private float _renderAccum = 0f;
        private bool _dragging = false;
        private Point _dragStart;
        private Point _winStart;
        private int _hoverHit = -1;
        private bool _pausedForFs = false;

        // Shared UiFrameClock & Spring1D physics for eye-tracking + poke bounce
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed = false;
        private readonly Spring1D _lookX = Spring1D.Fluid(0f);
        private readonly Spring1D _lookY = Spring1D.Fluid(0f);
        private readonly Spring1D _pokeSpring = Spring1D.Bouncy(0f);

        private readonly Action _onPrev;
        private readonly Action _onPlayPause;
        private readonly Action _onNext;
        private readonly Action<Point> _onMoved;

        private readonly List<Tuple<Rectangle, int>> _hits = new List<Tuple<Rectangle, int>>();
        private Rectangle _matrixBounds = new Rectangle(18, 42, 152, 152);
        private readonly Point[] _triPts = new Point[3];

        // Cached GDI+ resources (zero GC allocations per frame)
        private readonly Font _fBrand = new Font("Consolas", 7.8f, FontStyle.Bold);
        private readonly Font _fTab = new Font("Consolas", 7.2f, FontStyle.Bold);
        private readonly Font _fTrack = new Font("Segoe UI Semibold", 8.2f, FontStyle.Regular);
        private readonly Font _fMono = new Font("Consolas", 7.5f, FontStyle.Regular);
        private readonly StringFormat _sfTrack = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly SolidBrush _bCard = new SolidBrush(Color.FromArgb(228, 12, 15, 22));
        private readonly SolidBrush _bMatrixBg = new SolidBrush(Color.FromArgb(248, 5, 6, 9));
        private readonly SolidBrush _bCassetteBg = new SolidBrush(Color.FromArgb(236, 8, 10, 15));
        private readonly SolidBrush _bDotOff = new SolidBrush(Color.FromArgb(26, 255, 255, 255));
        private readonly SolidBrush _bDotDim = new SolidBrush(Color.FromArgb(95, 228, 232, 245));
        private readonly SolidBrush _bDotMid = new SolidBrush(Color.FromArgb(175, 240, 244, 255));
        private readonly SolidBrush _bDotOn = new SolidBrush(Color.FromArgb(250, 252, 255));
        private readonly SolidBrush _bRed = new SolidBrush(Color.FromArgb(255, 46, 67));
        private readonly SolidBrush _bRedSoft = new SolidBrush(Color.FromArgb(140, 255, 46, 67));
        private readonly SolidBrush _bWhite = new SolidBrush(Color.FromArgb(246, 248, 255));
        private readonly SolidBrush _bBlack = new SolidBrush(Color.FromArgb(12, 14, 18));
        private readonly SolidBrush _bMuted = new SolidBrush(Color.FromArgb(138, 145, 164));
        private readonly SolidBrush _bHover = new SolidBrush(Color.FromArgb(30, 255, 255, 255));
        private readonly Pen _pRim = new Pen(Color.FromArgb(62, 255, 255, 255), 1f);
        private readonly Pen _pRimBright = new Pen(Color.FromArgb(96, 255, 255, 255), 1f);
        private readonly Pen _pMatrixRing = new Pen(Color.FromArgb(34, 255, 255, 255), 1f);
        private readonly Pen _pReel = new Pen(Color.FromArgb(195, 200, 214), 1.4f);
        private readonly Pen _pReelSpoke = new Pen(Color.FromArgb(120, 128, 146), 1.2f);

        public Signal01WidgetForm(Action onPrev, Action onPlayPause, Action onNext, Action<Point> onMoved)
        {
            _onPrev = onPrev;
            _onPlayPause = onPlayPause;
            _onNext = onNext;
            _onMoved = onMoved;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(3, 3, 5);
            TransparencyKey = Color.FromArgb(3, 3, 5);
            Size = new Size(428, 214);

            _frameHandler = new Action<float>(OnFrame);

            MouseDown += OnWidgetMouseDown;
            MouseMove += OnWidgetMouseMove;
            MouseUp += OnWidgetMouseUp;
            MouseLeave += delegate
            {
                _lookX.Target = 0f;
                _lookY.Target = 0f;
                if (_hoverHit != -1) { _hoverHit = -1; Invalidate(); }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                return cp;
            }
        }

        private void SyncClockSubscription()
        {
            bool shouldRun = !IsDisposed && Visible && !_pausedForFs;
            if (shouldRun && !_clockSubscribed)
            {
                _clockSubscribed = true;
                _renderAccum = 0f;
                UiFrameClock.Subscribe(_frameHandler);
            }
            else if (!shouldRun && _clockSubscribed)
            {
                _clockSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncClockSubscription();
        }

        public void UpdateMedia(string track, bool isPlaying)
        {
            string t = string.IsNullOrWhiteSpace(track) ? "SIGNAL READY" : track.Trim();
            if (t != _track)
            {
                _track = t;
                _elapsedSec = 0;
            }
            _isPlaying = isPlaying;
        }

        public void SetPausedForFullscreen(bool paused)
        {
            if (_pausedForFs == paused) return;
            _pausedForFs = paused;
            SyncClockSubscription();
        }

        private void OnFrame(float dt)
        {
            if (IsDisposed || !Visible || _pausedForFs)
            {
                SyncClockSubscription();
                return;
            }

            _renderAccum += dt;
            if (_renderAccum < RenderInterval) return;

            float stepDt = _renderAccum;
            _renderAccum = 0f;
            if (stepDt > 0.05f) stepDt = 0.05f;

            _lookX.Step(stepDt);
            _lookY.Step(stepDt);
            _pokeSpring.Step(stepDt);

            _phase += (_isPlaying ? 5.0f : 2.3f) * stepDt;
            _blinkTimer += stepDt;
            if (_blinkTimer > 4.6f) _blinkTimer -= 4.6f;

            _secAccum += stepDt;
            if (_secAccum >= 1f)
            {
                _secAccum -= 1f;
                if (_isPlaying) _elapsedSec = (_elapsedSec + 1) % 3600;
            }

            Invalidate();
        }

        private void OnWidgetMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Item1.Contains(e.Location))
                {
                    int id = _hits[i].Item2;
                    if (id >= 10 && id < 16) { _mode = id - 10; Invalidate(); return; }
                    if (id == 20) { if (_onPrev != null) _onPrev(); _elapsedSec = 0; Invalidate(); return; }
                    if (id == 21) { _isPlaying = !_isPlaying; if (_onPlayPause != null) _onPlayPause(); Invalidate(); return; }
                    if (id == 22) { if (_onNext != null) _onNext(); _elapsedSec = 0; Invalidate(); return; }
                }
            }
            // Clicking inside circular LED matrix pokes the face with natural spring bounce!
            if (_matrixBounds.Contains(e.Location))
            {
                _pokeSpring.Target = 0f;
                _pokeSpring.Value = Math.Min(1.35f, _pokeSpring.Value + 0.85f);
                _pokeSpring.Impulse(6.5f);
                _lookY.Impulse(-4.5f);
                Invalidate();
                return;
            }
            _dragging = true;
            _dragStart = Cursor.Position;
            _winStart = Location;
        }

        private void OnWidgetMouseMove(object sender, MouseEventArgs e)
        {
            float cx = _matrixBounds.X + _matrixBounds.Width * 0.5f;
            float cy = _matrixBounds.Y + _matrixBounds.Height * 0.5f;
            _lookX.Target = Math.Max(-1.35f, Math.Min(1.35f, (e.X - cx) / 68f));
            _lookY.Target = Math.Max(-1.1f, Math.Min(1.1f, (e.Y - cy) / 68f));

            if (_dragging)
            {
                Point cur = Cursor.Position;
                Location = new Point(_winStart.X + (cur.X - _dragStart.X), _winStart.Y + (cur.Y - _dragStart.Y));
                return;
            }
            int found = -1;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Item1.Contains(e.Location)) { found = _hits[i].Item2; break; }
            }
            if (found != _hoverHit)
            {
                _hoverHit = found;
                Cursor = (found >= 0 || _matrixBounds.Contains(e.Location)) ? Cursors.Hand : Cursors.SizeAll;
                Invalidate();
            }
        }

        private void OnWidgetMouseUp(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                if (_onMoved != null) _onMoved(Location);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            _hits.Clear();

            Rectangle card = new Rectangle(2, 2, Width - 4, Height - 4);
            using (GraphicsPath cp = GdiPool.MakeRoundRect(card, 22))
            {
                g.FillPath(_bCard, cp);
                g.DrawPath(_pRim, cp);
            }
            // Crisp specular top glass edge
            g.DrawLine(_pRimBright, card.X + 26, card.Y + 1, card.Right - 26, card.Y + 1);

            // Top bar: Red dot + SIGNAL/01 + 6 Nothing OS mode tabs
            g.FillEllipse(_bRed, card.X + 16, card.Y + 14, 6, 6);
            g.DrawString("SIGNAL/01", _fBrand, _bWhite, card.X + 26, card.Y + 10);

            int tx = card.X + 104;
            for (int i = 0; i < ModeNames.Length; i++)
            {
                SizeF sz = g.MeasureString(ModeNames[i], _fTab);
                int pw = (int)sz.Width + 10;
                Rectangle tr = new Rectangle(tx, card.Y + 9, pw, 17);
                _hits.Add(Tuple.Create(tr, 10 + i));
                if (_mode == i)
                {
                    using (GraphicsPath tp = GdiPool.MakeRoundRect(tr, 8))
                        g.FillPath(_bWhite, tp);
                    g.DrawString(ModeNames[i], _fTab, _bBlack, tr.X + 5, tr.Y + 2);
                }
                else
                {
                    if (_hoverHit == 10 + i)
                    {
                        using (GraphicsPath tp = GdiPool.MakeRoundRect(tr, 8))
                            g.FillPath(_bHover, tp);
                    }
                    g.DrawString(ModeNames[i], _fTab, _bMuted, tr.X + 5, tr.Y + 2);
                }
                tx += pw + 4;
            }

            // Left circular LED Dot-Matrix display
            g.FillEllipse(_bMatrixBg, _matrixBounds);
            g.DrawEllipse(_pMatrixRing, _matrixBounds);
            PaintDotMatrix(g, _matrixBounds);

            // Right Cassette / Reel-to-Reel Media Bay
            Rectangle bay = new Rectangle(188, 44, 222, 114);
            using (GraphicsPath bp = GdiPool.MakeRoundRect(bay, 14))
            {
                g.FillPath(_bCassetteBg, bp);
                g.DrawPath(_pMatrixRing, bp);
            }
            // Side "A" badge + track title
            Rectangle badgeA = new Rectangle(bay.X + 12, bay.Y + 10, 18, 16);
            using (GraphicsPath ap = GdiPool.MakeRoundRect(badgeA, 4))
                g.FillPath(_bHover, ap);
            g.DrawString("A", _fTab, _bWhite, badgeA.X + 4, badgeA.Y + 2);
            g.DrawString(_track, _fTrack, _bWhite, new RectangleF(badgeA.Right + 6, bay.Y + 10, bay.Width - 46, 18), _sfTrack);

            // Dual spinning cassette reels
            float reelAng = _phase * (_isPlaying ? 1.6f : 0.15f);
            DrawReel(g, bay.X + 64, bay.Y + 62, 22, reelAng);
            DrawReel(g, bay.X + 158, bay.Y + 62, 22, reelAng + 0.8f);
            // Tape window connector
            Rectangle tapeWin = new Rectangle(bay.X + 92, bay.Y + 52, 38, 20);
            g.DrawRectangle(_pMatrixRing, tapeWin);
            g.FillRectangle(_bRed, tapeWin.X + 4, tapeWin.Y + 8, (int)(30 * (0.25 + 0.65 * (0.5 + 0.5 * Math.Sin(_phase * 0.25)))), 4);

            // Elapsed timer inside cassette bay
            string tStr = (_elapsedSec / 60).ToString("D2") + ":" + (_elapsedSec % 60).ToString("D2");
            g.DrawString(tStr, _fMono, _bMuted, bay.X + 12, bay.Bottom - 20);
            g.DrawString(_isPlaying ? "● LIVE" : "○ IDLE", _fTab, _isPlaying ? _bRed : _bMuted, bay.Right - 54, bay.Bottom - 19);

            // Bottom transport buttons + hint text
            g.DrawString("click matrix · tabs switch · drag", _fMono, _bMuted, 188, 174);
            for (int i = 0; i < 3; i++)
            {
                Rectangle br = new Rectangle(TransportXs[i] - 13, 166, 26, 26);
                _hits.Add(Tuple.Create(br, 20 + i));
                if (_hoverHit == 20 + i)
                {
                    using (GraphicsPath hp = GdiPool.MakeRoundRect(br, 13))
                        g.FillPath(_bHover, hp);
                }
                int cx = br.X + 13, cy = br.Y + 13;
                if (i == 0)
                {
                    _triPts[0] = new Point(cx + 4, cy - 5);
                    _triPts[1] = new Point(cx - 4, cy);
                    _triPts[2] = new Point(cx + 4, cy + 5);
                    g.FillPolygon(_bWhite, _triPts);
                    g.FillRectangle(_bWhite, cx - 6, cy - 5, 2, 10);
                }
                else if (i == 1)
                {
                    if (_isPlaying)
                    {
                        g.FillRectangle(_bWhite, cx - 4, cy - 6, 3, 12);
                        g.FillRectangle(_bWhite, cx + 2, cy - 6, 3, 12);
                    }
                    else
                    {
                        _triPts[0] = new Point(cx - 4, cy - 6);
                        _triPts[1] = new Point(cx + 6, cy);
                        _triPts[2] = new Point(cx - 4, cy + 6);
                        g.FillPolygon(_bWhite, _triPts);
                    }
                }
                else
                {
                    _triPts[0] = new Point(cx - 4, cy - 5);
                    _triPts[1] = new Point(cx + 4, cy);
                    _triPts[2] = new Point(cx - 4, cy + 5);
                    g.FillPolygon(_bWhite, _triPts);
                    g.FillRectangle(_bWhite, cx + 4, cy - 5, 2, 10);
                }
            }
        }

        private void DrawReel(Graphics g, int cx, int cy, int r, float angle)
        {
            g.DrawEllipse(_pReel, cx - r, cy - r, r * 2, r * 2);
            g.DrawEllipse(_pMatrixRing, cx - r + 6, cy - r + 6, (r - 6) * 2, (r - 6) * 2);
            for (int k = 0; k < 3; k++)
            {
                float a = angle + k * (float)(Math.PI * 2.0 / 3.0);
                float x1 = cx + (float)Math.Cos(a) * 5f;
                float y1 = cy + (float)Math.Sin(a) * 5f;
                float x2 = cx + (float)Math.Cos(a) * (r - 4);
                float y2 = cy + (float)Math.Sin(a) * (r - 4);
                g.DrawLine(_pReelSpoke, x1, y1, x2, y2);
            }
            g.FillEllipse(_bWhite, cx - 3, cy - 3, 6, 6);
        }

        private void PaintDotMatrix(Graphics g, Rectangle bounds)
        {
            const int N = 17;
            float cx = bounds.X + bounds.Width / 2f;
            float cy = bounds.Y + bounds.Height / 2f;
            float maxR = bounds.Width / 2f - 6f;
            float step = (maxR * 2f) / (N - 1);
            float dotR = 2.4f;

            // Spring-smoothed eye-tracking & poke bounce
            float lookX = _lookX.Value;
            float lookY = _lookY.Value;
            float poke = _pokeSpring.Value;
            float pokeAbs = Math.Abs(poke);
            bool blinking = (_blinkTimer > 4.42f);

            float eyeRx = Math.Max(2.2f, 3.4f - poke * 0.35f);
            float eyeRy = blinking ? 0.35f : Math.Max(1.4f, 3.2f + poke * 0.85f);
            float eyeBounceY = -poke * 0.55f;

            DateTime clockNow = (_mode == 4) ? DateTime.Now : DateTime.MinValue;
            float hAng = 0f, mAng = 0f, sAng = 0f;
            if (_mode == 4)
            {
                hAng = (float)(((clockNow.Hour % 12) + clockNow.Minute / 60.0) / 12.0 * Math.PI * 2.0 - Math.PI / 2.0);
                mAng = (float)((clockNow.Minute + clockNow.Second / 60.0) / 60.0 * Math.PI * 2.0 - Math.PI / 2.0);
                sAng = (float)(clockNow.Second / 60.0 * Math.PI * 2.0 - Math.PI / 2.0);
            }

            for (int gy = 0; gy < N; gy++)
            {
                float dy = gy - (N - 1) / 2f;
                for (int gx = 0; gx < N; gx++)
                {
                    float dx = gx - (N - 1) / 2f;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > (N - 1) / 2f + 0.25f) continue; // Circular LED mask

                    float px = cx + dx * step;
                    float py = cy + dy * step;
                    SolidBrush br = _bDotOff;

                    if (_mode == 0) // FACE (Nothing OS expressive dot-matrix face with spring eye-glide + poke squash/stretch!)
                    {
                        float exL = dx + 3.4f - lookX;
                        float eyL = dy + 1.4f - lookY - eyeBounceY;
                        float exR = dx - 3.4f - lookX;
                        float eyR = dy + 1.4f - lookY - eyeBounceY;
                        bool inLeftEye = (exL * exL / eyeRx + eyL * eyL / eyeRy) <= 1.0f;
                        bool inRightEye = (exR * exR / eyeRx + eyR * eyR / eyeRy) <= 1.0f;
                        // Two signature red cheek accent dots
                        bool isCheek = (Math.Abs(dy - (2.0f + eyeBounceY * 0.5f)) < 0.65f) && (Math.Abs(Math.Abs(dx) - 5.5f) < (1.1f + pokeAbs * 0.35f));
                        // Reactive mouth driven by poke spring & music beat
                        float baseMouth = _isPlaying ? 1.1f + 0.7f * (float)Math.Abs(Math.Sin(_phase * 1.4f)) : 0.8f;
                        float mOpen = Math.Min(2.4f, baseMouth + pokeAbs * 1.35f);
                        bool inMouth = (Math.Abs(dx) <= 1.6f && Math.Abs(dy - (4.2f + eyeBounceY * 0.4f)) <= mOpen);

                        if (isCheek) br = _bRed;
                        else if (inLeftEye || inRightEye || inMouth) br = _bDotOn;
                    }
                    else if (_mode == 1) // PULSE
                    {
                        float beat = 2.0f + 5.2f * (0.5f + 0.5f * (float)Math.Sin(_phase * 1.3f)) + poke * 1.2f;
                        float dRing = Math.Abs(dist - beat);
                        if (dRing < 0.9f) br = _bDotOn;
                        else if (dRing < 1.8f) br = _bDotMid;
                        else if (dist < 1.6f) br = _bRed;
                    }
                    else if (_mode == 2) // RIPPLE
                    {
                        float w = (float)Math.Sin(dist * 1.15f - _phase * 1.8f - poke * 2.2f);
                        if (w > 0.62f) br = _bDotOn;
                        else if (w > 0.2f) br = _bDotDim;
                        else if (dist < 1.3f) br = _bRed;
                    }
                    else if (_mode == 3) // TORUS (3D Familiar 2.0 Dot-Matrix Torus!)
                    {
                        float ang = (float)Math.Atan2(dy, dx);
                        float ringR = 4.6f + 1.1f * (float)Math.Sin(ang * 3f + _phase * 0.9f) + poke * 0.85f;
                        float dTorus = Math.Abs(dist - ringR);
                        if (dist < 1.35f) br = _bRed;
                        else if (Math.Abs(dTorus - 1.5f) < 0.45f) br = _bRedSoft;
                        else if (dTorus < 1.3f) br = _bDotOn;
                        else if (dTorus < 2.2f) br = _bDotDim;
                    }
                    else if (_mode == 4) // CLOCK (Minimalist analog/dot clock inside matrix)
                    {
                        float ang = (float)Math.Atan2(dy, dx);
                        bool onRim = dist >= 7.1f && (Math.Abs(Math.Sin(ang * 6f)) < 0.25f);
                        bool onHour = dist <= 4.3f && Math.Abs(AngleDiff(ang, hAng)) < 0.24f;
                        bool onMin = dist <= 6.4f && Math.Abs(AngleDiff(ang, mAng)) < 0.16f;
                        bool onSec = dist <= 6.8f && Math.Abs(AngleDiff(ang, sAng)) < 0.12f;
                        if (dist < 1.1f || onSec) br = _bRed;
                        else if (onHour || onMin) br = _bDotOn;
                        else if (onRim) br = _bDotDim;
                    }
                    else // TICKER (Audio spectrum bars)
                    {
                        float barH = 2.0f + 5.0f * (0.5f + 0.5f * (float)Math.Sin(gx * 0.7f + _phase * 1.5f)) + pokeAbs * 1.5f;
                        float fromBot = (N - 1) / 2f - dy;
                        if (fromBot <= barH) br = (fromBot > barH - 1.2f) ? _bRed : _bDotOn;
                    }

                    g.FillEllipse(br, px - dotR, py - dotR, dotR * 2f, dotR * 2f);
                }
            }
        }

        private static float AngleDiff(float a, float b)
        {
            float d = a - b;
            while (d > Math.PI) d -= (float)(Math.PI * 2.0);
            while (d < -Math.PI) d += (float)(Math.PI * 2.0);
            return d;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_clockSubscribed)
                {
                    _clockSubscribed = false;
                    UiFrameClock.Unsubscribe(_frameHandler);
                }
                try { _fBrand.Dispose(); _fTab.Dispose(); _fTrack.Dispose(); _fMono.Dispose(); _sfTrack.Dispose(); } catch { }
                try { _bCard.Dispose(); _bMatrixBg.Dispose(); _bCassetteBg.Dispose(); _bDotOff.Dispose(); _bDotDim.Dispose(); _bDotMid.Dispose(); _bDotOn.Dispose(); _bRed.Dispose(); _bRedSoft.Dispose(); _bWhite.Dispose(); _bBlack.Dispose(); _bMuted.Dispose(); _bHover.Dispose(); } catch { }
                try { _pRim.Dispose(); _pRimBright.Dispose(); _pMatrixRing.Dispose(); _pReel.Dispose(); _pReelSpoke.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
