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
    /// Phase 3A: Built-in Interactive Image Crop & Annotation Studio (Filee-style).
    /// Features:
    /// - Interactive 8-handle Crop box with rule-of-thirds overlay & live pixel readout
    /// - Aspect Ratio Radial Disc near cursor on pressing 'A' (Free, Orig, 1:1, 4:3, 3:2, 16:9, 9:16)
    /// - Batch workflow ("Save & Next" / Enter) for multi-image sets
    /// - Vector Annotations: Arrow, Rectangle, Highlight, Text, Numbered Markers (1, 2, 3...) + Ctrl+Z Undo
    /// - Hardware-accelerated double-buffered GDI+ rendering with Obsidian Glass aesthetic
    /// </summary>
    public class ImageEditorForm : Form
    {
        public enum EditorTool
        {
            Crop = 0,
            Arrow = 1,
            Rect = 2,
            Highlight = 3,
            Text = 4,
            Marker = 5
        }

        private class AnnotationItem
        {
            public EditorTool Tool;
            public float X1, Y1, X2, Y2; // normalized 0..1 image coordinates
            public Color Color;
            public float StrokeWidth;
            public string Text;
            public int Number;
        }

        private class AspectPreset
        {
            public string Label;
            public float Ratio; // 0 = Free, -1 = Original
            public AspectPreset(string label, float ratio) { Label = label; Ratio = ratio; }
        }

        private readonly List<string> _files = new List<string>();
        private int _currentIndex = 0;
        private Bitmap _sourceBmp;
        private RectangleF _imgDrawRect;

        private EditorTool _activeTool = EditorTool.Crop;
        private Color _activeColor = Color.FromArgb(56, 189, 248);
        private float _strokeWidth = 3.5f;

        // Crop rectangle in normalized image coords (0..1)
        private RectangleF _cropNorm = new RectangleF(0f, 0f, 1f, 1f);
        private float _lockedAspect = 0f; // 0 = free
        private string _aspectLabel = "Free";

        // Aspect Ratio Disc (toggled via 'A' near cursor)
        private bool _discOpen = false;
        private Point _discCenter;
        private int _discHover = -1;
        private readonly AspectPreset[] _aspects = new AspectPreset[]
        {
            new AspectPreset("Free", 0f),
            new AspectPreset("Orig", -1f),
            new AspectPreset("1:1", 1f),
            new AspectPreset("4:3", 4f / 3f),
            new AspectPreset("3:2", 3f / 2f),
            new AspectPreset("16:9", 16f / 9f),
            new AspectPreset("9:16", 9f / 16f)
        };

        // Drag / draw state
        private bool _isDragging = false;
        private string _dragHandle = ""; // "move", "nw", "n", "ne", "e", "se", "s", "sw", "w"
        private PointF _dragStartNorm;
        private RectangleF _cropBeforeDrag;

        private readonly List<AnnotationItem> _annotations = new List<AnnotationItem>();
        private AnnotationItem _draftAnnotation = null;
        private int _nextMarkerNum = 1;

        // Toolbar hit rects
        private readonly List<KeyValuePair<Rectangle, string>> _toolButtons = new List<KeyValuePair<Rectangle, string>>();
        private readonly List<KeyValuePair<Rectangle, Color>> _colorSwatches = new List<KeyValuePair<Rectangle, Color>>();
        private readonly List<KeyValuePair<Rectangle, string>> _actionButtons = new List<KeyValuePair<Rectangle, string>>();
        private string _hoverBtn = "";
        private string _statusMsg = "Press [A] for Aspect Ratio Disc • Drag handles to crop • [Enter] Save";

        // Inline text box for Text annotation
        private TextBox _inlineText;
        private PointF _inlineTextNorm;

        private readonly Font _fUi = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private readonly Font _fSmall = new Font("Segoe UI", 8.2f, FontStyle.Regular);
        private readonly Font _fHud = new Font("Cascadia Mono", 9f, FontStyle.Bold);
        private readonly Font _fDisc = new Font("Segoe UI", 9f, FontStyle.Bold);
        private readonly StringFormat _sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        private const int TopBarH = 54;
        private const int BottomBarH = 44;

        public ImageEditorForm(List<string> imageFiles, EditorTool initialTool)
        {
            if (imageFiles != null)
            {
                for (int i = 0; i < imageFiles.Count; i++)
                {
                    if (!string.IsNullOrEmpty(imageFiles[i]) && File.Exists(imageFiles[i]))
                        _files.Add(imageFiles[i]);
                }
            }
            _activeTool = initialTool;

            Text = "AuraWall Image Studio";
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = Color.FromArgb(10, 12, 20);
            ForeColor = Color.FromArgb(248, 250, 252);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1120, 740);
            MinimumSize = new Size(760, 520);
            KeyPreview = true;

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            _inlineText = new TextBox();
            _inlineText.Visible = false;
            _inlineText.BackColor = Color.FromArgb(20, 24, 38);
            _inlineText.ForeColor = Color.White;
            _inlineText.BorderStyle = BorderStyle.FixedSingle;
            _inlineText.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            _inlineText.Width = 220;
            _inlineText.KeyDown += InlineText_KeyDown;
            Controls.Add(_inlineText);

            Load += delegate
            {
                try { Win32Desktop.EnableDarkTitleBar(Handle); } catch { }
                LoadCurrentImage();
            };
        }

        private void LoadCurrentImage()
        {
            if (_sourceBmp != null) { _sourceBmp.Dispose(); _sourceBmp = null; }
            _annotations.Clear();
            _draftAnnotation = null;
            _nextMarkerNum = 1;
            _cropNorm = new RectangleF(0f, 0f, 1f, 1f);
            _lockedAspect = 0f;
            _aspectLabel = "Free";
            _discOpen = false;

            if (_files.Count == 0)
            {
                _statusMsg = "No image loaded.";
                Invalidate();
                return;
            }
            if (_currentIndex < 0) _currentIndex = 0;
            if (_currentIndex >= _files.Count) _currentIndex = _files.Count - 1;

            string path = _files[_currentIndex];
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var tmp = Image.FromStream(fs))
                {
                    _sourceBmp = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(_sourceBmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
                    }
                }
                Text = "AuraWall Image Studio — " + Path.GetFileName(path) + " (" + (_currentIndex + 1) + "/" + _files.Count + ")";
                _statusMsg = "[A] Aspect Ratio Disc  •  [C] Crop  •  [1-5] Annotate  •  [Ctrl+Z] Undo  •  [Enter] Save" + (_files.Count > 1 ? " & Next" : "");
            }
            catch (Exception ex)
            {
                _statusMsg = "Failed to load image: " + ex.Message;
            }
            Invalidate();
        }

        private RectangleF ComputeImageDrawRect()
        {
            if (_sourceBmp == null) return RectangleF.Empty;
            int pad = 28;
            float availW = Math.Max(64, ClientSize.Width - pad * 2);
            float availH = Math.Max(64, ClientSize.Height - TopBarH - BottomBarH - pad * 2);
            float imgAspect = (float)_sourceBmp.Width / Math.Max(1, _sourceBmp.Height);
            float boxAspect = availW / availH;
            float w, h;
            if (imgAspect > boxAspect)
            {
                w = availW;
                h = w / imgAspect;
            }
            else
            {
                h = availH;
                w = h * imgAspect;
            }
            float x = (ClientSize.Width - w) * 0.5f;
            float y = TopBarH + (ClientSize.Height - TopBarH - BottomBarH - h) * 0.5f;
            return new RectangleF(x, y, w, h);
        }

        private PointF ScreenToNorm(Point pt)
        {
            if (_imgDrawRect.Width <= 1 || _imgDrawRect.Height <= 1) return PointF.Empty;
            float nx = (pt.X - _imgDrawRect.X) / _imgDrawRect.Width;
            float ny = (pt.Y - _imgDrawRect.Y) / _imgDrawRect.Height;
            return new PointF(Clamp01(nx), Clamp01(ny));
        }

        private PointF NormToScreen(float nx, float ny)
        {
            return new PointF(_imgDrawRect.X + nx * _imgDrawRect.Width, _imgDrawRect.Y + ny * _imgDrawRect.Height);
        }

        private RectangleF CropScreenRect()
        {
            return new RectangleF(
                _imgDrawRect.X + _cropNorm.X * _imgDrawRect.Width,
                _imgDrawRect.Y + _cropNorm.Y * _imgDrawRect.Height,
                _cropNorm.Width * _imgDrawRect.Width,
                _cropNorm.Height * _imgDrawRect.Height);
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        private void ApplyAspectRatio(AspectPreset preset)
        {
            _aspectLabel = preset.Label;
            if (_sourceBmp == null) return;
            float imgAspect = (float)_sourceBmp.Width / Math.Max(1, _sourceBmp.Height);
            if (preset.Ratio == 0f)
            {
                _lockedAspect = 0f;
                return;
            }
            float targetRatio = preset.Ratio < 0f ? imgAspect : preset.Ratio;
            _lockedAspect = targetRatio;

            // Fit largest centered crop box with targetRatio inside current image
            float cx = _cropNorm.X + _cropNorm.Width * 0.5f;
            float cy = _cropNorm.Y + _cropNorm.Height * 0.5f;
            float curPxW = _cropNorm.Width * _sourceBmp.Width;
            float curPxH = _cropNorm.Height * _sourceBmp.Height;
            float newPxW = curPxW;
            float newPxH = newPxW / targetRatio;
            if (newPxH > _sourceBmp.Height)
            {
                newPxH = _sourceBmp.Height;
                newPxW = newPxH * targetRatio;
            }
            if (newPxW > _sourceBmp.Width)
            {
                newPxW = _sourceBmp.Width;
                newPxH = newPxW / targetRatio;
            }
            float nw = Clamp01(newPxW / _sourceBmp.Width);
            float nh = Clamp01(newPxH / _sourceBmp.Height);
            float nx = Clamp01(cx - nw * 0.5f);
            float ny = Clamp01(cy - nh * 0.5f);
            if (nx + nw > 1f) nx = 1f - nw;
            if (ny + nh > 1f) ny = 1f - nh;
            _cropNorm = new RectangleF(nx, ny, nw, nh);
            _statusMsg = "Aspect ratio locked: " + preset.Label;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_inlineText.Visible) return;

            if (e.KeyCode == Keys.A && !e.Control)
            {
                _activeTool = EditorTool.Crop;
                _discOpen = !_discOpen;
                if (_discOpen)
                {
                    Point cur = PointToClient(Cursor.Position);
                    int r = 112;
                    int cx = Math.Max(r + 12, Math.Min(ClientSize.Width - r - 12, cur.X));
                    int cy = Math.Max(TopBarH + r + 12, Math.Min(ClientSize.Height - BottomBarH - r - 12, cur.Y));
                    _discCenter = new Point(cx, cy);
                    _discHover = -1;
                }
                Invalidate();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                if (_discOpen) { _discOpen = false; Invalidate(); e.Handled = true; return; }
                Close();
                return;
            }
            if (e.Control && e.KeyCode == Keys.Z)
            {
                if (_annotations.Count > 0)
                {
                    _annotations.RemoveAt(_annotations.Count - 1);
                    Invalidate();
                }
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.C && !e.Control) { _activeTool = EditorTool.Crop; Invalidate(); return; }
            if (e.KeyCode == Keys.D1) { _activeTool = EditorTool.Arrow; Invalidate(); return; }
            if (e.KeyCode == Keys.D2) { _activeTool = EditorTool.Rect; Invalidate(); return; }
            if (e.KeyCode == Keys.D3) { _activeTool = EditorTool.Highlight; Invalidate(); return; }
            if (e.KeyCode == Keys.D4) { _activeTool = EditorTool.Text; Invalidate(); return; }
            if (e.KeyCode == Keys.D5) { _activeTool = EditorTool.Marker; Invalidate(); return; }
            if (e.KeyCode == Keys.Enter)
            {
                SaveCurrent(true);
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void InlineText_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                string txt = (_inlineText.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(txt))
                {
                    _annotations.Add(new AnnotationItem
                    {
                        Tool = EditorTool.Text,
                        X1 = _inlineTextNorm.X,
                        Y1 = _inlineTextNorm.Y,
                        Color = _activeColor,
                        StrokeWidth = _strokeWidth,
                        Text = txt
                    });
                }
                _inlineText.Visible = false;
                _inlineText.Text = "";
                Focus();
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _inlineText.Visible = false;
                _inlineText.Text = "";
                Focus();
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private string HitTestCropHandle(Point pt)
        {
            RectangleF cr = CropScreenRect();
            float tol = 11f;
            bool left = Math.Abs(pt.X - cr.Left) <= tol;
            bool right = Math.Abs(pt.X - cr.Right) <= tol;
            bool top = Math.Abs(pt.Y - cr.Top) <= tol;
            bool bottom = Math.Abs(pt.Y - cr.Bottom) <= tol;
            if (left && top) return "nw";
            if (right && top) return "ne";
            if (left && bottom) return "sw";
            if (right && bottom) return "se";
            if (top && pt.X >= cr.Left && pt.X <= cr.Right) return "n";
            if (bottom && pt.X >= cr.Left && pt.X <= cr.Right) return "s";
            if (left && pt.Y >= cr.Top && pt.Y <= cr.Bottom) return "w";
            if (right && pt.Y >= cr.Top && pt.Y <= cr.Bottom) return "e";
            if (cr.Contains(pt)) return "move";
            return "";
        }

        private int HitTestDisc(Point pt)
        {
            if (!_discOpen) return -1;
            float dx = pt.X - _discCenter.X;
            float dy = pt.Y - _discCenter.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist < 28f || dist > 110f) return -1;
            double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            ang = (ang + 360.0 + 90.0) % 360.0;
            float sweep = 360f / _aspects.Length;
            int idx = (int)(ang / sweep);
            if (idx < 0) idx = 0;
            if (idx >= _aspects.Length) idx = _aspects.Length - 1;
            return idx;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (_inlineText.Visible)
            {
                _inlineText.Visible = false;
                Focus();
            }

            // 1. Aspect Ratio Disc click
            if (_discOpen)
            {
                int hit = HitTestDisc(e.Location);
                if (hit >= 0) ApplyAspectRatio(_aspects[hit]);
                _discOpen = false;
                Invalidate();
                return;
            }

            // 2. Top toolbar buttons
            for (int i = 0; i < _toolButtons.Count; i++)
            {
                if (_toolButtons[i].Key.Contains(e.Location))
                {
                    string id = _toolButtons[i].Value;
                    if (id == "crop") _activeTool = EditorTool.Crop;
                    else if (id == "arrow") _activeTool = EditorTool.Arrow;
                    else if (id == "rect") _activeTool = EditorTool.Rect;
                    else if (id == "highlight") _activeTool = EditorTool.Highlight;
                    else if (id == "text") _activeTool = EditorTool.Text;
                    else if (id == "marker") _activeTool = EditorTool.Marker;
                    else if (id == "aspect")
                    {
                        _activeTool = EditorTool.Crop;
                        _discOpen = true;
                        _discCenter = new Point(ClientSize.Width / 2, ClientSize.Height / 2);
                    }
                    Invalidate();
                    return;
                }
            }
            for (int i = 0; i < _colorSwatches.Count; i++)
            {
                if (_colorSwatches[i].Key.Contains(e.Location))
                {
                    _activeColor = _colorSwatches[i].Value;
                    Invalidate();
                    return;
                }
            }
            for (int i = 0; i < _actionButtons.Count; i++)
            {
                if (_actionButtons[i].Key.Contains(e.Location))
                {
                    string act = _actionButtons[i].Value;
                    if (act == "undo" && _annotations.Count > 0) { _annotations.RemoveAt(_annotations.Count - 1); Invalidate(); }
                    else if (act == "reset") { _cropNorm = new RectangleF(0, 0, 1, 1); _lockedAspect = 0f; _aspectLabel = "Free"; _annotations.Clear(); _nextMarkerNum = 1; Invalidate(); }
                    else if (act == "save") { SaveCurrent(false); }
                    else if (act == "savenext") { SaveCurrent(true); }
                    return;
                }
            }

            if (_sourceBmp == null || !_imgDrawRect.Contains(e.Location)) return;

            PointF norm = ScreenToNorm(e.Location);
            if (_activeTool == EditorTool.Crop)
            {
                _dragHandle = HitTestCropHandle(e.Location);
                if (!string.IsNullOrEmpty(_dragHandle))
                {
                    _isDragging = true;
                    _dragStartNorm = norm;
                    _cropBeforeDrag = _cropNorm;
                }
            }
            else if (_activeTool == EditorTool.Text)
            {
                _inlineTextNorm = norm;
                _inlineText.Location = new Point(Math.Min(ClientSize.Width - 230, e.X), Math.Min(ClientSize.Height - 80, e.Y));
                _inlineText.Text = "";
                _inlineText.Visible = true;
                _inlineText.Focus();
            }
            else if (_activeTool == EditorTool.Marker)
            {
                _annotations.Add(new AnnotationItem
                {
                    Tool = EditorTool.Marker,
                    X1 = norm.X,
                    Y1 = norm.Y,
                    Color = _activeColor,
                    Number = _nextMarkerNum++
                });
                Invalidate();
            }
            else
            {
                _isDragging = true;
                _draftAnnotation = new AnnotationItem
                {
                    Tool = _activeTool,
                    X1 = norm.X,
                    Y1 = norm.Y,
                    X2 = norm.X,
                    Y2 = norm.Y,
                    Color = _activeColor,
                    StrokeWidth = _strokeWidth
                };
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_discOpen)
            {
                int h = HitTestDisc(e.Location);
                if (h != _discHover) { _discHover = h; Invalidate(); }
                return;
            }

            if (!_isDragging)
            {
                string hb = "";
                for (int i = 0; i < _toolButtons.Count; i++) if (_toolButtons[i].Key.Contains(e.Location)) hb = _toolButtons[i].Value;
                for (int i = 0; i < _actionButtons.Count; i++) if (_actionButtons[i].Key.Contains(e.Location)) hb = _actionButtons[i].Value;
                if (hb != _hoverBtn) { _hoverBtn = hb; Invalidate(); }

                if (_activeTool == EditorTool.Crop && _sourceBmp != null)
                {
                    string h = HitTestCropHandle(e.Location);
                    if (h == "nw" || h == "se") Cursor = Cursors.SizeNWSE;
                    else if (h == "ne" || h == "sw") Cursor = Cursors.SizeNESW;
                    else if (h == "n" || h == "s") Cursor = Cursors.SizeNS;
                    else if (h == "w" || h == "e") Cursor = Cursors.SizeWE;
                    else if (h == "move") Cursor = Cursors.SizeAll;
                    else Cursor = Cursors.Default;
                }
                else
                {
                    Cursor = _imgDrawRect.Contains(e.Location) ? Cursors.Cross : Cursors.Default;
                }
                return;
            }

            PointF norm = ScreenToNorm(e.Location);
            if (_activeTool == EditorTool.Crop && !string.IsNullOrEmpty(_dragHandle))
            {
                float dx = norm.X - _dragStartNorm.X;
                float dy = norm.Y - _dragStartNorm.Y;
                float l = _cropBeforeDrag.Left;
                float t = _cropBeforeDrag.Top;
                float r = _cropBeforeDrag.Right;
                float b = _cropBeforeDrag.Bottom;
                const float minSz = 0.04f;

                if (_dragHandle == "move")
                {
                    float w = _cropBeforeDrag.Width;
                    float h = _cropBeforeDrag.Height;
                    l = Math.Max(0f, Math.Min(1f - w, l + dx));
                    t = Math.Max(0f, Math.Min(1f - h, t + dy));
                    _cropNorm = new RectangleF(l, t, w, h);
                }
                else
                {
                    if (_dragHandle.Contains("w")) l = Math.Max(0f, Math.Min(r - minSz, l + dx));
                    if (_dragHandle.Contains("e")) r = Math.Min(1f, Math.Max(l + minSz, r + dx));
                    if (_dragHandle.Contains("n")) t = Math.Max(0f, Math.Min(b - minSz, t + dy));
                    if (_dragHandle.Contains("s")) b = Math.Min(1f, Math.Max(t + minSz, b + dy));

                    float w = r - l;
                    float h = b - t;
                    if (_lockedAspect > 0f && _sourceBmp != null)
                    {
                        float imgAspect = (float)_sourceBmp.Width / Math.Max(1, _sourceBmp.Height);
                        float normRatio = _lockedAspect / imgAspect;
                        h = w / normRatio;
                        if (t + h > 1f) { h = 1f - t; w = h * normRatio; }
                        if (l + w > 1f) { w = 1f - l; h = w / normRatio; }
                    }
                    _cropNorm = new RectangleF(l, t, Math.Max(minSz, w), Math.Max(minSz, h));
                }
                Invalidate();
            }
            else if (_draftAnnotation != null)
            {
                _draftAnnotation.X2 = norm.X;
                _draftAnnotation.Y2 = norm.Y;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _dragHandle = "";
            if (_draftAnnotation != null)
            {
                float dist = (float)Math.Sqrt(Math.Pow(_draftAnnotation.X2 - _draftAnnotation.X1, 2) + Math.Pow(_draftAnnotation.Y2 - _draftAnnotation.Y1, 2));
                if (dist > 0.008f) _annotations.Add(_draftAnnotation);
                _draftAnnotation = null;
                Invalidate();
            }
        }

        private void SaveCurrent(bool advanceBatch)
        {
            if (_sourceBmp == null || _files.Count == 0) return;
            string srcPath = _files[_currentIndex];
            string dir = Path.GetDirectoryName(srcPath) ?? "";
            string name = Path.GetFileNameWithoutExtension(srcPath);
            string ext = (Path.GetExtension(srcPath) ?? ".png").ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") ext = ".png";
            string outPath = Path.Combine(dir, name + "_edited" + ext);
            int idx = 1;
            while (File.Exists(outPath)) { outPath = Path.Combine(dir, name + "_edited_" + (idx++) + ext); }

            int cx = Math.Max(0, Math.Min(_sourceBmp.Width - 1, (int)Math.Round(_cropNorm.X * _sourceBmp.Width)));
            int cy = Math.Max(0, Math.Min(_sourceBmp.Height - 1, (int)Math.Round(_cropNorm.Y * _sourceBmp.Height)));
            int cw = Math.Max(1, Math.Min(_sourceBmp.Width - cx, (int)Math.Round(_cropNorm.Width * _sourceBmp.Width)));
            int ch = Math.Max(1, Math.Min(_sourceBmp.Height - cy, (int)Math.Round(_cropNorm.Height * _sourceBmp.Height)));

            try
            {
                using (var fullCanvas = new Bitmap(_sourceBmp.Width, _sourceBmp.Height, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(fullCanvas))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(_sourceBmp, 0, 0, _sourceBmp.Width, _sourceBmp.Height);
                        RectangleF fullRect = new RectangleF(0, 0, _sourceBmp.Width, _sourceBmp.Height);
                        float scale = Math.Max(1f, _sourceBmp.Width / Math.Max(400f, _imgDrawRect.Width));
                        for (int i = 0; i < _annotations.Count; i++)
                            DrawAnnotation(g, _annotations[i], fullRect, scale);
                    }

                    using (var cropped = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
                    {
                        using (var g2 = Graphics.FromImage(cropped))
                        {
                            g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g2.DrawImage(fullCanvas, new Rectangle(0, 0, cw, ch), new Rectangle(cx, cy, cw, ch), GraphicsUnit.Pixel);
                        }
                        ImageFormat fmt = (ext == ".jpg" || ext == ".jpeg") ? ImageFormat.Jpeg : ImageFormat.Png;
                        cropped.Save(outPath, fmt);
                    }
                }

                _statusMsg = "Saved: " + Path.GetFileName(outPath) + " (" + cw + "x" + ch + ")";
                if (advanceBatch && _currentIndex + 1 < _files.Count)
                {
                    _currentIndex++;
                    LoadCurrentImage();
                }
                else
                {
                    Invalidate();
                }
            }
            catch (Exception ex)
            {
                _statusMsg = "Save failed: " + ex.Message;
                Invalidate();
            }
        }

        private void DrawAnnotation(Graphics g, AnnotationItem a, RectangleF rect, float scale)
        {
            float x1 = rect.X + a.X1 * rect.Width;
            float y1 = rect.Y + a.Y1 * rect.Height;
            float x2 = rect.X + a.X2 * rect.Width;
            float y2 = rect.Y + a.Y2 * rect.Height;
            float w = Math.Max(2f, a.StrokeWidth * scale);

            if (a.Tool == EditorTool.Arrow)
            {
                using (var pen = new Pen(a.Color, w))
                using (var cap = new AdjustableArrowCap(4.5f, 5.5f, true))
                {
                    pen.StartCap = LineCap.Round;
                    pen.CustomEndCap = cap;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
            else if (a.Tool == EditorTool.Rect)
            {
                RectangleF r = new RectangleF(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
                using (var pen = new Pen(a.Color, w))
                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            }
            else if (a.Tool == EditorTool.Highlight)
            {
                RectangleF r = new RectangleF(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
                using (var br = new SolidBrush(Color.FromArgb(95, a.Color)))
                    g.FillRectangle(br, r);
            }
            else if (a.Tool == EditorTool.Text && !string.IsNullOrEmpty(a.Text))
            {
                using (var tf = new Font("Segoe UI", 13f * scale, FontStyle.Bold))
                {
                    SizeF sz = g.MeasureString(a.Text, tf);
                    RectangleF bg = new RectangleF(x1 - 6 * scale, y1 - 3 * scale, sz.Width + 12 * scale, sz.Height + 6 * scale);
                    using (var brBg = new SolidBrush(Color.FromArgb(190, 8, 12, 22)))
                    using (var brTxt = new SolidBrush(a.Color))
                    {
                        g.FillRectangle(brBg, bg);
                        g.DrawString(a.Text, tf, brTxt, x1, y1);
                    }
                }
            }
            else if (a.Tool == EditorTool.Marker)
            {
                float r = 14f * scale;
                RectangleF cr = new RectangleF(x1 - r, y1 - r, r * 2, r * 2);
                using (var br = new SolidBrush(a.Color))
                using (var pen = new Pen(Color.White, 2f * scale))
                using (var mf = new Font("Segoe UI", 10.5f * scale, FontStyle.Bold))
                using (var brNum = new SolidBrush(Color.FromArgb(10, 12, 20)))
                {
                    g.FillEllipse(br, cr);
                    g.DrawEllipse(pen, cr);
                    g.DrawString(a.Number.ToString(), mf, brNum, cr, _sfC);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            g.Clear(Color.FromArgb(10, 12, 20));
            _imgDrawRect = ComputeImageDrawRect();

            // 1. Draw image + annotations + crop overlay
            if (_sourceBmp != null && _imgDrawRect.Width > 1)
            {
                g.DrawImage(_sourceBmp, _imgDrawRect);

                for (int i = 0; i < _annotations.Count; i++)
                    DrawAnnotation(g, _annotations[i], _imgDrawRect, 1f);
                if (_draftAnnotation != null)
                    DrawAnnotation(g, _draftAnnotation, _imgDrawRect, 1f);

                // Dim outside crop area
                RectangleF cr = CropScreenRect();
                using (var dim = new SolidBrush(Color.FromArgb(148, 4, 6, 12)))
                {
                    g.FillRectangle(dim, _imgDrawRect.Left, _imgDrawRect.Top, _imgDrawRect.Width, Math.Max(0, cr.Top - _imgDrawRect.Top));
                    g.FillRectangle(dim, _imgDrawRect.Left, cr.Bottom, _imgDrawRect.Width, Math.Max(0, _imgDrawRect.Bottom - cr.Bottom));
                    g.FillRectangle(dim, _imgDrawRect.Left, cr.Top, Math.Max(0, cr.Left - _imgDrawRect.Left), cr.Height);
                    g.FillRectangle(dim, cr.Right, cr.Top, Math.Max(0, _imgDrawRect.Right - cr.Right), cr.Height);
                }

                // Rule of thirds + crisp 1px border + handles
                using (var gridPen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f))
                {
                    g.DrawLine(gridPen, cr.Left + cr.Width / 3f, cr.Top, cr.Left + cr.Width / 3f, cr.Bottom);
                    g.DrawLine(gridPen, cr.Left + cr.Width * 2f / 3f, cr.Top, cr.Left + cr.Width * 2f / 3f, cr.Bottom);
                    g.DrawLine(gridPen, cr.Left, cr.Top + cr.Height / 3f, cr.Right, cr.Top + cr.Height / 3f);
                    g.DrawLine(gridPen, cr.Left, cr.Top + cr.Height * 2f / 3f, cr.Right, cr.Top + cr.Height * 2f / 3f);
                }
                using (var rim = new Pen(Color.FromArgb(220, 56, 189, 248), 1.5f))
                    g.DrawRectangle(rim, cr.X, cr.Y, cr.Width, cr.Height);

                if (_activeTool == EditorTool.Crop)
                {
                    PointF[] handles = new PointF[]
                    {
                        new PointF(cr.Left, cr.Top), new PointF(cr.Right, cr.Top),
                        new PointF(cr.Left, cr.Bottom), new PointF(cr.Right, cr.Bottom),
                        new PointF(cr.Left + cr.Width * 0.5f, cr.Top), new PointF(cr.Left + cr.Width * 0.5f, cr.Bottom),
                        new PointF(cr.Left, cr.Top + cr.Height * 0.5f), new PointF(cr.Right, cr.Top + cr.Height * 0.5f)
                    };
                    using (var brH = new SolidBrush(Color.White))
                    using (var penH = new Pen(Color.FromArgb(56, 189, 248), 1.5f))
                    {
                        for (int i = 0; i < handles.Length; i++)
                        {
                            RectangleF hr = new RectangleF(handles[i].X - 4.5f, handles[i].Y - 4.5f, 9f, 9f);
                            g.FillEllipse(brH, hr);
                            g.DrawEllipse(penH, hr);
                        }
                    }
                }

                // Live crop dimensions pill
                int pxW = Math.Max(1, (int)Math.Round(_cropNorm.Width * _sourceBmp.Width));
                int pxH = Math.Max(1, (int)Math.Round(_cropNorm.Height * _sourceBmp.Height));
                string dimTxt = pxW + " × " + pxH + "  •  " + _aspectLabel;
                RectangleF dimPill = new RectangleF(cr.Left + 8, Math.Max(TopBarH + 6, cr.Top - 28), 164, 22);
                using (var brP = new SolidBrush(Color.FromArgb(215, 14, 18, 30)))
                using (var penP = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                using (var brT = new SolidBrush(Color.FromArgb(224, 242, 254)))
                {
                    g.FillRectangle(brP, dimPill);
                    g.DrawRectangle(penP, dimPill.X, dimPill.Y, dimPill.Width, dimPill.Height);
                    g.DrawString(dimTxt, _fHud, brT, dimPill, _sfC);
                }
            }

            // 2. Top Obsidian Glass Toolbar
            PaintTopBar(g);

            // 3. Bottom Status Bar
            PaintBottomBar(g);

            // 4. Aspect Ratio Radial Disc (if open via 'A')
            if (_discOpen) PaintAspectDisc(g);
        }

        private void PaintTopBar(Graphics g)
        {
            _toolButtons.Clear();
            _colorSwatches.Clear();
            _actionButtons.Clear();

            using (var brBar = new SolidBrush(Color.FromArgb(235, 14, 18, 30)))
            using (var penSep = new Pen(Color.FromArgb(36, 255, 255, 255), 1f))
            {
                g.FillRectangle(brBar, 0, 0, ClientSize.Width, TopBarH);
                g.DrawLine(penSep, 0, TopBarH - 1, ClientSize.Width, TopBarH - 1);
            }

            string[,] tools = new string[,]
            {
                { "crop", "✂ Crop [C]" },
                { "aspect", "◎ Ratio [A]" },
                { "arrow", "↗ Arrow [1]" },
                { "rect", "▭ Box [2]" },
                { "highlight", "▮ Mark [3]" },
                { "text", "T Text [4]" },
                { "marker", "① Pin [5]" }
            };

            int x = 14;
            for (int i = 0; i < tools.GetLength(0); i++)
            {
                string id = tools[i, 0];
                string lbl = tools[i, 1];
                int bw = 88;
                Rectangle r = new Rectangle(x, 11, bw, 32);
                _toolButtons.Add(new KeyValuePair<Rectangle, string>(r, id));

                bool active = (id == "crop" && _activeTool == EditorTool.Crop) ||
                              (id == "arrow" && _activeTool == EditorTool.Arrow) ||
                              (id == "rect" && _activeTool == EditorTool.Rect) ||
                              (id == "highlight" && _activeTool == EditorTool.Highlight) ||
                              (id == "text" && _activeTool == EditorTool.Text) ||
                              (id == "marker" && _activeTool == EditorTool.Marker) ||
                              (id == "aspect" && _discOpen);
                bool hov = _hoverBtn == id;
                DrawPillButton(g, r, lbl, active, hov, false);
                x += bw + 6;
            }

            // Color swatches
            x += 8;
            Color[] palette = new Color[]
            {
                Color.FromArgb(56, 189, 248),
                Color.FromArgb(244, 63, 94),
                Color.FromArgb(245, 158, 11),
                Color.FromArgb(16, 185, 129),
                Color.FromArgb(248, 250, 252)
            };
            for (int i = 0; i < palette.Length; i++)
            {
                Rectangle sr = new Rectangle(x, 17, 20, 20);
                _colorSwatches.Add(new KeyValuePair<Rectangle, Color>(sr, palette[i]));
                using (var br = new SolidBrush(palette[i])) g.FillEllipse(br, sr);
                if (palette[i].ToArgb() == _activeColor.ToArgb())
                {
                    using (var pen = new Pen(Color.White, 2f))
                        g.DrawEllipse(pen, sr.X - 2, sr.Y - 2, sr.Width + 4, sr.Height + 4);
                }
                x += 26;
            }

            // Right-aligned action buttons
            int rx = ClientSize.Width - 14;
            string saveLbl = (_files.Count > 1 && _currentIndex + 1 < _files.Count) ? "Save & Next ↵" : "Save Image ↵";
            string saveId = (_files.Count > 1 && _currentIndex + 1 < _files.Count) ? "savenext" : "save";
            Rectangle rSave = new Rectangle(rx - 124, 11, 124, 32);
            _actionButtons.Add(new KeyValuePair<Rectangle, string>(rSave, saveId));
            DrawPillButton(g, rSave, saveLbl, true, _hoverBtn == saveId, true);

            Rectangle rReset = new Rectangle(rSave.Left - 78, 11, 70, 32);
            _actionButtons.Add(new KeyValuePair<Rectangle, string>(rReset, "reset"));
            DrawPillButton(g, rReset, "Reset", false, _hoverBtn == "reset", false);

            Rectangle rUndo = new Rectangle(rReset.Left - 74, 11, 66, 32);
            _actionButtons.Add(new KeyValuePair<Rectangle, string>(rUndo, "undo"));
            DrawPillButton(g, rUndo, "Undo", false, _hoverBtn == "undo", false);
        }

        private void PaintBottomBar(Graphics g)
        {
            int y = ClientSize.Height - BottomBarH;
            using (var br = new SolidBrush(Color.FromArgb(235, 14, 18, 30)))
            using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
            using (var brT = new SolidBrush(Color.FromArgb(180, 195, 217)))
            using (var sfL = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(br, 0, y, ClientSize.Width, BottomBarH);
                g.DrawLine(pen, 0, y, ClientSize.Width, y);
                g.DrawString(_statusMsg, _fSmall, brT, new RectangleF(16, y, ClientSize.Width - 32, BottomBarH), sfL);
            }
        }

        private void PaintAspectDisc(Graphics g)
        {
            float outerR = 108f;
            float innerR = 30f;
            float sweep = 360f / _aspects.Length;

            using (var bg = new SolidBrush(Color.FromArgb(228, 12, 16, 28)))
            using (var rim = new Pen(Color.FromArgb(110, 56, 189, 248), 1.5f))
            {
                g.FillEllipse(bg, _discCenter.X - outerR, _discCenter.Y - outerR, outerR * 2, outerR * 2);
                g.DrawEllipse(rim, _discCenter.X - outerR, _discCenter.Y - outerR, outerR * 2, outerR * 2);
            }

            for (int i = 0; i < _aspects.Length; i++)
            {
                float startDeg = -90f + i * sweep;
                bool hov = (i == _discHover);
                bool active = (_aspects[i].Label == _aspectLabel);
                if (hov || active)
                {
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddArc(_discCenter.X - outerR + 3, _discCenter.Y - outerR + 3, (outerR - 3) * 2, (outerR - 3) * 2, startDeg + 1f, sweep - 2f);
                        gp.AddArc(_discCenter.X - innerR, _discCenter.Y - innerR, innerR * 2, innerR * 2, startDeg + sweep - 1f, -(sweep - 2f));
                        gp.CloseFigure();
                        using (var br = new SolidBrush(hov ? Color.FromArgb(165, 56, 189, 248) : Color.FromArgb(75, 56, 189, 248)))
                            g.FillPath(br, gp);
                    }
                }
                double midRad = (startDeg + sweep * 0.5f) * Math.PI / 180.0;
                float lx = _discCenter.X + (float)Math.Cos(midRad) * 69f;
                float ly = _discCenter.Y + (float)Math.Sin(midRad) * 69f;
                using (var brT = new SolidBrush(hov ? Color.FromArgb(6, 10, 18) : Color.White))
                    g.DrawString(_aspects[i].Label, _fDisc, brT, new RectangleF(lx - 26, ly - 12, 52, 24), _sfC);
            }

            using (var brC = new SolidBrush(Color.FromArgb(245, 18, 24, 42)))
            using (var penC = new Pen(Color.FromArgb(90, 255, 255, 255), 1f))
            using (var brCT = new SolidBrush(Color.FromArgb(56, 189, 248)))
            {
                g.FillEllipse(brC, _discCenter.X - innerR, _discCenter.Y - innerR, innerR * 2, innerR * 2);
                g.DrawEllipse(penC, _discCenter.X - innerR, _discCenter.Y - innerR, innerR * 2, innerR * 2);
                g.DrawString("RATIO", _fSmall, brCT, new RectangleF(_discCenter.X - innerR, _discCenter.Y - innerR, innerR * 2, innerR * 2), _sfC);
            }
        }

        private void DrawPillButton(Graphics g, Rectangle r, string text, bool active, bool hover, bool primary)
        {
            Color fill = primary
                ? (hover ? Color.FromArgb(125, 211, 252) : Color.FromArgb(56, 189, 248))
                : active
                    ? Color.FromArgb(56, 56, 189, 248)
                    : (hover ? Color.FromArgb(32, 255, 255, 255) : Color.FromArgb(16, 255, 255, 255));
            Color border = (active || primary) ? Color.FromArgb(150, 56, 189, 248) : Color.FromArgb(36, 255, 255, 255);
            Color fg = primary ? Color.FromArgb(8, 12, 20) : Color.FromArgb(248, 250, 252);

            using (var gp = RoundedRect(r, 9))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, 1f))
            using (var brT = new SolidBrush(fg))
            {
                g.FillPath(br, gp);
                g.DrawPath(pen, gp);
                g.DrawString(text, _fUi, brT, r, _sfC);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            int d = rad * 2;
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_sourceBmp != null) { _sourceBmp.Dispose(); _sourceBmp = null; }
                _fUi.Dispose();
                _fSmall.Dispose();
                _fHud.Dispose();
                _fDisc.Dispose();
                _sfC.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
