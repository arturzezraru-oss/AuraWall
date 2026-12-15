using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AuraWall
{
    internal static class ShellNative
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        public static void ApplyWin11Glass(IntPtr hwnd, bool rounded)
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
                int corner = rounded ? 2 : 0; // DWMWCP_ROUND = 2
                DwmSetWindowAttribute(hwnd, 33, ref corner, sizeof(int));
                int backdrop = 3; // TransientWindow / Acrylic
                DwmSetWindowAttribute(hwnd, 38, ref backdrop, sizeof(int));
            }
            catch { }
        }
    }

    public class FenceForm : Form
    {
        public DesktopContainer Config { get; private set; }
        private readonly Action _onChanged;
        private Panel _header;
        private Label _titleLbl;
        private Button _rollBtn;
        private FlowLayoutPanel _tabBar;
        private FlowLayoutPanel _bodyPanel;
        private FileSystemWatcher _watcher;
        private int _expandedHeight;
        private bool _resizing;
        private Point _resizeStart;
        private Size _sizeStart;

        public FenceForm(DesktopContainer cfg, Action onChanged)
        {
            Config = cfg;
            _onChanged = onChanged;
            _expandedHeight = Math.Max(140, cfg.Height);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(10, 15, 28);
            ForeColor = Color.FromArgb(241, 245, 249);
            Opacity = Math.Max(0.25, Math.Min(0.96, cfg.Opacity / 100.0));
            Bounds = new Rectangle(cfg.X, cfg.Y, Math.Max(200, cfg.Width), cfg.RolledUp ? 36 : _expandedHeight);

            BuildUi();
            RefreshItems();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, true);
        }

        private void BuildUi()
        {
            _header = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(16, 24, 44), Cursor = Cursors.SizeAll };
            _titleLbl = new Label
            {
                Text = Config.Title ?? "Container",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(224, 242, 254)
            };
            _rollBtn = new Button
            {
                Text = Config.RolledUp ? "▸" : "▾",
                Dock = DockStyle.Right,
                Width = 34,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(148, 163, 184),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _rollBtn.FlatAppearance.BorderSize = 0;
            _rollBtn.Click += delegate { ToggleRollUp(); };

            MouseEventHandler dragHandler = delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ShellNative.ReleaseCapture();
                    ShellNative.SendMessage(this.Handle, 0xA1, 2, 0);
                    Config.X = this.Left;
                    Config.Y = this.Top;
                    if (_onChanged != null) _onChanged();
                }
            };
            EventHandler dblHandler = delegate { ToggleRollUp(); };
            _titleLbl.MouseDown += dragHandler;
            _titleLbl.DoubleClick += dblHandler;
            _header.MouseDown += dragHandler;
            _header.DoubleClick += dblHandler;

            _header.Controls.Add(_titleLbl);
            _header.Controls.Add(_rollBtn);

            _tabBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.FromArgb(13, 19, 36),
                Padding = new Padding(6, 2, 6, 2),
                WrapContents = false,
                AutoScroll = true
            };

            _bodyPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(10, 15, 28)
            };

            Label grip = new Label
            {
                Text = "◢",
                Size = new Size(16, 16),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Location = new Point(this.Width - 16, this.Height - 16),
                ForeColor = Color.FromArgb(90, 56, 189, 248),
                Cursor = Cursors.SizeNWSE,
                TextAlign = ContentAlignment.BottomRight
            };
            grip.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && !Config.RolledUp)
                {
                    _resizing = true;
                    _resizeStart = Cursor.Position;
                    _sizeStart = this.Size;
                }
            };
            grip.MouseMove += delegate
            {
                if (_resizing)
                {
                    Point cur = Cursor.Position;
                    int nw = Math.Max(220, _sizeStart.Width + (cur.X - _resizeStart.X));
                    int nh = Math.Max(140, _sizeStart.Height + (cur.Y - _resizeStart.Y));
                    this.Size = new Size(nw, nh);
                    _expandedHeight = nh;
                }
            };
            grip.MouseUp += delegate
            {
                if (_resizing)
                {
                    _resizing = false;
                    Config.Width = this.Width;
                    Config.Height = _expandedHeight;
                    if (_onChanged != null) _onChanged();
                }
            };

            Controls.Add(_bodyPanel);
            Controls.Add(_tabBar);
            Controls.Add(_header);
            Controls.Add(grip);
            grip.BringToFront();

            ApplyRollState();
        }

        private void ToggleRollUp()
        {
            Config.RolledUp = !Config.RolledUp;
            ApplyRollState();
            if (_onChanged != null) _onChanged();
        }

        private void ApplyRollState()
        {
            _rollBtn.Text = Config.RolledUp ? "▸" : "▾";
            _tabBar.Visible = !Config.RolledUp && Config.Tabs != null && Config.Tabs.Count > 1;
            _bodyPanel.Visible = !Config.RolledUp;
            this.Height = Config.RolledUp ? 36 : _expandedHeight;
        }

        public void SyncFromConfig()
        {
            _titleLbl.Text = Config.Title ?? "Container";
            Opacity = Math.Max(0.25, Math.Min(0.96, Config.Opacity / 100.0));
            _expandedHeight = Math.Max(140, Config.Height);
            this.Bounds = new Rectangle(Config.X, Config.Y, Math.Max(200, Config.Width), Config.RolledUp ? 36 : _expandedHeight);
            ApplyRollState();
            RefreshItems();
        }

        public void RefreshItems()
        {
            _tabBar.Controls.Clear();
            _bodyPanel.Controls.Clear();
            if (Config.Tabs == null || Config.Tabs.Count == 0)
            {
                Config.Tabs = new List<ContainerTab> { new ContainerTab { Title = "Основная", Mode = "manual" } };
                Config.ActiveTabId = Config.Tabs[0].Id;
            }
            ContainerTab activeTab = Config.Tabs.FirstOrDefault(t => t.Id == Config.ActiveTabId) ?? Config.Tabs[0];
            Config.ActiveTabId = activeTab.Id;
            _tabBar.Visible = !Config.RolledUp && Config.Tabs.Count > 1;

            foreach (ContainerTab t in Config.Tabs)
            {
                ContainerTab tabRef = t;
                Button tb = new Button
                {
                    Text = t.Title,
                    AutoSize = true,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8f, t.Id == activeTab.Id ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = t.Id == activeTab.Id ? Color.FromArgb(56, 189, 248) : Color.FromArgb(148, 163, 184),
                    BackColor = t.Id == activeTab.Id ? Color.FromArgb(24, 38, 68) : Color.Transparent,
                    Margin = new Padding(2, 0, 2, 0),
                    Padding = new Padding(6, 1, 6, 1),
                    Cursor = Cursors.Hand
                };
                tb.FlatAppearance.BorderSize = 0;
                tb.Click += delegate { Config.ActiveTabId = tabRef.Id; RefreshItems(); };
                _tabBar.Controls.Add(tb);
            }

            List<string> paths = new List<string>();
            if (activeTab.Mode == "portal" && !string.IsNullOrEmpty(activeTab.PortalPath) && Directory.Exists(activeTab.PortalPath))
            {
                SetupWatcher(activeTab.PortalPath);
                try
                {
                    paths.AddRange(Directory.GetDirectories(activeTab.PortalPath).Take(16));
                    paths.AddRange(Directory.GetFiles(activeTab.PortalPath).Take(32));
                }
                catch { }
            }
            else
            {
                ClearWatcher();
                if (activeTab.Items != null) paths.AddRange(activeTab.Items);
            }

            int icoSz = Math.Max(28, Math.Min(64, Config.IconSize));
            foreach (string p in paths)
            {
                string targetPath = p;
                Button tile = new Button
                {
                    Size = new Size(icoSz + 36, icoSz + 34),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(15, 22, 40),
                    ForeColor = Color.FromArgb(226, 232, 240),
                    Font = new Font("Segoe UI", 7.5f),
                    TextAlign = ContentAlignment.BottomCenter,
                    ImageAlign = ContentAlignment.TopCenter,
                    Margin = new Padding(4),
                    Cursor = Cursors.Hand,
                    Text = TruncateName(Path.GetFileName(targetPath), 13)
                };
                tile.FlatAppearance.BorderColor = Color.FromArgb(30, 56, 189, 248);
                tile.FlatAppearance.BorderSize = 1;
                try
                {
                    if (File.Exists(targetPath))
                    {
                        using (Icon ic = Icon.ExtractAssociatedIcon(targetPath))
                        {
                            if (ic != null) tile.Image = new Bitmap(ic.ToBitmap(), new Size(icoSz - 8, icoSz - 8));
                        }
                    }
                    else if (Directory.Exists(targetPath))
                    {
                        tile.Text = "📁 " + tile.Text;
                    }
                }
                catch { }
                tile.Click += delegate
                {
                    try { Process.Start(new ProcessStartInfo { FileName = targetPath, UseShellExecute = true }); } catch { }
                };
                _bodyPanel.Controls.Add(tile);
            }
        }

        private static string TruncateName(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= max ? s : (s.Substring(0, max - 1) + "…");
        }

        private void SetupWatcher(string dir)
        {
            try
            {
                if (_watcher != null && string.Equals(_watcher.Path, dir, StringComparison.OrdinalIgnoreCase)) return;
                ClearWatcher();
                _watcher = new FileSystemWatcher(dir) { EnableRaisingEvents = true, IncludeSubdirectories = false };
                FileSystemEventHandler h = delegate
                {
                    try { if (!IsDisposed) BeginInvoke(new Action(delegate { RefreshItems(); })); } catch { }
                };
                _watcher.Created += h;
                _watcher.Deleted += h;
                _watcher.Renamed += delegate { try { if (!IsDisposed) BeginInvoke(new Action(delegate { RefreshItems(); })); } catch { } };
            }
            catch { }
        }

        private void ClearWatcher()
        {
            if (_watcher != null)
            {
                try { _watcher.EnableRaisingEvents = false; _watcher.Dispose(); } catch { }
                _watcher = null;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            ClearWatcher();
            base.OnFormClosing(e);
        }
    }

    public class ShellBarForm : Form
    {
        private bool _isTopBar;
        private DockConfig _dockCfg;
        private TopBarConfig _topCfg;
        private string _fg = "DESKTOP";
        private string _time = "--:--";
        private string _track = "Idle";
        private int _cpu;
        private int _ram;
        private int _bat = 100;

        private readonly List<RectangleF> _hitRects = new List<RectangleF>();
        private readonly List<string> _hitActions = new List<string>();
        private float[] _scales = new float[0];
        private int _hoverIdx = -1;
        private float? _ptrCoord;
        private Timer _animTimer;
        private ToolTip _tip;
        private int _lastTipIdx = -1;

        public event Action<string> OnShellMessage;

        public ShellBarForm(bool isTopBar)
        {
            _isTopBar = isTopBar;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(10, 16, 30);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            _tip = new ToolTip { InitialDelay = 200, ReshowDelay = 100 };
            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, true);
        }

        public void SetDockConfig(DockConfig dc)
        {
            _dockCfg = dc;
            int cnt = (dc != null && dc.Items != null) ? dc.Items.Count : 0;
            if (_scales.Length != cnt)
            {
                _scales = new float[cnt];
                for (int i = 0; i < cnt; i++) _scales[i] = 1f;
            }
            Invalidate();
        }

        public void SetTopBarConfig(TopBarConfig tb)
        {
            _topCfg = tb;
            Invalidate();
        }

        public void UpdateTelemetry(string fg, string time, string track, int cpu, int ram, int bat)
        {
            _fg = fg;
            _time = time;
            _track = track;
            _cpu = cpu;
            _ram = ram;
            _bat = bat;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isTopBar && _dockCfg != null)
            {
                bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
                _ptrCoord = vert ? e.Y : e.X;
                if (!_animTimer.Enabled) _animTimer.Start();
            }
            int found = -1;
            for (int i = 0; i < _hitRects.Count; i++)
            {
                if (_hitRects[i].Contains(e.Location)) { found = i; break; }
            }
            if (found != _hoverIdx)
            {
                _hoverIdx = found;
                Cursor = found >= 0 ? Cursors.Hand : Cursors.Default;
                if (!_isTopBar && _dockCfg != null && _dockCfg.Items != null)
                {
                    if (found >= 0 && found < _dockCfg.Items.Count && !_dockCfg.Items[found].IsSeparator)
                    {
                        if (_lastTipIdx != found)
                        {
                            _lastTipIdx = found;
                            _tip.SetToolTip(this, _dockCfg.Items[found].Title ?? "");
                        }
                    }
                    else
                    {
                        _lastTipIdx = -1;
                        _tip.SetToolTip(this, "");
                    }
                }
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _ptrCoord = null;
            _hoverIdx = -1;
            _lastTipIdx = -1;
            Cursor = Cursors.Default;
            if (!_isTopBar && !_animTimer.Enabled) _animTimer.Start();
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _hitRects.Count; i++)
            {
                if (_hitRects[i].Contains(e.Location) && i < _hitActions.Count && !string.IsNullOrEmpty(_hitActions[i]))
                {
                    if (OnShellMessage != null) OnShellMessage(_hitActions[i]);
                    break;
                }
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (_isTopBar || _dockCfg == null || _dockCfg.Items == null || _scales.Length == 0)
            {
                _animTimer.Stop();
                return;
            }
            bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
            double maxMag = Math.Max(1.0, Math.Min(2.0, _dockCfg.Magnification));
            double rad = Math.Max(40, _dockCfg.MagnifyRadius);
            bool more = false;
            for (int i = 0; i < _scales.Length; i++)
            {
                float tgt = 1f;
                if (_ptrCoord.HasValue && i < _hitRects.Count && !_dockCfg.Items[i].IsSeparator)
                {
                    RectangleF r = _hitRects[i];
                    float c = vert ? (r.Top + r.Height * 0.5f) : (r.Left + r.Width * 0.5f);
                    double d = Math.Abs(_ptrCoord.Value - c);
                    if (d < rad)
                    {
                        tgt = (float)(1.0 + (maxMag - 1.0) * 0.5 * (1.0 + Math.Cos(Math.PI * d / rad)));
                    }
                }
                float nxt = _scales[i] + (tgt - _scales[i]) * 0.25f;
                _scales[i] = nxt;
                if (Math.Abs(tgt - nxt) > 0.005f) more = true;
            }
            Invalidate();
            if (!more && !_ptrCoord.HasValue) _animTimer.Stop();
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            RectangleF full = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath bgPath = RoundedRect(full, _isTopBar ? 12f : 16f))
            using (SolidBrush bgBr = new SolidBrush(Color.FromArgb(230, 10, 16, 30)))
            using (Pen borderPen = new Pen(Color.FromArgb(48, 255, 255, 255), 1f))
            {
                g.FillPath(bgBr, bgPath);
                g.DrawPath(borderPen, bgPath);
            }

            _hitRects.Clear();
            _hitActions.Clear();

            if (_isTopBar) PaintTopBar(g);
            else PaintDock(g);
        }

        private void PaintDock(Graphics g)
        {
            if (_dockCfg == null || _dockCfg.Items == null || _dockCfg.Items.Count == 0) return;
            bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
            int baseSz = Math.Max(28, Math.Min(72, _dockCfg.IconSize));
            int gap = 10;
            Color accent = Color.FromArgb(56, 189, 248);
            try { if (!string.IsNullOrEmpty(_dockCfg.AccentColor)) accent = ColorTranslator.FromHtml(_dockCfg.AccentColor); } catch { }

            float totalLen = 0f;
            for (int i = 0; i < _dockCfg.Items.Count; i++)
            {
                totalLen += _dockCfg.Items[i].IsSeparator ? 10f : (baseSz + gap);
            }
            float cur = ((vert ? Height : Width) - totalLen) * 0.5f;
            if (cur < 8f) cur = 8f;

            using (Font iconFont = new Font("Segoe UI Emoji", Math.Max(13f, baseSz * 0.44f), FontStyle.Regular))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < _dockCfg.Items.Count; i++)
                {
                    DockItemConfig it = _dockCfg.Items[i];
                    if (it.IsSeparator)
                    {
                        RectangleF sr = vert
                            ? new RectangleF(Width * 0.25f, cur + 3f, Width * 0.5f, 2f)
                            : new RectangleF(cur + 4f, Height * 0.25f, 2f, Height * 0.5f);
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(55, 255, 255, 255))) g.FillRectangle(sb, sr);
                        _hitRects.Add(RectangleF.Empty);
                        _hitActions.Add("");
                        cur += 10f;
                        continue;
                    }

                    float sc = (i < _scales.Length) ? _scales[i] : 1f;
                    float sz = Math.Min((vert ? Width : Height) - 8f, baseSz * sc);
                    float x = vert ? (Width - sz) * 0.5f : cur + (baseSz - sz) * 0.5f;
                    float y = vert ? cur + (baseSz - sz) * 0.5f : (Height - sz) * 0.5f;
                    RectangleF ir = new RectangleF(x, y, sz, sz);
                    bool hov = (_hoverIdx == i);

                    using (GraphicsPath ip = RoundedRect(ir, 11f))
                    using (SolidBrush ib = new SolidBrush(hov ? Color.FromArgb(55, accent.R, accent.G, accent.B) : Color.FromArgb(22, 255, 255, 255)))
                    using (Pen ipen = new Pen(hov ? accent : Color.FromArgb(38, 255, 255, 255), hov ? 1.5f : 1f))
                    {
                        g.FillPath(ib, ip);
                        g.DrawPath(ipen, ip);
                    }
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(241, 245, 249)))
                    {
                        g.DrawString(string.IsNullOrEmpty(it.IconGlyph) ? "◈" : it.IconGlyph, iconFont, tb, ir, sf);
                    }
                    _hitRects.Add(new RectangleF(vert ? 4f : cur, vert ? cur : 4f, vert ? Width - 8f : baseSz + gap * 0.5f, vert ? baseSz + gap * 0.5f : Height - 8f));
                    _hitActions.Add("launch:" + (it.Target ?? ""));
                    cur += baseSz + gap;
                }
            }
        }

        private void PaintTopBar(Graphics g)
        {
            using (Font fBold = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Font fReg = new Font("Segoe UI", 8.5f, FontStyle.Regular))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                float cy = Height * 0.5f;
                float ph = Math.Max(20f, Height - 10f);
                float py = cy - ph * 0.5f;

                float lx = 12f;
                lx = DrawPill(g, "AURAWALL OS", fBold, Color.FromArgb(56, 189, 248), lx, py, ph, null, false) + 8f;
                lx = DrawPill(g, string.IsNullOrEmpty(_fg) ? "DESKTOP" : _fg, fReg, Color.FromArgb(226, 232, 240), lx, py, ph, null, false) + 8f;
                DrawPill(g, "⊞ Tile", fBold, Color.FromArgb(224, 242, 254), lx, py, ph, "tileNow", true);

                float cw = 64f;
                DrawPill(g, _time, fBold, Color.FromArgb(248, 250, 252), (Width - cw) * 0.5f, py, ph, null, false);

                string sysTxt = "CPU " + _cpu + "% · RAM " + _ram + "%";
                string batTxt = "🔋 " + _bat + "%";
                string trkTxt = string.IsNullOrEmpty(_track) ? "Idle" : (_track.Length > 26 ? _track.Substring(0, 25) + "…" : _track);
                float rx = Width - 12f;
                float wBat = g.MeasureString(batTxt, fReg).Width + 20f;
                rx -= wBat;
                DrawPill(g, batTxt, fReg, Color.FromArgb(226, 232, 240), rx, py, ph, null, false);
                rx -= 8f;
                float wSys = g.MeasureString(sysTxt, fReg).Width + 20f;
                rx -= wSys;
                DrawPill(g, sysTxt, fReg, Color.FromArgb(226, 232, 240), rx, py, ph, null, false);
                rx -= 8f;
                float wTrk = Math.Min(210f, g.MeasureString(trkTxt, fReg).Width + 20f);
                rx -= wTrk;
                DrawPill(g, trkTxt, fReg, Color.FromArgb(148, 163, 184), rx, py, ph, "mediaPlayPause", false);
            }
        }

        private float DrawPill(Graphics g, string text, Font f, Color fgCol, float x, float y, float h, string action, bool accentBg)
        {
            float w = Math.Max(42f, g.MeasureString(text, f).Width + 18f);
            RectangleF r = new RectangleF(x, y, w, h);
            int idx = _hitRects.Count;
            bool hov = !string.IsNullOrEmpty(action) && _hoverIdx == idx;
            Color bg = accentBg
                ? Color.FromArgb(hov ? 80 : 42, 56, 189, 248)
                : Color.FromArgb(hov ? 40 : 20, 255, 255, 255);
            Color bd = accentBg ? Color.FromArgb(95, 56, 189, 248) : Color.FromArgb(35, 255, 255, 255);

            using (GraphicsPath p = RoundedRect(r, h * 0.5f))
            using (SolidBrush sb = new SolidBrush(bg))
            using (Pen pen = new Pen(bd, 1f))
            using (SolidBrush tb = new SolidBrush(fgCol))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.FillPath(sb, p);
                g.DrawPath(pen, p);
                g.DrawString(text, f, tb, r, sf);
            }
            if (!string.IsNullOrEmpty(action))
            {
                _hitRects.Add(r);
                _hitActions.Add(action);
            }
            return x + w;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); }
                if (_tip != null) _tip.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public static class TwmService
    {
        public static void TileOpenWindows(TwmConfig cfg, int topMargin, int bottomMargin)
        {
            if (cfg == null) return;
            Screen scr = Screen.PrimaryScreen;
            Rectangle wa = scr.WorkingArea;
            int ox = Math.Max(0, cfg.OuterGap);
            int ix = Math.Max(0, cfg.InnerGap);
            Rectangle area = new Rectangle(
                wa.Left + ox,
                wa.Top + ox + topMargin,
                Math.Max(300, wa.Width - ox * 2),
                Math.Max(200, wa.Height - ox * 2 - topMargin - bottomMargin));

            HashSet<string> excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in (cfg.ExcludedProcesses ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                excluded.Add(part.Trim());
            excluded.Add("aurawall");

            List<IntPtr> windows = new List<IntPtr>();
            ShellNative.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!ShellNative.IsWindowVisible(hWnd) || ShellNative.IsIconic(hWnd)) return true;
                int style = ShellNative.GetWindowLong(hWnd, -16);
                int exStyle = ShellNative.GetWindowLong(hWnd, -20);
                if ((exStyle & 0x00000080) != 0) return true; // skip tool windows
                if ((style & 0x00C00000) == 0) return true;   // require caption
                int len = ShellNative.GetWindowTextLength(hWnd);
                if (len <= 0) return true;

                uint pid;
                ShellNative.GetWindowThreadProcessId(hWnd, out pid);
                try
                {
                    using (Process p = Process.GetProcessById((int)pid))
                    {
                        if (excluded.Contains(p.ProcessName)) return true;
                    }
                }
                catch { return true; }

                windows.Add(hWnd);
                return windows.Count < 12;
            }, IntPtr.Zero);

            if (windows.Count == 0) return;
            int n = windows.Count;
            string lay = (cfg.Layout ?? "bsp").ToLowerInvariant();

            if (lay == "columns" || n == 1)
            {
                int wEach = (area.Width - ix * (n - 1)) / n;
                for (int i = 0; i < n; i++)
                {
                    ShellNative.ShowWindow(windows[i], 9); // SW_RESTORE
                    ShellNative.SetWindowPos(windows[i], IntPtr.Zero, area.Left + i * (wEach + ix), area.Top, wEach, area.Height, 0x0004 | 0x0040);
                }
            }
            else if (lay == "master")
            {
                int masterW = (int)(area.Width * 0.56) - ix / 2;
                ShellNative.ShowWindow(windows[0], 9);
                ShellNative.SetWindowPos(windows[0], IntPtr.Zero, area.Left, area.Top, masterW, area.Height, 0x0004 | 0x0040);
                int stackCount = n - 1;
                int stackH = (area.Height - ix * (stackCount - 1)) / stackCount;
                int sx = area.Left + masterW + ix;
                int sw = area.Width - masterW - ix;
                for (int i = 1; i < n; i++)
                {
                    ShellNative.ShowWindow(windows[i], 9);
                    ShellNative.SetWindowPos(windows[i], IntPtr.Zero, sx, area.Top + (i - 1) * (stackH + ix), sw, stackH, 0x0004 | 0x0040);
                }
            }
            else // BSP Grid
            {
                int cols = (int)Math.Ceiling(Math.Sqrt(n));
                int rows = (int)Math.Ceiling((double)n / cols);
                int cellW = (area.Width - ix * (cols - 1)) / cols;
                int cellH = (area.Height - ix * (rows - 1)) / rows;
                for (int i = 0; i < n; i++)
                {
                    int r = i / cols;
                    int c = i % cols;
                    int w = cellW;
                    if (i == n - 1 && c < cols - 1) w = area.Right - (area.Left + c * (cellW + ix));
                    ShellNative.ShowWindow(windows[i], 9);
                    ShellNative.SetWindowPos(windows[i], IntPtr.Zero, area.Left + c * (cellW + ix), area.Top + r * (cellH + ix), w, cellH, 0x0004 | 0x0040);
                }
            }
        }
    }

    public class DesktopShellService : IDisposable
    {
        private readonly WallpaperEngine _engine;
        private readonly List<FenceForm> _fences = new List<FenceForm>();
        private ShellBarForm _dockForm;
        private ShellBarForm _topBarForm;
        private Timer _shellTimer;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        public DesktopShellService(WallpaperEngine engine)
        {
            _engine = engine;
        }

        public void Initialize()
        {
            EnsureDefaultDockItems();
            SyncAll();
            _shellTimer = new Timer { Interval = 1500 };
            _shellTimer.Tick += ShellTimer_Tick;
            _shellTimer.Start();
        }

        private void EnsureDefaultDockItems()
        {
            DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
            if (dc.Items == null) dc.Items = new List<DockItemConfig>();
            if (dc.Items.Count == 0)
            {
                dc.Items.Add(new DockItemConfig { Id = "d_exp", Title = "Explorer", Target = "explorer.exe", IconGlyph = "📁" });
                dc.Items.Add(new DockItemConfig { Id = "d_edge", Title = "Browser", Target = "msedge.exe", IconGlyph = "🌐" });
                dc.Items.Add(new DockItemConfig { Id = "d_term", Title = "Terminal", Target = "wt.exe", IconGlyph = "⌨" });
                dc.Items.Add(new DockItemConfig { Id = "d_sep", Title = "|", IsSeparator = true });
                dc.Items.Add(new DockItemConfig { Id = "d_spot", Title = "Spotify", Target = "spotify:", IconGlyph = "🎵" });
                dc.Items.Add(new DockItemConfig { Id = "d_trash", Title = "Recycle Bin", Target = "shell:RecycleBinFolder", IconGlyph = "🗑" });
            }
        }

        public void SyncAll()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            SyncFences(sh);
            SyncDock(sh.Dock);
            SyncTopBar(sh.TopBar);
        }

        private void SyncFences(DesktopShellSettings sh)
        {
            HashSet<string> ids = new HashSet<string>(sh.Containers.Select(c => c.Id));
            for (int i = _fences.Count - 1; i >= 0; i--)
            {
                if (!ids.Contains(_fences[i].Config.Id))
                {
                    _fences[i].Close();
                    _fences.RemoveAt(i);
                }
            }
            foreach (DesktopContainer c in sh.Containers)
            {
                FenceForm existing = _fences.FirstOrDefault(f => f.Config.Id == c.Id);
                if (existing == null)
                {
                    FenceForm ff = new FenceForm(c, delegate { ConfigStore.SaveDebounced(_engine.State); });
                    _fences.Add(ff);
                    if (sh.ContainersVisible) ff.Show();
                }
                else
                {
                    existing.SyncFromConfig();
                    if (sh.ContainersVisible && !existing.Visible) existing.Show();
                    else if (!sh.ContainersVisible && existing.Visible) existing.Hide();
                }
            }
        }

        private void SyncDock(DockConfig dc)
        {
            if (dc == null || !dc.Enabled)
            {
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.Hide();
                return;
            }
            Screen scr = Screen.PrimaryScreen;
            Rectangle wa = scr.WorkingArea;
            bool vert = dc.Position == "left" || dc.Position == "right";
            int iconCount = Math.Max(3, dc.Items.Count);
            int thick = dc.IconSize + 38;
            int len = Math.Min(vert ? wa.Height - 40 : wa.Width - 40, iconCount * (dc.IconSize + 14) + 34);
            int x = wa.Left + (wa.Width - len) / 2;
            int y = dc.Position == "top" ? (wa.Top + 42) : (wa.Bottom - thick - 10);
            if (dc.Position == "left") { x = wa.Left + 10; y = wa.Top + (wa.Height - len) / 2; }
            else if (dc.Position == "right") { x = wa.Right - thick - 10; y = wa.Top + (wa.Height - len) / 2; }

            Rectangle b = vert ? new Rectangle(x, y, thick, len) : new Rectangle(x, y, len, thick);
            if (_dockForm == null || _dockForm.IsDisposed)
            {
                _dockForm = new ShellBarForm(false) { Bounds = b };
                _dockForm.OnShellMessage += HandleDockMessage;
                _dockForm.SetDockConfig(dc);
                _dockForm.Show();
            }
            else
            {
                _dockForm.Bounds = b;
                _dockForm.SetDockConfig(dc);
                if (!_dockForm.Visible) _dockForm.Show();
            }
        }

        private void SyncTopBar(TopBarConfig tb)
        {
            if (tb == null || !tb.Enabled)
            {
                if (_topBarForm != null && !_topBarForm.IsDisposed) _topBarForm.Hide();
                return;
            }
            Screen scr = Screen.PrimaryScreen;
            Rectangle b = new Rectangle(scr.Bounds.Left + 10, scr.Bounds.Top + 6, scr.Bounds.Width - 20, Math.Max(28, tb.HeightPx));
            if (_topBarForm == null || _topBarForm.IsDisposed)
            {
                _topBarForm = new ShellBarForm(true) { Bounds = b };
                _topBarForm.OnShellMessage += HandleTopBarMessage;
                _topBarForm.SetTopBarConfig(tb);
                _topBarForm.Show();
                ShellTimer_Tick(null, EventArgs.Empty);
            }
            else
            {
                _topBarForm.Bounds = b;
                _topBarForm.SetTopBarConfig(tb);
                if (!_topBarForm.Visible) _topBarForm.Show();
            }
        }

        private void HandleDockMessage(string msg)
        {
            if (msg.StartsWith("launch:"))
            {
                string tgt = msg.Substring(7);
                try { Process.Start(new ProcessStartInfo { FileName = tgt, UseShellExecute = true }); } catch { }
            }
        }

        private void HandleTopBarMessage(string msg)
        {
            if (msg == "mediaPrev") _engine.MediaPrev();
            else if (msg == "mediaPlayPause") _engine.MediaPlayPause();
            else if (msg == "mediaNext") _engine.MediaNext();
            else if (msg == "tileNow")
            {
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                TwmService.TileOpenWindows(sh.Twm, sh.TopBar.Enabled ? sh.TopBar.HeightPx + 10 : 0, sh.Dock.Enabled ? sh.Dock.IconSize + 44 : 0);
            }
        }

        private void ShellTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (_topBarForm != null && !_topBarForm.IsDisposed && _topBarForm.Visible)
                {
                    int cpu, ram; double usedGb, totalGb;
                    Win32Desktop.GetSystemTelemetry(out cpu, out ram, out usedGb, out totalGb);
                    string fg = Win32Desktop.GetForegroundProcessName();
                    string np = string.IsNullOrEmpty(_engine.CurrentTrack) ? "Idle" : _engine.CurrentTrack;
                    int bat = SystemInformation.PowerStatus.BatteryLifePercent <= 1.0f
                        ? (int)Math.Round(SystemInformation.PowerStatus.BatteryLifePercent * 100)
                        : 100;
                    _topBarForm.UpdateTelemetry(
                        string.IsNullOrEmpty(fg) ? "DESKTOP" : fg.ToUpperInvariant(),
                        DateTime.Now.ToString("HH:mm"),
                        np,
                        cpu,
                        ram,
                        bat
                    );
                }
            }
            catch { }
        }

        public void ToggleQuickHide()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            sh.ContainersVisible = !sh.ContainersVisible;
            SyncFences(sh);
            ConfigStore.SaveDebounced(_engine.State);
        }

        public int RunAutoSort()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            if (sh.AutoSortRules == null || sh.AutoSortRules.Count == 0 || sh.Containers.Count == 0) return 0;
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!Directory.Exists(desktopDir)) return 0;

            int moved = 0;
            foreach (string file in Directory.GetFiles(desktopDir))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                foreach (AutoSortRule rule in sh.AutoSortRules)
                {
                    bool extMatch = !string.IsNullOrWhiteSpace(rule.Extensions) &&
                        rule.Extensions.ToLowerInvariant().Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Contains(ext);
                    bool kwMatch = !string.IsNullOrWhiteSpace(rule.Keyword) &&
                        name.Contains(rule.Keyword.Trim().ToLowerInvariant());
                    if (!extMatch && !kwMatch) continue;

                    DesktopContainer target = sh.Containers.FirstOrDefault(c => c.Id == rule.TargetContainerId);
                    if (target == null) continue;
                    if (target.Tabs == null || target.Tabs.Count == 0) target.Tabs = new List<ContainerTab> { new ContainerTab() };
                    ContainerTab tab = target.Tabs[0];
                    if (tab.Items == null) tab.Items = new List<string>();
                    if (!tab.Items.Contains(file))
                    {
                        tab.Items.Add(file);
                        moved++;
                    }
                    break;
                }
            }
            if (moved > 0)
            {
                SyncFences(sh);
                ConfigStore.SaveDebounced(_engine.State);
            }
            return moved;
        }

        public void Dispose()
        {
            if (_shellTimer != null) { _shellTimer.Stop(); _shellTimer.Dispose(); }
            foreach (FenceForm f in _fences) { try { f.Close(); f.Dispose(); } catch { } }
            _fences.Clear();
            if (_dockForm != null && !_dockForm.IsDisposed) { try { _dockForm.Close(); _dockForm.Dispose(); } catch { } }
            if (_topBarForm != null && !_topBarForm.IsDisposed) { try { _topBarForm.Close(); _topBarForm.Dispose(); } catch { } }
        }
    }
}
