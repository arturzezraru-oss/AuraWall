using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// AuraWall Cockpit Telemetry Desktop Widget (248x154) — midnight violet-obsidian
    /// translucent glass card (R=24px) rendered via smooth per-pixel alpha UpdateLayeredWindow
    /// (zero TransparencyKey jaggies), featuring dual circular CPU & RAM cockpit dials driven by
    /// Spring1D.Fluid physics with glowing Violet -> Cyan 240-degree sweep arcs, a sleek tabular
    /// weather + live network strip, drag-anywhere positioning, and true 0% CPU when idle/fullscreen.
    /// </summary>
    public class CockpitTelemetryWidgetForm : Form
    {
        private const int FormW = 248;
        private const int FormH = 154;
        private const int Pad = 6;
        private const int CardW = FormW - Pad * 2; // 236
        private const int CardH = FormH - Pad * 2; // 142
        private const int CornerR = 24;

        private const float DialStartDeg = 150f;
        private const float DialSweepDeg = 240f;
        private const float DialBezelR = 43f;
        private const float DialArcR = 34f;

        public Color AccentColor = Color.FromArgb(139, 92, 246);     // Electric Violet #8B5CF6
        public Color SecondaryAccent = Color.FromArgb(56, 189, 248); // Electric Cyan #38BDF8

        private readonly Action<Point> _onMoved;
        private readonly Action<float> _frameHandler;
        private bool _clockSubscribed = false;
        private bool _pausedForFs = false;

        private readonly Spring1D _cpuSpring = Spring1D.Fluid(0f);
        private readonly Spring1D _ramSpring = Spring1D.Fluid(0f);

        private int _cpuPct = 0;
        private int _ramPct = 0;
        private string _weatherShort = "--";
        private string _netShort = "0 KB/s";

        private bool _dragging = false;
        private Point _dragStart;
        private Point _winStart;

        private Bitmap _layerBmp;

        // Cached GDI+ resources (zero per-frame heap allocations)
        private readonly Font _fPct = new Font("Segoe UI Semibold", 13.8f, FontStyle.Bold);
        private readonly Font _fLabel = new Font("Consolas", 7.3f, FontStyle.Bold);
        private readonly Font _fStrip = new Font("Consolas", 7.6f, FontStyle.Regular);

        private readonly StringFormat _sfCenter = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };
        private readonly StringFormat _sfLeft = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        private readonly StringFormat _sfRight = new StringFormat
        {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        private LinearGradientBrush _bCardGrad;
        private PathGradientBrush _bInnerGlow;
        private GraphicsPath _innerGlowPath;

        private Color _cachedA1 = Color.Empty;
        private Color _cachedA2 = Color.Empty;
        private int _cachedThemeVer = -1;
        private LinearGradientBrush _bLeftArcGrad;
        private LinearGradientBrush _bRightArcGrad;
        private Pen _pLeftArc;
        private Pen _pRightArc;
        private Pen _pArcGlow;

        private readonly SolidBrush _bShadowOuter = new SolidBrush(Color.FromArgb(30, 4, 3, 12));
        private readonly SolidBrush _bShadowInner = new SolidBrush(Color.FromArgb(58, 5, 4, 16));
        private SolidBrush _bDialWell;
        private SolidBrush _bStripWell;
        private readonly SolidBrush _bWhite = new SolidBrush(Color.FromArgb(246, 245, 255));
        private SolidBrush _bMuted;
        private SolidBrush _bNetText;

        private Pen _pRim;
        private Pen _pRimTop;
        private Pen _pDialBezel;
        private Pen _pDialTick;
        private Pen _pTrackArc;
        private Pen _pStripBorder;
        private Pen _pDivider;

        public CockpitTelemetryWidgetForm()
            : this(null)
        {
        }

        public CockpitTelemetryWidgetForm(Action<Point> onMoved)
        {
            _onMoved = onMoved;
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            SecondaryAccent = pal.Secondary;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(FormW, FormH);
            Cursor = Cursors.SizeAll;

            _frameHandler = new Action<float>(OnFrame);

            MouseDown += OnWidgetMouseDown;
            MouseMove += OnWidgetMouseMove;
            MouseUp += OnWidgetMouseUp;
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

        public void UpdateTelemetry(int cpuPct, int ramPct, string weatherShort, string netShort)
        {
            int cCpu = Math.Max(0, Math.Min(100, cpuPct));
            int cRam = Math.Max(0, Math.Min(100, ramPct));
            string wStr = string.IsNullOrWhiteSpace(weatherShort) ? "--" : weatherShort.Trim();
            string nStr = string.IsNullOrWhiteSpace(netShort) ? "0 KB/s" : netShort.Trim();

            bool textChanged = !string.Equals(_weatherShort, wStr, StringComparison.Ordinal) ||
                               !string.Equals(_netShort, nStr, StringComparison.Ordinal);
            bool pctChanged = (cCpu != _cpuPct || cRam != _ramPct);
            bool accentChanged = (_cachedA1 != AccentColor || _cachedA2 != SecondaryAccent || _cachedThemeVer != AuraTheme.Version);

            _cpuPct = cCpu;
            _ramPct = cRam;
            _weatherShort = wStr;
            _netShort = nStr;

            _cpuSpring.Target = cCpu / 100f;
            _ramSpring.Target = cRam / 100f;

            if (IsDisposed || !Visible || _pausedForFs)
            {
                return;
            }

            if (!_cpuSpring.IsSettled || !_ramSpring.IsSettled)
            {
                EnsureClockSubscribed();
            }
            else if (textChanged || pctChanged || accentChanged)
            {
                RedrawLayered();
            }
        }

        public void SetPausedForFullscreen(bool paused)
        {
            if (_pausedForFs == paused) return;
            _pausedForFs = paused;
            if (_pausedForFs)
            {
                UnsubscribeClock();
            }
            else if (Visible && !IsDisposed)
            {
                if (!_cpuSpring.IsSettled || !_ramSpring.IsSettled)
                {
                    EnsureClockSubscribed();
                }
                else
                {
                    RedrawLayered();
                }
            }
        }

        private void EnsureClockSubscribed()
        {
            if (!_clockSubscribed && !IsDisposed && Visible && !_pausedForFs)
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
                UnsubscribeClock();
                return;
            }
            RedrawLayered();
            if (!_pausedForFs && (!_cpuSpring.IsSettled || !_ramSpring.IsSettled))
            {
                EnsureClockSubscribed();
            }
        }

        private void OnFrame(float dt)
        {
            if (IsDisposed || !Visible || _pausedForFs)
            {
                UnsubscribeClock();
                return;
            }

            bool cpuMoving = _cpuSpring.Step(dt);
            bool ramMoving = _ramSpring.Step(dt);

            RedrawLayered();

            if (!cpuMoving && !ramMoving)
            {
                // Springs fully settled -> auto-unsubscribe for true 0% CPU when idle
                UnsubscribeClock();
            }
        }

        private void OnWidgetMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragStart = Cursor.Position;
            _winStart = Location;
        }

        private void OnWidgetMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point cur = Cursor.Position;
            Location = new Point(_winStart.X + (cur.X - _dragStart.X), _winStart.Y + (cur.Y - _dragStart.Y));
        }

        private void OnWidgetMouseUp(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                if (_onMoved != null) _onMoved(Location);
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
            try { if (_bDialWell != null) { _bDialWell.Dispose(); _bDialWell = null; } } catch { }
            try { if (_bStripWell != null) { _bStripWell.Dispose(); _bStripWell = null; } } catch { }
            try { if (_bMuted != null) { _bMuted.Dispose(); _bMuted = null; } } catch { }
            try { if (_bNetText != null) { _bNetText.Dispose(); _bNetText = null; } } catch { }
            try { if (_pRim != null) { _pRim.Dispose(); _pRim = null; } } catch { }
            try { if (_pRimTop != null) { _pRimTop.Dispose(); _pRimTop = null; } } catch { }
            try { if (_pDialBezel != null) { _pDialBezel.Dispose(); _pDialBezel = null; } } catch { }
            try { if (_pDialTick != null) { _pDialTick.Dispose(); _pDialTick = null; } } catch { }
            try { if (_pTrackArc != null) { _pTrackArc.Dispose(); _pTrackArc = null; } } catch { }
            try { if (_pStripBorder != null) { _pStripBorder.Dispose(); _pStripBorder = null; } } catch { }
            try { if (_pDivider != null) { _pDivider.Dispose(); _pDivider = null; } } catch { }
        }

        private void EnsureGdiResources()
        {
            int ver = AuraTheme.Version;
            bool themeDirty = (_cachedThemeVer != ver || _bCardGrad == null);
            bool accentDirty = (_cachedA1 != AccentColor || _cachedA2 != SecondaryAccent || _pLeftArc == null);
            if (!themeDirty && !accentDirty)
                return;

            if (themeDirty)
            {
                _cachedThemeVer = ver;
                DisposeThemeResources();
                AuraThemePalette pal = AuraTheme.Current;

                Rectangle card = new Rectangle(Pad, Pad, CardW, CardH);
                _bCardGrad = new LinearGradientBrush(
                    card,
                    Color.FromArgb(224, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(232, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    105f);

                _innerGlowPath = new GraphicsPath();
                _innerGlowPath.AddEllipse(Pad + 12, Pad - 14, CardW - 24, CardH);
                _bInnerGlow = new PathGradientBrush(_innerGlowPath);
                _bInnerGlow.CenterPoint = new PointF(FormW * 0.5f, Pad + 24f);
                _bInnerGlow.CenterColor = Color.FromArgb(30, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B);
                _bInnerGlow.SurroundColors = new Color[] { Color.FromArgb(0, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B) };

                _bDialWell = new SolidBrush(Color.FromArgb(152, pal.BgVoid.R, pal.BgVoid.G, pal.BgVoid.B));
                _bStripWell = new SolidBrush(Color.FromArgb(146, pal.BgVoid.R, pal.BgVoid.G, pal.BgVoid.B));
                _bMuted = new SolidBrush(pal.TextMuted);
                _bNetText = new SolidBrush(pal.TextSecondary);

                _pRim = new Pen(Color.FromArgb(68, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pRimTop = new Pen(Color.FromArgb(114, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1f);
                _pDialBezel = new Pen(Color.FromArgb(38, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pDialTick = new Pen(Color.FromArgb(56, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pTrackArc = new Pen(Color.FromArgb(46, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 6.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                _pStripBorder = new Pen(Color.FromArgb(36, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
                _pDivider = new Pen(Color.FromArgb(44, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1f);
            }

            if (accentDirty || themeDirty)
            {
                _cachedA1 = AccentColor;
                _cachedA2 = SecondaryAccent;
                DisposeAccentResources();

                float cy = Pad + 55f;
                float leftCx = Pad + 63f;
                float rightCx = Pad + CardW - 63f;

                RectangleF leftBox = new RectangleF(leftCx - DialArcR - 4f, cy - DialArcR - 4f, (DialArcR + 4f) * 2f, (DialArcR + 4f) * 2f);
                RectangleF rightBox = new RectangleF(rightCx - DialArcR - 4f, cy - DialArcR - 4f, (DialArcR + 4f) * 2f, (DialArcR + 4f) * 2f);

                _bLeftArcGrad = new LinearGradientBrush(leftBox, AccentColor, SecondaryAccent, 18f);
                _bRightArcGrad = new LinearGradientBrush(rightBox, AccentColor, SecondaryAccent, 18f);

                _pLeftArc = new Pen(_bLeftArcGrad, 6.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                _pRightArc = new Pen(_bRightArcGrad, 6.2f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                _pArcGlow = new Pen(Color.FromArgb(52, AccentColor), 10.6f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
            }
        }

        private void DisposeAccentResources()
        {
            try { if (_pLeftArc != null) { _pLeftArc.Dispose(); _pLeftArc = null; } } catch { }
            try { if (_pRightArc != null) { _pRightArc.Dispose(); _pRightArc = null; } } catch { }
            try { if (_pArcGlow != null) { _pArcGlow.Dispose(); _pArcGlow = null; } } catch { }
            try { if (_bLeftArcGrad != null) { _bLeftArcGrad.Dispose(); _bLeftArcGrad = null; } } catch { }
            try { if (_bRightArcGrad != null) { _bRightArcGrad.Dispose(); _bRightArcGrad = null; } } catch { }
        }

        private void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                EnsureGdiResources();

                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                }

                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    Rectangle card = new Rectangle(Pad, Pad, CardW, CardH);

                    // Soft feathered outer shadow + subtle violet ambient halo
                    using (GraphicsPath shOut = GdiPool.MakeRoundRect(new Rectangle(card.X - 3, card.Y + 2, card.Width + 6, card.Height + 4), CornerR + 3))
                        g.FillPath(_bShadowOuter, shOut);
                    using (GraphicsPath shIn = GdiPool.MakeRoundRect(new Rectangle(card.X - 1, card.Y + 1, card.Width + 2, card.Height + 3), CornerR + 1))
                        g.FillPath(_bShadowInner, shIn);
                    using (GraphicsPath glowRim = GdiPool.MakeRoundRect(new Rectangle(card.X - 1, card.Y - 1, card.Width + 2, card.Height + 2), CornerR + 1))
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(28, AccentColor), 2f), glowRim);

                    // Midnight Violet-Obsidian translucent rounded card (R=24px)
                    using (GraphicsPath cp = GdiPool.MakeRoundRect(card, CornerR))
                    {
                        g.FillPath(_bCardGrad, cp);
                        g.FillPath(_bInnerGlow, cp);
                        g.DrawPath(_pRim, cp);
                    }
                    // Luminous top specular glass rim
                    g.DrawLine(_pRimTop, card.X + CornerR, card.Y + 1, card.Right - CornerR, card.Y + 1);

                    // Dual circular cockpit telemetry dials: CPU (left) & RAM (right)
                    float cy = card.Y + 55f;
                    float leftCx = card.X + 63f;
                    float rightCx = card.Right - 63f;

                    float cpuFrac = MotionCurves.Clamp01(_cpuSpring.Value);
                    float ramFrac = MotionCurves.Clamp01(_ramSpring.Value);
                    int cpuDisp = _cpuSpring.IsSettled ? _cpuPct : (int)Math.Round(cpuFrac * 100f);
                    int ramDisp = _ramSpring.IsSettled ? _ramPct : (int)Math.Round(ramFrac * 100f);

                    DrawCockpitDial(g, leftCx, cy, cpuFrac, cpuDisp, "CPU", _pLeftArc);
                    DrawCockpitDial(g, rightCx, cy, ramFrac, ramDisp, "RAM", _pRightArc);

                    // Bottom sleek telemetry strip (weather on left, live network speed on right)
                    Rectangle strip = new Rectangle(card.X + 12, card.Bottom - 31, card.Width - 24, 22);
                    using (GraphicsPath sp = GdiPool.MakeRoundRect(strip, 10))
                    {
                        g.FillPath(_bStripWell, sp);
                        g.DrawPath(_pStripBorder, sp);
                    }

                    int midX = strip.X + strip.Width / 2;
                    g.DrawLine(_pDivider, midX, strip.Y + 5, midX, strip.Bottom - 5);

                    // Left: Weather with subtle cyan status pip
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(70, SecondaryAccent)), strip.X + 6, strip.Y + 7, 8, 8);
                    g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), strip.X + 8, strip.Y + 9, 4, 4);
                    RectangleF weatherRect = new RectangleF(strip.X + 16, strip.Y + 1, (midX - strip.X) - 20, strip.Height - 2);
                    g.DrawString(_weatherShort, _fStrip, _bWhite, weatherRect, _sfLeft);

                    // Right: Live network speed right-aligned in tabular Consolas
                    RectangleF netRect = new RectangleF(midX + 6, strip.Y + 1, (strip.Right - midX) - 14, strip.Height - 2);
                    g.DrawString(_netShort, _fStrip, _bNetText, netRect, _sfRight);
                }

                // Present via UpdateLayeredWindow (smooth per-pixel alpha)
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
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION
                    {
                        BlendOp = 0,
                        BlendFlags = 0,
                        SourceConstantAlpha = 255,
                        AlphaFormat = 1
                    };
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

        private void DrawCockpitDial(Graphics g, float cx, float cy, float frac, int pctValue, string label, Pen activeArcPen)
        {
            // Dark recessed dial well + delicate outer bezel ring
            g.FillEllipse(_bDialWell, cx - DialBezelR, cy - DialBezelR, DialBezelR * 2f, DialBezelR * 2f);
            g.DrawEllipse(_pDialBezel, cx - DialBezelR, cy - DialBezelR, DialBezelR * 2f, DialBezelR * 2f);

            // 9 crisp micro cockpit calibration ticks along the 240-degree sweep perimeter
            for (int i = 0; i <= 8; i++)
            {
                double rad = (DialStartDeg + i * (DialSweepDeg / 8f)) * Math.PI / 180.0;
                float cos = (float)Math.Cos(rad);
                float sin = (float)Math.Sin(rad);
                g.DrawLine(_pDialTick, cx + cos * 39.2f, cy + sin * 39.2f, cx + cos * 41.2f, cy + sin * 41.2f);
            }

            // Recessed 240-degree background track
            RectangleF arcRect = new RectangleF(cx - DialArcR, cy - DialArcR, DialArcR * 2f, DialArcR * 2f);
            g.DrawArc(_pTrackArc, arcRect, DialStartDeg, DialSweepDeg);

            // Glowing Violet -> Cyan active sweep arc + luminous endpoint dot
            float sweep = DialSweepDeg * frac;
            if (sweep > 0.6f)
            {
                g.DrawArc(_pArcGlow, arcRect, DialStartDeg, sweep);
                g.DrawArc(activeArcPen, arcRect, DialStartDeg, sweep);

                double endRad = (DialStartDeg + sweep) * Math.PI / 180.0;
                float tipX = cx + (float)Math.Cos(endRad) * DialArcR;
                float tipY = cy + (float)Math.Sin(endRad) * DialArcR;

                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(88, SecondaryAccent)), tipX - 6.5f, tipY - 6.5f, 13f, 13f);
                g.FillEllipse(GdiPool.GetBrush(SecondaryAccent), tipX - 3.6f, tipY - 3.6f, 7.2f, 7.2f);
                g.FillEllipse(_bWhite, tipX - 1.8f, tipY - 1.8f, 3.6f, 3.6f);
            }
            else
            {
                // Subtle origin pip at 0%
                double startRad = DialStartDeg * Math.PI / 180.0;
                float sx = cx + (float)Math.Cos(startRad) * DialArcR;
                float sy = cy + (float)Math.Sin(startRad) * DialArcR;
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(145, AccentColor)), sx - 2.6f, sy - 2.6f, 5.2f, 5.2f);
            }

            // Crisp centered bold percentage & muted uppercase label
            string pctText = pctValue.ToString() + "%";
            g.DrawString(pctText, _fPct, _bWhite, new RectangleF(cx - 30f, cy - 15f, 60f, 24f), _sfCenter);
            g.DrawString(label, _fLabel, _bMuted, new RectangleF(cx - 24f, cy + 12f, 48f, 14f), _sfCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnsubscribeClock();
                DisposeAccentResources();
                DisposeThemeResources();
                try { if (_layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; } } catch { }
                try { _fPct.Dispose(); _fLabel.Dispose(); _fStrip.Dispose(); } catch { }
                try { _sfCenter.Dispose(); _sfLeft.Dispose(); _sfRight.Dispose(); } catch { }
                try { _bShadowOuter.Dispose(); _bShadowInner.Dispose(); _bWhite.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
