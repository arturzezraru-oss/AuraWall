using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Filee-style 120Hz Obsidian Glass Radial Menu near the cursor:
    /// - 1st ring: auto-detected relevant formats for dropped/selected files
    /// - 2nd outer ring: format presets revealed on sector hover
    /// - Back side (Flip via Tab or Mouse Wheel): quick tools (Grayscale, Rotate, Flip, EXIF, Merge PDF, ZIP, Trash, Studio)
    /// - Center progress arc: live conversion & browser-download progress with MB/s readout
    /// </summary>
    public class RadialMenuForm : Form
    {
        private class RadialSector
        {
            public string Label;
            public string SubLabel;
            public string ActionId; // format ext on front, tool id on back
            public bool Ready = true;
            public List<RadialSubOption> SubOptions = new List<RadialSubOption>();
        }

        private class RadialSubOption
        {
            public string Label;
            public int Quality = 88;
            public int MaxWidth = 0;
            public bool MoveToTrash = false;
        }

        private readonly ConverterService _converter;
        private readonly Action<List<string>> _onOpenInStudio;
        private Color _accent = Color.FromArgb(56, 189, 248);

        private readonly List<string> _files = new List<string>();
        private HashSet<string> _disabledDomains;
        private readonly List<RadialSector> _frontSectors = new List<RadialSector>();
        private readonly List<RadialSector> _backSectors = new List<RadialSector>();

        private bool _isBackSide;
        private float _flipProg; // 0 = front, 1 = back
        private float _openProg; // 0..1 spring scale-in
        private float _subRingProg; // 0..1 outer ring reveal
        private int _hovSector = -1;
        private int _hovSub = -1;
        private int _openedAtTicks;

        private bool _isBusy;
        private bool _isDone;
        private int _busyPct;
        private string _busySubText = "";
        private bool _dragOver;
        private bool _openedDuringDrag;

        protected override bool ShowWithoutActivation { get { return _openedDuringDrag; } }

        public bool IsRadialVisible { get { return !IsDisposed && Visible; } }

        public void TriggerFlipFromHook()
        {
            if (IsDisposed || !Visible) return;
            FlipSide();
        }

        private Timer _animTimer;
        private Timer _autoCloseTimer;
        private Bitmap _layerBmp;

        private readonly Font _fMain = new Font("Segoe UI", 9.6f, FontStyle.Bold);
        private readonly Font _fSub = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        private readonly Font _fCenter = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private readonly Font _fCenterSub = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        private readonly StringFormat _sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        private const int CanvasSz = 456;
        private const float InnerR = 54f;
        private const float Ring1R = 136f;
        private const float Ring2InR = 144f;
        private const float Ring2OutR = 204f;

        public RadialMenuForm(ConverterService converter, Action<List<string>> onOpenInStudio)
        {
            _converter = converter;
            _onOpenInStudio = onOpenInStudio;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(CanvasSz, CanvasSz);
            AllowDrop = true;
            KeyPreview = true;

            _animTimer = new Timer { Interval = 8 };
            _animTimer.Tick += AnimTick;

            _autoCloseTimer = new Timer { Interval = 700 };
            _autoCloseTimer.Tick += delegate
            {
                _autoCloseTimer.Stop();
                CloseRadial();
            };

            Deactivate += delegate
            {
                if (_isBusy || _dragOver) return;
                if (unchecked(Environment.TickCount - _openedAtTicks) < 280) return;
                CloseRadial();
            };

            if (_converter != null)
            {
                _converter.OnQueueChanged += OnConverterQueueUpdate;
            }
            BuildBackSectors();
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

        private void BuildBackSectors()
        {
            _backSectors.Clear();
            bool hasVideo = false;
            for (int i = 0; i < _files.Count; i++)
            {
                if (ConversionGraph.GetDomain(ConversionGraph.NormalizeExt(_files[i])) == "video") { hasVideo = true; break; }
            }
            if (hasVideo)
                _backSectors.Add(new RadialSector { Label = "🎬 Trim", SubLabel = "Cut & Crop", ActionId = "tool_trim" });
            else
                _backSectors.Add(new RadialSector { Label = "✂ Crop", SubLabel = "Ratio [A]", ActionId = "tool_crop" });
            _backSectors.Add(new RadialSector { Label = "✎ Draw", SubLabel = "Annotate", ActionId = "tool_annotate" });
            _backSectors.Add(new RadialSector { Label = "◐ B&W", SubLabel = "Grayscale", ActionId = "tool_gray" });
            _backSectors.Add(new RadialSector { Label = "↻ 90°", SubLabel = "Rotate", ActionId = "tool_rot90" });
            _backSectors.Add(new RadialSector { Label = "✂ EXIF", SubLabel = "Strip Meta", ActionId = "tool_strip" });
            _backSectors.Add(new RadialSector { Label = "📄 PDF", SubLabel = "Merge All", ActionId = "tool_pdf" });
            _backSectors.Add(new RadialSector { Label = "📦 ZIP", SubLabel = "Pack All", ActionId = "tool_zip" });
            _backSectors.Add(new RadialSector { Label = "✦ Studio", SubLabel = "Full UI", ActionId = "tool_studio" });
        }

        public void ShowNearCursor(List<string> files, Color accent, bool duringDrag = false, HashSet<string> disabledDomains = null)
        {
            _accent = accent;
            _disabledDomains = disabledDomains;
            _openedDuringDrag = duringDrag;
            _isBackSide = false;
            _flipProg = 0f;
            _openProg = 0.05f;
            _subRingProg = 0f;
            _hovSector = -1;
            _hovSub = -1;
            _isBusy = false;
            _isDone = false;
            _busyPct = 0;
            _busySubText = "";
            _autoCloseTimer.Stop();

            SetFiles(files);

            Point pt = Cursor.Position;
            Screen scr = Screen.FromPoint(pt);
            int x = Math.Max(scr.Bounds.Left + 8, Math.Min(scr.Bounds.Right - Width - 8, pt.X - Width / 2));
            int y = Math.Max(scr.Bounds.Top + 8, Math.Min(scr.Bounds.Bottom - Height - 8, pt.Y - Height / 2));
            Location = new Point(x, y);
            _openedAtTicks = Environment.TickCount;

            Show();
            ShellNative.SetWindowPos(this.Handle, new IntPtr(-1), x, y, Width, Height, duringDrag ? 0x0050u : 0x0040u); // SWP_SHOWWINDOW | (SWP_NOACTIVATE if dragging)
            if (!duringDrag)
            {
                BringToFront();
                ShellNative.SetForegroundWindow(this.Handle);
                Activate();
            }
            RedrawLayered();
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        private void SetFiles(List<string> files)
        {
            _files.Clear();
            if (files != null)
            {
                foreach (string f in files)
                {
                    if (!string.IsNullOrWhiteSpace(f) && File.Exists(f)) _files.Add(f);
                }
            }
            RebuildFrontSectors();
            BuildBackSectors();
        }

        private void RebuildFrontSectors()
        {
            _frontSectors.Clear();
            if (_files.Count == 0)
            {
                // Empty drop-ready state: show quick pick & studio
                _frontSectors.Add(new RadialSector { Label = "+ Files", SubLabel = "Browse", ActionId = "pick_files" });
                _frontSectors.Add(new RadialSector { Label = "✦ Studio", SubLabel = "Converter", ActionId = "tool_studio" });
                return;
            }

            List<FormatTargetInfo> targets = ConversionGraph.GetRelevantTargets(_files, _disabledDomains, _converter != null ? (Func<string, bool>)_converter.Engines.IsReady : null);
            int max = Math.Min(8, targets.Count);
            for (int i = 0; i < max; i++)
            {
                FormatTargetInfo t = targets[i];
                RadialSector sec = new RadialSector
                {
                    Label = "." + t.Label,
                    SubLabel = t.EngineReady ? (t.Route != null && t.Route.Count > 2 ? "Chain" : t.Domain) : (t.RequiredEngine + " ↓"),
                    ActionId = t.Ext,
                    Ready = t.EngineReady
                };
                if (t.Domain == "image" && t.Ext != "ico")
                {
                    sec.SubOptions.Add(new RadialSubOption { Label = "92%", Quality = 92 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "75%", Quality = 75 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "1920px", Quality = 88, MaxWidth = 1920 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "1280px", Quality = 84, MaxWidth = 1280 });
                }
                else if (t.Domain == "video")
                {
                    sec.SubOptions.Add(new RadialSubOption { Label = "1080p", Quality = 88, MaxWidth = 1920 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "720p", Quality = 82, MaxWidth = 1280 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "Compact", Quality = 65, MaxWidth = 1280 });
                }
                else if (t.Domain == "audio")
                {
                    sec.SubOptions.Add(new RadialSubOption { Label = "High", Quality = 95 });
                    sec.SubOptions.Add(new RadialSubOption { Label = "Medium", Quality = 75 });
                }
                _frontSectors.Add(sec);
            }
            if (_frontSectors.Count == 0)
            {
                _frontSectors.Add(new RadialSector { Label = "📦 ZIP", SubLabel = "Archive", ActionId = "tool_zip" });
                _frontSectors.Add(new RadialSector { Label = "✦ Studio", SubLabel = "Open", ActionId = "tool_studio" });
            }
        }

        private List<RadialSector> ActiveSectors()
        {
            return (_flipProg >= 0.5f) ? _backSectors : _frontSectors;
        }

        private void FlipSide()
        {
            if (_isBusy) return;
            _isBackSide = !_isBackSide;
            _hovSub = -1;
            _subRingProg = 0f;
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        private void CloseRadial()
        {
            _autoCloseTimer.Stop();
            _animTimer.Stop();
            if (Visible) Hide();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Tab)
            {
                FlipSide();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                CloseRadial();
                return true;
            }
            List<RadialSector> secs = ActiveSectors();
            if (secs.Count > 0)
            {
                if (keyData == Keys.Right || keyData == Keys.Down)
                {
                    _hovSector = (_hovSector + 1) % secs.Count;
                    _hovSub = -1;
                    if (!_animTimer.Enabled) _animTimer.Start();
                    RedrawLayered();
                    return true;
                }
                if (keyData == Keys.Left || keyData == Keys.Up)
                {
                    _hovSector = (_hovSector - 1 + secs.Count) % secs.Count;
                    _hovSub = -1;
                    if (!_animTimer.Enabled) _animTimer.Start();
                    RedrawLayered();
                    return true;
                }
                if (keyData == Keys.Enter && _hovSector >= 0 && _hovSector < secs.Count)
                {
                    TriggerSector(secs[_hovSector], null);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            FlipSide();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdatePointerHover(e.Location);
        }

        private void UpdatePointerHover(Point localPt)
        {
            if (_isBusy) return;
            float cx = Width * 0.5f, cy = Height * 0.5f;
            float dx = localPt.X - cx, dy = localPt.Y - cy;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            List<RadialSector> secs = ActiveSectors();
            int nHov = -1, nSub = -1;

            if (dist >= InnerR && dist <= Ring1R && secs.Count > 0)
            {
                double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI;
                ang = (ang + 90.0 + 360.0) % 360.0;
                double step = 360.0 / secs.Count;
                nHov = Math.Min(secs.Count - 1, (int)(ang / step));
            }
            else if (dist >= Ring2InR && dist <= Ring2OutR && _hovSector >= 0 && _hovSector < secs.Count && secs[_hovSector].SubOptions.Count > 0)
            {
                nHov = _hovSector;
                List<RadialSubOption> subs = secs[_hovSector].SubOptions;
                double step = 360.0 / secs.Count;
                double centerDeg = (_hovSector + 0.5) * step;
                double totalSpan = Math.Min(110.0, subs.Count * 28.0);
                double startDeg = centerDeg - totalSpan * 0.5;
                double ang = (Math.Atan2(dy, dx) * 180.0 / Math.PI + 90.0 + 360.0) % 360.0;
                double rel = (ang - startDeg + 360.0) % 360.0;
                if (rel <= totalSpan)
                {
                    nSub = Math.Min(subs.Count - 1, (int)(rel / (totalSpan / subs.Count)));
                }
            }

            if (nHov != _hovSector || nSub != _hovSub)
            {
                if (nHov != _hovSector) _subRingProg = 0f;
                _hovSector = nHov;
                _hovSub = nSub;
                Cursor = (nHov >= 0 || dist < InnerR) ? Cursors.Hand : Cursors.Default;
                if (!_animTimer.Enabled) _animTimer.Start();
                RedrawLayered();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_isBusy) return;
            if (e.Button == MouseButtons.Right) { FlipSide(); return; }
            if (e.Button != MouseButtons.Left) return;

            float cx = Width * 0.5f, cy = Height * 0.5f;
            float dist = (float)Math.Sqrt((e.X - cx) * (e.X - cx) + (e.Y - cy) * (e.Y - cy));
            if (dist < InnerR)
            {
                FlipSide();
                return;
            }
            List<RadialSector> secs = ActiveSectors();
            if (_hovSector >= 0 && _hovSector < secs.Count)
            {
                RadialSector sec = secs[_hovSector];
                RadialSubOption sub = (_hovSub >= 0 && _hovSub < sec.SubOptions.Count) ? sec.SubOptions[_hovSub] : null;
                TriggerSector(sec, sub);
            }
            else if (dist > Ring2OutR)
            {
                CloseRadial();
            }
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            if (BrowserDropHandler.CanAcceptDrop(e.Data))
            {
                e.Effect = DragDropEffects.Copy;
                _dragOver = true;
                // Auto-detect dragged file types IMMEDIATELY on DragEnter so sectors populate before user releases mouse!
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] dragged = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (dragged != null && dragged.Length > 0) SetFiles(new List<string>(dragged));
                }
                UpdatePointerHover(PointToClient(new Point(e.X, e.Y)));
                RedrawLayered();
            }
        }

        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            if (BrowserDropHandler.CanAcceptDrop(e.Data))
            {
                e.Effect = DragDropEffects.Copy;
                UpdatePointerHover(PointToClient(new Point(e.X, e.Y)));
            }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            _dragOver = false;
            RedrawLayered();
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            _dragOver = false;
            Point localPt = PointToClient(new Point(e.X, e.Y));
            UpdatePointerHover(localPt);

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (dropped != null && dropped.Length > 0)
                {
                    SetFiles(new List<string>(dropped));
                    List<RadialSector> secs = ActiveSectors();
                    // If user dropped directly onto a format/tool sector -> convert immediately!
                    if (_hovSector >= 0 && _hovSector < secs.Count)
                    {
                        RadialSector sec = secs[_hovSector];
                        RadialSubOption sub = (_hovSub >= 0 && _hovSub < sec.SubOptions.Count) ? sec.SubOptions[_hovSub] : null;
                        TriggerSector(sec, sub);
                        return;
                    }
                    // Dropped in center hub -> keep menu open & focused for click/keyboard selection
                    _openedDuringDrag = false;
                    Activate();
                    RedrawLayered();
                }
                return;
            }
            // Browser Drop: URL or Bitmap directly from web page!
            string url = BrowserDropHandler.ExtractUrlFromDrop(e.Data);
            if (!string.IsNullOrEmpty(url))
            {
                _isBusy = true;
                _isDone = false;
                _busyPct = 5;
                _busySubText = "Downloading...";
                RedrawLayered();
                BrowserDropHandler.DownloadUrlAsync(url,
                    delegate(int pct, string speed)
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            try { BeginInvoke((Action)delegate { _busyPct = pct; _busySubText = speed; RedrawLayered(); }); } catch { }
                        }
                    },
                    delegate(string savedPath, string err)
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            try
                            {
                                BeginInvoke((Action)delegate
                                {
                                    _isBusy = false;
                                    if (!string.IsNullOrEmpty(savedPath) && File.Exists(savedPath))
                                    {
                                        SetFiles(new List<string> { savedPath });
                                    }
                                    RedrawLayered();
                                });
                            }
                            catch { }
                        }
                    });
                return;
            }
            string bmpPath = BrowserDropHandler.SaveDroppedBitmap(e.Data);
            if (!string.IsNullOrEmpty(bmpPath))
            {
                SetFiles(new List<string> { bmpPath });
                RedrawLayered();
            }
        }

        private void TriggerSector(RadialSector sec, RadialSubOption sub)
        {
            if (sec == null) return;
            if (sec.ActionId == "pick_files")
            {
                using (OpenFileDialog ofd = new OpenFileDialog { Multiselect = true, Filter = "All Files (*.*)|*.*" })
                {
                    if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
                    {
                        SetFiles(new List<string>(ofd.FileNames));
                        RedrawLayered();
                    }
                }
                return;
            }
            if (sec.ActionId == "tool_studio")
            {
                List<string> copy = new List<string>(_files);
                CloseRadial();
                if (_onOpenInStudio != null) _onOpenInStudio(copy);
                return;
            }
            if (sec.ActionId == "tool_trim")
            {
                string vidFile = "";
                for (int i = 0; i < _files.Count; i++)
                {
                    if (ConversionGraph.GetDomain(ConversionGraph.NormalizeExt(_files[i])) == "video") { vidFile = _files[i]; break; }
                }
                CloseRadial();
                if (string.IsNullOrEmpty(vidFile))
                {
                    using (var ofd = new OpenFileDialog { Title = "Select Video to Trim", Filter = "Videos|*.mp4;*.mkv;*.mov;*.webm;*.avi" })
                    {
                        if (ofd.ShowDialog() == DialogResult.OK) vidFile = ofd.FileName;
                    }
                }
                if (!string.IsNullOrEmpty(vidFile))
                {
                    var vt = new VideoTrimForm(vidFile, _converter != null ? _converter.Engines : null);
                    vt.Show();
                    vt.Activate();
                }
                return;
            }
            if (sec.ActionId == "tool_crop" || sec.ActionId == "tool_annotate")
            {
                List<string> imgFiles = new List<string>();
                for (int i = 0; i < _files.Count; i++)
                {
                    if (ConversionGraph.GetDomain(ConversionGraph.NormalizeExt(_files[i])) == "image")
                        imgFiles.Add(_files[i]);
                }
                CloseRadial();
                if (imgFiles.Count == 0)
                {
                    using (var ofd = new OpenFileDialog { Title = "Select Images to Edit", Multiselect = true, Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif" })
                    {
                        if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
                            imgFiles.AddRange(ofd.FileNames);
                    }
                }
                if (imgFiles.Count > 0)
                {
                    var mode = sec.ActionId == "tool_annotate" ? ImageEditorForm.EditorTool.Arrow : ImageEditorForm.EditorTool.Crop;
                    var ed = new ImageEditorForm(imgFiles, mode);
                    ed.Show();
                    ed.Activate();
                }
                return;
            }
            if (_files.Count == 0 || _converter == null) return;

            ConvertJobOptions opts = new ConvertJobOptions
            {
                Quality = sub != null ? sub.Quality : 88,
                MaxWidth = sub != null ? sub.MaxWidth : 0,
                MoveOriginalToTrash = sub != null && sub.MoveToTrash,
                PreserveModifiedDate = true
            };

            string primaryExt = ConversionGraph.NormalizeExt(_files[0]);
            if (sec.ActionId == "tool_gray") { opts.TargetFormat = primaryExt; opts.Grayscale = true; }
            else if (sec.ActionId == "tool_rot90") { opts.TargetFormat = primaryExt; opts.RotateDeg = 90; }
            else if (sec.ActionId == "tool_flip") { opts.TargetFormat = primaryExt; opts.FlipH = true; }
            else if (sec.ActionId == "tool_strip") { opts.TargetFormat = primaryExt; opts.StripMetadata = true; }
            else if (sec.ActionId == "tool_pdf") { opts.AggregateMode = "merge_pdf"; }
            else if (sec.ActionId == "tool_zip") { opts.AggregateMode = "merge_zip"; }
            else if (sec.ActionId == "tool_trash") { opts.TargetFormat = "png"; opts.MoveOriginalToTrash = true; }
            else
            {
                opts.TargetFormat = sec.ActionId;
            }

            _isBusy = true;
            _isDone = false;
            _busyPct = 5;
            _busySubText = sec.Label;
            RedrawLayered();
            _converter.EnqueueBatch(new List<string>(_files), opts);
        }

        private void OnConverterQueueUpdate(List<ConvertJobItem> jobs)
        {
            if (!_isBusy || IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || !_isBusy || jobs == null || jobs.Count == 0) return;
                    int sum = 0, activeCnt = 0, doneCnt = 0;
                    int check = Math.Min(jobs.Count, Math.Max(1, _files.Count));
                    for (int i = 0; i < check; i++)
                    {
                        sum += jobs[i].Progress;
                        if (jobs[i].Status == "running" || jobs[i].Status == "queued") activeCnt++;
                        else doneCnt++;
                    }
                    _busyPct = Math.Max(5, sum / check);
                    if (activeCnt == 0 && doneCnt > 0)
                    {
                        _busyPct = 100;
                        _isDone = true;
                        _isBusy = false;
                        _busySubText = "Done!";
                        _autoCloseTimer.Start();
                    }
                    RedrawLayered();
                });
            }
            catch { }
        }

        private void AnimTick(object sender, EventArgs e)
        {
            bool more = false;
            if (_openProg < 1f)
            {
                _openProg = Math.Min(1f, _openProg + 0.11f);
                more = true;
            }
            float flipTgt = _isBackSide ? 1f : 0f;
            if (Math.Abs(flipTgt - _flipProg) > 0.01f)
            {
                _flipProg += (flipTgt - _flipProg) * 0.24f;
                more = true;
            }
            else _flipProg = flipTgt;

            List<RadialSector> secs = ActiveSectors();
            bool wantSub = (!_isBusy && _hovSector >= 0 && _hovSector < secs.Count && secs[_hovSector].SubOptions.Count > 0);
            float subTgt = wantSub ? 1f : 0f;
            if (Math.Abs(subTgt - _subRingProg) > 0.01f)
            {
                _subRingProg += (subTgt - _subRingProg) * 0.26f;
                more = true;
            }
            else _subRingProg = subTgt;

            RedrawLayered();
            if (!more) _animTimer.Stop();
        }

        private static GraphicsPath CreateSectorPath(float cx, float cy, float rIn, float rOut, float startDeg, float sweepDeg)
        {
            GraphicsPath p = new GraphicsPath();
            float s = startDeg - 90f;
            float sw = Math.Max(1f, sweepDeg - 2.4f);
            s += 1.2f;
            p.AddArc(cx - rOut, cy - rOut, rOut * 2f, rOut * 2f, s, sw);
            p.AddArc(cx - rIn, cy - rIn, rIn * 2f, rIn * 2f, s + sw, -sw);
            p.CloseFigure();
            return p;
        }

        private void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                }

                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    float cx = Width * 0.5f, cy = Height * 0.5f;
                    float easeOpen = 1f - (float)Math.Pow(1f - _openProg, 3f);
                    float scale = 0.86f + 0.14f * easeOpen;
                    float flipScaleX = Math.Max(0.06f, (float)Math.Abs(Math.Cos(_flipProg * Math.PI)));

                    g.TranslateTransform(cx, cy);
                    g.ScaleTransform(scale * flipScaleX, scale);
                    g.TranslateTransform(-cx, -cy);

                    // Outer ambient shadow ring
                    using (SolidBrush sh = new SolidBrush(Color.FromArgb((int)(90 * easeOpen), 0, 0, 0)))
                        g.FillEllipse(sh, cx - Ring1R - 6f, cy - Ring1R - 6f, (Ring1R + 6f) * 2f, (Ring1R + 6f) * 2f);

                    List<RadialSector> secs = ActiveSectors();
                    if (secs.Count > 0)
                    {
                        float step = 360f / secs.Count;
                        for (int i = 0; i < secs.Count; i++)
                        {
                            RadialSector sec = secs[i];
                            bool hov = (i == _hovSector && !_isBusy);
                            float rO = hov ? (Ring1R + 5f) : Ring1R;
                            using (GraphicsPath sp = CreateSectorPath(cx, cy, InnerR + 4f, rO, i * step, step))
                            {
                                Color fill = hov
                                    ? Color.FromArgb(238, Math.Min(255, 24 + _accent.R / 5), Math.Min(255, 28 + _accent.G / 5), Math.Min(255, 42 + _accent.B / 5))
                                    : Color.FromArgb(228, 19, 22, 31);
                                Color border = hov ? Color.FromArgb(215, _accent) : Color.FromArgb(46, 255, 255, 255);
                                using (SolidBrush sb = new SolidBrush(fill)) g.FillPath(sb, sp);
                                using (Pen bp = new Pen(border, hov ? 1.5f : 1f)) g.DrawPath(bp, sp);
                            }

                            double midRad = ((i + 0.5) * step - 90.0) * Math.PI / 180.0;
                            float midR = (InnerR + Ring1R) * 0.5f + (hov ? 2f : 0f);
                            float tx = cx + (float)Math.Cos(midRad) * midR;
                            float ty = cy + (float)Math.Sin(midRad) * midR;
                            using (SolidBrush tb = new SolidBrush(hov ? Color.White : Color.FromArgb(236, 242, 250)))
                                g.DrawString(sec.Label, _fMain, tb, new RectangleF(tx - 44f, ty - 14f, 88f, 18f), _sfC);
                            if (!string.IsNullOrEmpty(sec.SubLabel))
                            {
                                using (SolidBrush stb = new SolidBrush(hov ? _accent : Color.FromArgb(145, 160, 182)))
                                    g.DrawString(sec.SubLabel, _fSub, stb, new RectangleF(tx - 44f, ty + 3f, 88f, 14f), _sfC);
                            }
                        }

                        // 2nd Outer Ring (Sub-presets on sector hover)
                        if (_subRingProg > 0.05f && _hovSector >= 0 && _hovSector < secs.Count && secs[_hovSector].SubOptions.Count > 0)
                        {
                            List<RadialSubOption> subs = secs[_hovSector].SubOptions;
                            float centerDeg = (_hovSector + 0.5f) * step;
                            float totalSpan = Math.Min(110f, subs.Count * 28f);
                            float startDeg = centerDeg - totalSpan * 0.5f;
                            float subStep = totalSpan / subs.Count;
                            float r2Out = Ring2InR + (Ring2OutR - Ring2InR) * _subRingProg;

                            for (int si = 0; si < subs.Count; si++)
                            {
                                bool shov = (si == _hovSub);
                                using (GraphicsPath p2 = CreateSectorPath(cx, cy, Ring2InR, r2Out, startDeg + si * subStep, subStep))
                                {
                                    Color f2 = shov ? Color.FromArgb(242, _accent) : Color.FromArgb((int)(226 * _subRingProg), 24, 28, 40);
                                    using (SolidBrush b2 = new SolidBrush(f2)) g.FillPath(b2, p2);
                                    using (Pen pen2 = new Pen(shov ? Color.White : Color.FromArgb((int)(95 * _subRingProg), _accent), 1f)) g.DrawPath(pen2, p2);
                                }
                                double sRad = (startDeg + (si + 0.5) * subStep - 90.0) * Math.PI / 180.0;
                                float sR = (Ring2InR + r2Out) * 0.5f;
                                float sx = cx + (float)Math.Cos(sRad) * sR;
                                float sy = cy + (float)Math.Sin(sRad) * sR;
                                using (SolidBrush stb = new SolidBrush(shov ? Color.FromArgb(12, 16, 26) : Color.White))
                                    g.DrawString(subs[si].Label, _fSub, stb, new RectangleF(sx - 30f, sy - 8f, 60f, 16f), _sfC);
                            }
                        }
                    }

                    // Center Hub Disk + Progress Arc
                    RectangleF hub = new RectangleF(cx - InnerR, cy - InnerR, InnerR * 2f, InnerR * 2f);
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(244, 15, 18, 26))) g.FillEllipse(hb, hub);
                    using (Pen hpen = new Pen(_dragOver ? _accent : Color.FromArgb(62, 255, 255, 255), _dragOver ? 2f : 1.2f))
                        g.DrawEllipse(hpen, hub);

                    if (_isBusy || _isDone)
                    {
                        Color arcCol = _isDone ? Color.FromArgb(52, 211, 153) : _accent;
                        using (Pen ap = new Pen(arcCol, 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            g.DrawArc(ap, cx - InnerR + 4f, cy - InnerR + 4f, (InnerR - 4f) * 2f, (InnerR - 4f) * 2f, -90f, 360f * (_busyPct / 100f));
                        using (SolidBrush cb = new SolidBrush(arcCol))
                            g.DrawString(_isDone ? "✓" : (_busyPct + "%"), _fCenter, cb, new RectangleF(cx - 44f, cy - 16f, 88f, 20f), _sfC);
                        using (SolidBrush cs = new SolidBrush(Color.FromArgb(170, 185, 205)))
                            g.DrawString(_busySubText, _fCenterSub, cs, new RectangleF(cx - 44f, cy + 5f, 88f, 16f), _sfC);
                    }
                    else
                    {
                        string topLbl = _dragOver ? "DROP" : (_files.Count > 0 ? (_files.Count + " file" + (_files.Count == 1 ? "" : "s")) : "DROP");
                        string botLbl = (_flipProg >= 0.5f) ? "TOOLS · Tab" : "FORMAT · Tab";
                        using (SolidBrush cb = new SolidBrush(Color.White))
                            g.DrawString(topLbl, _fCenter, cb, new RectangleF(cx - 46f, cy - 15f, 92f, 18f), _sfC);
                        using (SolidBrush cs = new SolidBrush(_accent))
                            g.DrawString(botLbl, _fCenterSub, cs, new RectangleF(cx - 46f, cy + 5f, 92f, 14f), _sfC);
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
                if (_converter != null) _converter.OnQueueChanged -= OnConverterQueueUpdate;
                if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); }
                if (_autoCloseTimer != null) { _autoCloseTimer.Stop(); _autoCloseTimer.Dispose(); }
                if (_layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; }
                _fMain.Dispose(); _fSub.Dispose(); _fCenter.Dispose(); _fCenterSub.Dispose(); _sfC.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
