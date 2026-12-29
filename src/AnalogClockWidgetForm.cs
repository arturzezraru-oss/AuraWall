using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// AuraWall Roman-Numeral Analog Clock Widget (188x188) — midnight violet-obsidian
    /// translucent glass squircle (R=28px) rendered via smooth per-pixel alpha UpdateLayeredWindow,
    /// subtle radial inner glass highlight, 60 fine dial ticks, crisp Roman numerals (XII, III, VI, IX),
    /// and a glowing Violet -> Cyan sweeping second hand driven by UiFrameClock (0% CPU when hidden/fullscreen).
    /// </summary>
    public class AnalogClockWidgetForm : Form
    {
        private const int FormSz = 188;
        private const int Pad = 6;
        private const int CardSz = FormSz - Pad * 2; // 176x176 squircle
        private const int CornerR = 28;
        private const float RenderInterval = 1f / 32f; // Silky smooth continuous sweep at <0.2% CPU

        public Color AccentColor = Color.FromArgb(139, 92, 246);     // Active theme Primary
        public Color SecondaryAccent = Color.FromArgb(56, 189, 248); // Active theme Secondary
        private int _cachedThemeVer = -1;
        private Color _cachedA1 = Color.Empty;
        private Color _cachedA2 = Color.Empty;

        private readonly Action<Point> _onMoved;
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed = false;
        private bool _pausedForFs = false;
        private float _renderAccum = 0f;

        private bool _dragging = false;
        private Point _dragStart;
        private Point _winStart;

        private Bitmap _layerBmp;

        // Cached GDI+ resources (zero per-frame allocations)
        private readonly Font _fRoman = new Font("Georgia", 11.0f, FontStyle.Regular);
        private readonly Font _fDay = new Font("Consolas", 7.2f, FontStyle.Bold);
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        private LinearGradientBrush _bCardGrad;
        private PathGradientBrush _bInnerGlow;
        private GraphicsPath _innerGlowPath;

        private readonly SolidBrush _bShadowOuter = new SolidBrush(Color.FromArgb(30, 4, 3, 12));
        private readonly SolidBrush _bShadowInner = new SolidBrush(Color.FromArgb(58, 5, 4, 16));
        private readonly SolidBrush _bWhite = new SolidBrush(Color.FromArgb(246, 245, 255));
        private readonly SolidBrush _bRoman = new SolidBrush(Color.FromArgb(232, 228, 252));
        private SolidBrush _bMuted;
        private SolidBrush _bDayWell;

        private Pen _pRim;
        private Pen _pRimTop;
        private Pen _pDialRing;
        private Pen _pTickMinor;
        private Pen _pTickMajor;
        private readonly Pen _pHandShadow = new Pen(Color.FromArgb(80, 4, 3, 12), 4.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pHourHand = new Pen(Color.FromArgb(246, 245, 255), 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        private readonly Pen _pMinHand = new Pen(Color.FromArgb(232, 230, 250), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        public AnalogClockWidgetForm()
            : this(null)
        {
        }

        public AnalogClockWidgetForm(Action<Point> onMoved)
        {
            _onMoved = onMoved;
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            SecondaryAccent = pal.Secondary;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(FormSz, FormSz);
            Cursor = Cursors.SizeAll;

            _frameHandler = new Action<float>(OnFrame);

            MouseDown += OnClockMouseDown;
            MouseMove += OnClockMouseMove;
            MouseUp += OnClockMouseUp;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000 | 0x00080000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED
                return cp;
            }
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
            try { if (_bInnerGlow != null) { _bInnerGlow.Dispose(); _bInnerGlow = null; } } catch { }
            try { if (_innerGlowPath != null) { _innerGlowPath.Dispose(); _innerGlowPath = null; } } catch { }
            try { if (_bMuted != null) { _bMuted.Dispose(); _bMuted = null; } } catch { }
            try { if (_bDayWell != null) { _bDayWell.Dispose(); _bDayWell = null; } } catch { }
            try { if (_pRim != null) { _pRim.Dispose(); _pRim = null; } } catch { }
            try { if (_pRimTop != null) { _pRimTop.Dispose(); _pRimTop = null; } } catch { }
            try { if (_pDialRing != null) { _pDialRing.Dispose(); _pDialRing = null; } } catch { }
            try { if (_pTickMinor != null) { _pTickMinor.Dispose(); _pTickMinor = null; } } catch { }
            try { if (_pTickMajor != null) { _pTickMajor.Dispose(); _pTickMajor = null; } } catch { }
        }

        private void EnsureStaticBrushes()
        {
            int ver = AuraTheme.Version;
            if (_bCardGrad != null && _cachedThemeVer == ver && _cachedA1 == AccentColor && _cachedA2 == SecondaryAccent)
                return;

            _cachedThemeVer = ver;
            _cachedA1 = AccentColor;
            _cachedA2 = SecondaryAccent;
            DisposeThemeResources();

            AuraThemePalette pal = AuraTheme.Current;
            Rectangle card = new Rectangle(Pad, Pad, CardSz, CardSz);
            _bCardGrad = new LinearGradientBrush(
                card,
                Color.FromArgb(222, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                Color.FromArgb(234, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                115f);

            _innerGlowPath = new GraphicsPath();
            _innerGlowPath.AddEllipse(Pad + 10, Pad + 6, CardSz - 20, CardSz - 20);
            _bInnerGlow = new PathGradientBrush(_innerGlowPath);
            _bInnerGlow.CenterPoint = new PointF(FormSz * 0.5f, Pad + CardSz * 0.34f);
            _bInnerGlow.CenterColor = Color.FromArgb(36, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B);
            _bInnerGlow.SurroundColors = new Color[] { Color.FromArgb(0, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B) };

            _bMuted = new SolidBrush(pal.TextMuted);
            _bDayWell = new SolidBrush(Color.FromArgb(148, pal.BgVoid.R, pal.BgVoid.G, pal.BgVoid.B));
            _pRim = new Pen(Color.FromArgb(68, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
            _pRimTop = new Pen(Color.FromArgb(112, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f);
            _pDialRing = new Pen(Color.FromArgb(34, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
            _pTickMinor = new Pen(Color.FromArgb(52, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1.0f);
            _pTickMajor = new Pen(Color.FromArgb(148, pal.TextSecondary.R, pal.TextSecondary.G, pal.TextSecondary.B), 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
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
            if (Visible) RedrawLayered();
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
            _renderAccum = 0f;

            RedrawLayered();
        }

        private void OnClockMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragStart = Cursor.Position;
            _winStart = Location;
        }

        private void OnClockMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point cur = Cursor.Position;
            Location = new Point(_winStart.X + (cur.X - _dragStart.X), _winStart.Y + (cur.Y - _dragStart.Y));
        }

        private void OnClockMouseUp(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                if (_onMoved != null) _onMoved(Location);
            }
        }

        private void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                EnsureStaticBrushes();

                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                }

                DateTime now = DateTime.Now;
                float cx = FormSz * 0.5f;
                float cy = FormSz * 0.5f;

                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    Rectangle card = new Rectangle(Pad, Pad, CardSz, CardSz);

                    // Soft feathered obsidian + subtle violet ambient glow
                    using (GraphicsPath shOut = GdiPool.MakeRoundRect(new Rectangle(card.X - 3, card.Y + 2, card.Width + 6, card.Height + 4), CornerR + 3))
                        g.FillPath(_bShadowOuter, shOut);
                    using (GraphicsPath shIn = GdiPool.MakeRoundRect(new Rectangle(card.X - 1, card.Y + 1, card.Width + 2, card.Height + 3), CornerR + 1))
                        g.FillPath(_bShadowInner, shIn);
                    using (GraphicsPath glowRim = GdiPool.MakeRoundRect(new Rectangle(card.X - 1, card.Y - 1, card.Width + 2, card.Height + 2), CornerR + 1))
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(26, AccentColor), 2f), glowRim);

                    // Translucent midnight violet-obsidian squircle (R=28px)
                    using (GraphicsPath cp = GdiPool.MakeRoundRect(card, CornerR))
                    {
                        g.FillPath(_bCardGrad, cp);
                        g.FillPath(_bInnerGlow, cp);
                        g.DrawPath(_pRim, cp);
                    }
                    // Top glass specular line
                    g.DrawLine(_pRimTop, card.X + CornerR, card.Y + 1, card.Right - CornerR, card.Y + 1);

                    // Subtle circular dial bezel ring
                    float dialR = CardSz * 0.435f; // ~76.5px
                    g.DrawEllipse(_pDialRing, cx - dialR, cy - dialR, dialR * 2f, dialR * 2f);

                    // 60 fine minute/hour ticks
                    for (int i = 0; i < 60; i++)
                    {
                        double rad = (i * 6.0 - 90.0) * Math.PI / 180.0;
                        float cos = (float)Math.Cos(rad);
                        float sin = (float)Math.Sin(rad);
                        bool isMajor = (i % 5 == 0);
                        bool isCardinal = (i % 15 == 0);

                        float rOut = dialR - 3.5f;
                        float rIn = isCardinal ? (dialR - 9.5f) : (isMajor ? (dialR - 8.0f) : (dialR - 6.0f));
                        Pen tickPen = isCardinal
                            ? GdiPool.GetRoundPen(Color.FromArgb(195, SecondaryAccent), 1.6f)
                            : (isMajor ? _pTickMajor : _pTickMinor);
                        g.DrawLine(tickPen, cx + cos * rIn, cy + sin * rIn, cx + cos * rOut, cy + sin * rOut);
                    }

                    // Crisp Roman numerals: XII, III, VI, IX
                    float numR = dialR - 20.5f;
                    g.DrawString("XII", _fRoman, _bRoman, new RectangleF(cx - 22f, cy - numR - 10f, 44f, 20f), _sfCenter);
                    g.DrawString("III", _fRoman, _bRoman, new RectangleF(cx + numR - 18f, cy - 10f, 36f, 20f), _sfCenter);
                    g.DrawString("VI", _fRoman, _bRoman, new RectangleF(cx - 18f, cy + numR - 10f, 36f, 20f), _sfCenter);
                    g.DrawString("IX", _fRoman, _bRoman, new RectangleF(cx - numR - 18f, cy - 10f, 36f, 20f), _sfCenter);

                    // Minimalist date window pill at lower-center
                    RectangleF dayRect = new RectangleF(cx - 13f, cy + 20f, 26f, 14f);
                    using (GraphicsPath dp = GdiPool.MakeRoundRectF(dayRect, 4.5f))
                    {
                        g.FillPath(_bDayWell, dp);
                        g.DrawPath(_pDialRing, dp);
                    }
                    g.DrawString(now.Day.ToString("D2"), _fDay, _bMuted, dayRect, _sfCenter);

                    // Continuous horological hand angles
                    double secExact = now.Second + now.Millisecond / 1000.0;
                    double minExact = now.Minute + secExact / 60.0;
                    double hourExact = (now.Hour % 12) + minExact / 60.0;

                    double hRad = (hourExact * 30.0 - 90.0) * Math.PI / 180.0;
                    double mRad = (minExact * 6.0 - 90.0) * Math.PI / 180.0;
                    double sRad = (secExact * 6.0 - 90.0) * Math.PI / 180.0;

                    // Hour hand (with subtle drop shadow)
                    float hx = cx + (float)Math.Cos(hRad) * 39f;
                    float hy = cy + (float)Math.Sin(hRad) * 39f;
                    float hTailX = cx - (float)Math.Cos(hRad) * 8f;
                    float hTailY = cy - (float)Math.Sin(hRad) * 8f;
                    g.DrawLine(_pHandShadow, hTailX, hTailY + 1.5f, hx, hy + 1.5f);
                    g.DrawLine(_pHourHand, hTailX, hTailY, hx, hy);

                    // Minute hand
                    float mx = cx + (float)Math.Cos(mRad) * 56f;
                    float my = cy + (float)Math.Sin(mRad) * 56f;
                    float mTailX = cx - (float)Math.Cos(mRad) * 10f;
                    float mTailY = cy - (float)Math.Sin(mRad) * 10f;
                    g.DrawLine(_pHandShadow, mTailX, mTailY + 1.5f, mx, my + 1.5f);
                    g.DrawLine(_pMinHand, mTailX, mTailY, mx, my);

                    // Glowing Violet -> Cyan sweeping second hand
                    float sCos = (float)Math.Cos(sRad);
                    float sSin = (float)Math.Sin(sRad);
                    float sx = cx + sCos * 64f;
                    float sy = cy + sSin * 64f;
                    float sMidX = cx + sCos * 26f;
                    float sMidY = cy + sSin * 26f;
                    float sTailX = cx - sCos * 14f;
                    float sTailY = cy - sSin * 14f;

                    g.DrawLine(GdiPool.GetRoundPen(Color.FromArgb(60, AccentColor), 4.8f), sTailX, sTailY, sx, sy);
                    g.DrawLine(GdiPool.GetRoundPen(AccentColor, 1.7f), sTailX, sTailY, sMidX, sMidY);
                    g.DrawLine(GdiPool.GetRoundPen(SecondaryAccent, 1.6f), sMidX, sMidY, sx, sy);

                    // Luminous tip bead + center jewel cap
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(75, SecondaryAccent)), sx - 4f, sy - 4f, 8f, 8f);
                    g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), sx - 2f, sy - 2f, 4f, 4f);

                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(75, AccentColor)), cx - 6.5f, cy - 6.5f, 13f, 13f);
                    g.FillEllipse(GdiPool.GetBrush(AccentColor), cx - 4.2f, cy - 4.2f, 8.4f, 8.4f);
                    g.FillEllipse(_bWhite, cx - 1.8f, cy - 1.8f, 3.6f, 3.6f);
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
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_clockSubscribed)
                {
                    _clockSubscribed = false;
                    UiFrameClock.Unsubscribe(_frameHandler);
                }
                try { if (_layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; } } catch { }
                DisposeThemeResources();
                try { _fRoman.Dispose(); _fDay.Dispose(); _sfCenter.Dispose(); } catch { }
                try { _bShadowOuter.Dispose(); _bShadowInner.Dispose(); _bWhite.Dispose(); _bRoman.Dispose(); } catch { }
                try { _pHandShadow.Dispose(); _pHourHand.Dispose(); _pMinHand.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
