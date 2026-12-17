using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Phase 3B: Built-in Video Trim, Aspect-Crop & Keyframe Bookmark Studio (FFmpeg-backed).
    /// Features:
    /// - Dual-handle timeline scrubber (In / Out) with async frame preview
    /// - Aspect-ratio crop presets (Orig, Auto Black-Bar, 16:9, 9:16, 4:3, 1:1, 21:9)
    /// - Keyframe Bookmarks ('M') + 1-click Contact Sheet PNG export
    /// - Optional looped background audio track (-stream_loop -1 -shortest)
    /// - Fast Lossless Stream Copy (-c copy) or H.264 1080p/720p export
    /// </summary>
    public class VideoTrimForm : Form
    {
        private readonly EngineManager _engines;
        private readonly string _videoPath;
        private string _bgAudioPath = "";

        private double _durationSec = 0;
        private int _vidW = 1920;
        private int _vidH = 1080;
        private double _inSec = 0;
        private double _outSec = 0;
        private double _previewSec = 0;

        private string _cropPreset = "Orig"; // Orig, Auto, 16:9, 9:16, 4:3, 1:1, 21:9
        private string _qualityMode = "Lossless"; // Lossless, 1080p, 720p
        private readonly List<double> _bookmarks = new List<double>();

        private Bitmap _previewBmp;
        private int _previewReqId = 0;
        private bool _isExporting = false;
        private string _statusMsg = "Probing video metadata...";

        // Timeline interaction
        private Rectangle _timelineRect;
        private string _dragTarget = ""; // "in", "out", "seek"
        private readonly List<KeyValuePair<Rectangle, string>> _buttons = new List<KeyValuePair<Rectangle, string>>();
        private string _hoverBtn = "";

        private readonly Font _fUi = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        private readonly Font _fSmall = new Font("Segoe UI", 8.2f, FontStyle.Regular);
        private readonly Font _fHud = new Font("Cascadia Mono", 9.2f, FontStyle.Bold);
        private readonly StringFormat _sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        private const int TopBarH = 54;
        private const int TimelinePanelH = 112;

        public VideoTrimForm(string videoPath, EngineManager engines)
        {
            _videoPath = videoPath ?? "";
            _engines = engines;

            Text = "AuraWall Video Trim Studio — " + Path.GetFileName(_videoPath);
            FormBorderStyle = FormBorderStyle.Sizable;
            BackColor = Color.FromArgb(10, 12, 20);
            ForeColor = Color.FromArgb(248, 250, 252);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1060, 690);
            MinimumSize = new Size(760, 520);
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            Load += delegate
            {
                try { Win32Desktop.EnableDarkTitleBar(Handle); } catch { }
                ProbeVideoAsync();
            };
        }

        private string GetFfmpeg()
        {
            if (_engines == null) return "";
            return _engines.GetExecutable("ffmpeg") ?? "";
        }

        private void ProbeVideoAsync()
        {
            string ffmpeg = GetFfmpeg();
            if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(_videoPath))
            {
                _statusMsg = string.IsNullOrEmpty(ffmpeg)
                    ? "FFmpeg engine is not installed. Install FFmpeg in Studio -> Converter -> Engines."
                    : "Video file not found.";
                Invalidate();
                return;
            }

            Task.Run(delegate
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = ffmpeg,
                        Arguments = "-hide_banner -i \"" + _videoPath + "\"",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    };
                    string stderr = "";
                    using (var p = Process.Start(psi))
                    {
                        stderr = p.StandardError.ReadToEnd();
                        p.WaitForExit(5000);
                    }

                    double dur = 10.0;
                    var dm = Regex.Match(stderr, @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)");
                    if (dm.Success)
                    {
                        dur = int.Parse(dm.Groups[1].Value) * 3600.0
                            + int.Parse(dm.Groups[2].Value) * 60.0
                            + double.Parse(dm.Groups[3].Value, CultureInfo.InvariantCulture);
                    }
                    int vw = 1920, vh = 1080;
                    var rm = Regex.Match(stderr, @"Video:.*?,\s*(\d{2,5})x(\d{2,5})");
                    if (rm.Success)
                    {
                        vw = int.Parse(rm.Groups[1].Value);
                        vh = int.Parse(rm.Groups[2].Value);
                    }

                    SafeUi(delegate
                    {
                        _durationSec = Math.Max(0.2, dur);
                        _vidW = vw;
                        _vidH = vh;
                        _inSec = 0;
                        _outSec = _durationSec;
                        _previewSec = Math.Min(_durationSec * 0.1, 1.0);
                        _statusMsg = vw + "×" + vh + "  •  " + FormatTime(_durationSec) + "  •  Drag cyan handles to trim  •  [M] Mark Keyframe";
                        Invalidate();
                        RequestPreviewFrame(_previewSec);
                    });
                }
                catch (Exception ex)
                {
                    SafeUi(delegate { _statusMsg = "Probe error: " + ex.Message; Invalidate(); });
                }
            });
        }

        private void RequestPreviewFrame(double sec)
        {
            string ffmpeg = GetFfmpeg();
            if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(_videoPath)) return;
            int reqId = Interlocked.Increment(ref _previewReqId);
            double targetSec = Math.Max(0, Math.Min(_durationSec, sec));

            Task.Run(delegate
            {
                string tmpImg = Path.Combine(Path.GetTempPath(), "aw_vprev_" + reqId + ".jpg");
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = ffmpeg,
                        Arguments = "-y -ss " + targetSec.ToString("0.###", CultureInfo.InvariantCulture)
                                  + " -i \"" + _videoPath + "\" -frames:v 1 -q:v 4 -vf \"scale=960:-2\" \"" + tmpImg + "\"",
                        UseShellExecute = false,
                        RedirectStandardError = false,
                        CreateNoWindow = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(4500);
                    }
                    if (reqId != _previewReqId || !File.Exists(tmpImg))
                    {
                        try { if (File.Exists(tmpImg)) File.Delete(tmpImg); } catch { }
                        return;
                    }
                    Bitmap bmp = null;
                    using (var fs = new FileStream(tmpImg, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var img = Image.FromStream(fs))
                    {
                        bmp = new Bitmap(img);
                    }
                    try { File.Delete(tmpImg); } catch { }

                    SafeUi(delegate
                    {
                        if (reqId != _previewReqId) { bmp.Dispose(); return; }
                        Bitmap old = _previewBmp;
                        _previewBmp = bmp;
                        if (old != null) old.Dispose();
                        Invalidate();
                    });
                }
                catch
                {
                    try { if (File.Exists(tmpImg)) File.Delete(tmpImg); } catch { }
                }
            });
        }

        private void ExportClipAsync()
        {
            if (_isExporting) return;
            string ffmpeg = GetFfmpeg();
            if (string.IsNullOrEmpty(ffmpeg) || !File.Exists(_videoPath)) return;

            _isExporting = true;
            _statusMsg = "Exporting clip...";
            Invalidate();

            string dir = Path.GetDirectoryName(_videoPath) ?? "";
            string name = Path.GetFileNameWithoutExtension(_videoPath);
            string outPath = Path.Combine(dir, name + "_trim.mp4");
            int idx = 1;
            while (File.Exists(outPath)) outPath = Path.Combine(dir, name + "_trim_" + (idx++) + ".mp4");

            double startS = Math.Max(0, _inSec);
            double durS = Math.Max(0.1, _outSec - _inSec);
            string cropPreset = _cropPreset;
            string qualMode = _qualityMode;
            string bgAudio = _bgAudioPath;

            Task.Run(delegate
            {
                try
                {
                    string vf = BuildVideoFilter(ffmpeg, cropPreset, qualMode, startS);
                    bool needReencode = !string.IsNullOrEmpty(vf) || qualMode != "Lossless";

                    string args = "-y -ss " + startS.ToString("0.###", CultureInfo.InvariantCulture)
                                + " -t " + durS.ToString("0.###", CultureInfo.InvariantCulture)
                                + " -i \"" + _videoPath + "\"";

                    if (!string.IsNullOrEmpty(bgAudio) && File.Exists(bgAudio))
                    {
                        args += " -stream_loop -1 -i \"" + bgAudio + "\" -map 0:v:0 -map 1:a:0 -shortest";
                    }

                    if (needReencode)
                    {
                        if (!string.IsNullOrEmpty(vf)) args += " -vf \"" + vf + "\"";
                        args += " -c:v libx264 -preset veryfast -crf 19 -pix_fmt yuv420p -c:a aac -b:a 192k";
                    }
                    else
                    {
                        args += " -c:v copy " + (string.IsNullOrEmpty(bgAudio) ? "-c:a copy" : "-c:a aac -b:a 192k");
                    }
                    args += " -movflags +faststart \"" + outPath + "\"";

                    var psi = new ProcessStartInfo
                    {
                        FileName = ffmpeg,
                        Arguments = args,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        p.StandardError.ReadToEnd();
                        p.WaitForExit();
                        int code = p.ExitCode;
                        SafeUi(delegate
                        {
                            _isExporting = false;
                            _statusMsg = (code == 0 && File.Exists(outPath))
                                ? "Exported: " + Path.GetFileName(outPath) + " (" + FormatTime(durS) + ")"
                                : "Export failed (exit " + code + ").";
                            Invalidate();
                        });
                    }
                }
                catch (Exception ex)
                {
                    SafeUi(delegate
                    {
                        _isExporting = false;
                        _statusMsg = "Export error: " + ex.Message;
                        Invalidate();
                    });
                }
            });
        }

        private string BuildVideoFilter(string ffmpeg, string cropPreset, string qualMode, double sampleSec)
        {
            List<string> filters = new List<string>();
            if (cropPreset == "Auto")
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = ffmpeg,
                        Arguments = "-ss " + sampleSec.ToString("0.###", CultureInfo.InvariantCulture)
                                  + " -i \"" + _videoPath + "\" -t 1.5 -vf cropdetect=24:16:0 -f null -",
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        string err = p.StandardError.ReadToEnd();
                        p.WaitForExit(5000);
                        var ms = Regex.Matches(err, @"crop=(\d+:\d+:\d+:\d+)");
                        if (ms.Count > 0) filters.Add("crop=" + ms[ms.Count - 1].Groups[1].Value);
                    }
                }
                catch { }
            }
            else if (cropPreset == "16:9") filters.Add("crop='min(iw,ih*16/9)':'min(ih,iw*9/16)'");
            else if (cropPreset == "9:16") filters.Add("crop='min(iw,ih*9/16)':'min(ih,iw*16/9)'");
            else if (cropPreset == "4:3") filters.Add("crop='min(iw,ih*4/3)':'min(ih,iw*3/4)'");
            else if (cropPreset == "1:1") filters.Add("crop='min(iw,ih)':'min(iw,ih)'");
            else if (cropPreset == "21:9") filters.Add("crop='min(iw,ih*21/9)':'min(ih,iw*9/21)'");

            if (qualMode == "1080p") filters.Add("scale=-2:min(1080\\,ih)");
            else if (qualMode == "720p") filters.Add("scale=-2:min(720\\,ih)");

            return string.Join(",", filters.ToArray());
        }

        private void ExportBookmarksContactSheetAsync()
        {
            if (_bookmarks.Count == 0 || _isExporting) return;
            string ffmpeg = GetFfmpeg();
            if (string.IsNullOrEmpty(ffmpeg)) return;

            _isExporting = true;
            _statusMsg = "Exporting " + _bookmarks.Count + " keyframe bookmarks...";
            Invalidate();

            List<double> marks = new List<double>(_bookmarks);
            marks.Sort();
            string dir = Path.GetDirectoryName(_videoPath) ?? "";
            string name = Path.GetFileNameWithoutExtension(_videoPath);
            string outPath = Path.Combine(dir, name + "_keyframes.png");

            Task.Run(delegate
            {
                List<Bitmap> frames = new List<Bitmap>();
                try
                {
                    for (int i = 0; i < marks.Count; i++)
                    {
                        string tmp = Path.Combine(Path.GetTempPath(), "aw_kf_" + i + "_" + Guid.NewGuid().ToString("N") + ".png");
                        var psi = new ProcessStartInfo
                        {
                            FileName = ffmpeg,
                            Arguments = "-y -ss " + marks[i].ToString("0.###", CultureInfo.InvariantCulture)
                                      + " -i \"" + _videoPath + "\" -frames:v 1 -vf \"scale=640:-2\" \"" + tmp + "\"",
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        using (var p = Process.Start(psi)) { p.WaitForExit(5000); }
                        if (File.Exists(tmp))
                        {
                            using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.Read))
                            using (var img = Image.FromStream(fs))
                                frames.Add(new Bitmap(img));
                            try { File.Delete(tmp); } catch { }
                        }
                    }

                    if (frames.Count > 0)
                    {
                        int cols = Math.Min(3, frames.Count);
                        int rows = (int)Math.Ceiling(frames.Count / (double)cols);
                        int cw = frames[0].Width;
                        int ch = frames[0].Height;
                        int pad = 16;
                        int totalW = cols * cw + (cols + 1) * pad;
                        int totalH = rows * (ch + 28) + (rows + 1) * pad;

                        using (var sheet = new Bitmap(totalW, totalH))
                        using (var g = Graphics.FromImage(sheet))
                        using (var brBg = new SolidBrush(Color.FromArgb(12, 16, 26)))
                        using (var brTxt = new SolidBrush(Color.FromArgb(224, 242, 254)))
                        using (var fnt = new Font("Cascadia Mono", 11f, FontStyle.Bold))
                        {
                            g.FillRectangle(brBg, 0, 0, totalW, totalH);
                            for (int i = 0; i < frames.Count; i++)
                            {
                                int r = i / cols;
                                int c = i % cols;
                                int x = pad + c * (cw + pad);
                                int y = pad + r * (ch + 28 + pad);
                                g.DrawImage(frames[i], x, y, cw, ch);
                                g.DrawString("#" + (i + 1) + "  " + FormatTime(marks[i]), fnt, brTxt, x + 4, y + ch + 4);
                            }
                            sheet.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }

                    SafeUi(delegate
                    {
                        _isExporting = false;
                        _statusMsg = "Saved keyframe sheet: " + Path.GetFileName(outPath);
                        Invalidate();
                    });
                }
                catch (Exception ex)
                {
                    SafeUi(delegate { _isExporting = false; _statusMsg = "Keyframe export failed: " + ex.Message; Invalidate(); });
                }
                finally
                {
                    for (int i = 0; i < frames.Count; i++) frames[i].Dispose();
                }
            });
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            if (e.KeyCode == Keys.M)
            {
                _bookmarks.Add(_previewSec);
                _statusMsg = "Marked keyframe #" + _bookmarks.Count + " at " + FormatTime(_previewSec);
                Invalidate();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Enter)
            {
                ExportClipAsync();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Key.Contains(e.Location))
                {
                    string id = _buttons[i].Value;
                    if (id.StartsWith("crop:")) { _cropPreset = id.Substring(5); Invalidate(); return; }
                    if (id.StartsWith("qual:")) { _qualityMode = id.Substring(5); Invalidate(); return; }
                    if (id == "mark") { _bookmarks.Add(_previewSec); _statusMsg = "Marked keyframe at " + FormatTime(_previewSec); Invalidate(); return; }
                    if (id == "sheet") { ExportBookmarksContactSheetAsync(); return; }
                    if (id == "audio")
                    {
                        using (var ofd = new OpenFileDialog { Title = "Select Background Music (Looped)", Filter = "Audio|*.mp3;*.wav;*.m4a;*.ogg;*.flac" })
                        {
                            if (ofd.ShowDialog() == DialogResult.OK)
                            {
                                _bgAudioPath = ofd.FileName;
                                _statusMsg = "Looped BGM attached: " + Path.GetFileName(_bgAudioPath);
                                Invalidate();
                            }
                        }
                        return;
                    }
                    if (id == "export") { ExportClipAsync(); return; }
                }
            }

            if (_durationSec > 0 && _timelineRect.Width > 10)
            {
                int inX = TimeToX(_inSec);
                int outX = TimeToX(_outSec);
                if (Math.Abs(e.X - inX) <= 12 && Math.Abs(e.Y - (_timelineRect.Top + _timelineRect.Height / 2)) <= 24)
                    _dragTarget = "in";
                else if (Math.Abs(e.X - outX) <= 12 && Math.Abs(e.Y - (_timelineRect.Top + _timelineRect.Height / 2)) <= 24)
                    _dragTarget = "out";
                else if (_timelineRect.Contains(e.Location))
                {
                    _dragTarget = "seek";
                    _previewSec = XToTime(e.X);
                    RequestPreviewFrame(_previewSec);
                    Invalidate();
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (string.IsNullOrEmpty(_dragTarget))
            {
                string hb = "";
                for (int i = 0; i < _buttons.Count; i++) if (_buttons[i].Key.Contains(e.Location)) hb = _buttons[i].Value;
                if (hb != _hoverBtn) { _hoverBtn = hb; Invalidate(); }
                return;
            }

            double t = XToTime(e.X);
            if (_dragTarget == "in")
            {
                _inSec = Math.Max(0, Math.Min(_outSec - 0.1, t));
                _previewSec = _inSec;
                Invalidate();
            }
            else if (_dragTarget == "out")
            {
                _outSec = Math.Min(_durationSec, Math.Max(_inSec + 0.1, t));
                _previewSec = _outSec;
                Invalidate();
            }
            else if (_dragTarget == "seek")
            {
                _previewSec = t;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!string.IsNullOrEmpty(_dragTarget))
            {
                _dragTarget = "";
                RequestPreviewFrame(_previewSec);
            }
        }

        private int TimeToX(double sec)
        {
            if (_durationSec <= 0) return _timelineRect.Left;
            double frac = Math.Max(0, Math.Min(1, sec / _durationSec));
            return _timelineRect.Left + (int)Math.Round(frac * _timelineRect.Width);
        }

        private double XToTime(int x)
        {
            if (_timelineRect.Width <= 1) return 0;
            double frac = Math.Max(0, Math.Min(1, (x - _timelineRect.Left) / (double)_timelineRect.Width));
            return frac * _durationSec;
        }

        private static string FormatTime(double sec)
        {
            if (sec < 0) sec = 0;
            TimeSpan ts = TimeSpan.FromSeconds(sec);
            return string.Format("{0:00}:{1:00}.{2:0}", (int)ts.TotalMinutes, ts.Seconds, ts.Milliseconds / 100);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.FromArgb(10, 12, 20));
            _buttons.Clear();

            // 1. Top Toolbar
            using (var br = new SolidBrush(Color.FromArgb(238, 14, 18, 30)))
            using (var pen = new Pen(Color.FromArgb(32, 255, 255, 255), 1f))
            {
                g.FillRectangle(br, 0, 0, ClientSize.Width, TopBarH);
                g.DrawLine(pen, 0, TopBarH - 1, ClientSize.Width, TopBarH - 1);
            }

            string[] crops = new string[] { "Orig", "Auto", "16:9", "9:16", "4:3", "1:1", "21:9" };
            int x = 14;
            for (int i = 0; i < crops.Length; i++)
            {
                Rectangle r = new Rectangle(x, 12, 54, 30);
                string id = "crop:" + crops[i];
                _buttons.Add(new KeyValuePair<Rectangle, string>(r, id));
                DrawPill(g, r, crops[i], _cropPreset == crops[i], _hoverBtn == id, false);
                x += 59;
            }

            x += 12;
            string[] quals = new string[] { "Lossless", "1080p", "720p" };
            for (int i = 0; i < quals.Length; i++)
            {
                int bw = i == 0 ? 74 : 58;
                Rectangle r = new Rectangle(x, 12, bw, 30);
                string id = "qual:" + quals[i];
                _buttons.Add(new KeyValuePair<Rectangle, string>(r, id));
                DrawPill(g, r, quals[i], _qualityMode == quals[i], _hoverBtn == id, false);
                x += bw + 5;
            }

            // Right actions
            int rx = ClientSize.Width - 14;
            Rectangle rExp = new Rectangle(rx - 126, 12, 126, 30);
            _buttons.Add(new KeyValuePair<Rectangle, string>(rExp, "export"));
            DrawPill(g, rExp, _isExporting ? "Exporting..." : "Export Clip ↵", true, _hoverBtn == "export", true);

            Rectangle rAud = new Rectangle(rExp.Left - 92, 12, 86, 30);
            _buttons.Add(new KeyValuePair<Rectangle, string>(rAud, "audio"));
            DrawPill(g, rAud, string.IsNullOrEmpty(_bgAudioPath) ? "♪ +BGM" : "♪ BGM ✓", !string.IsNullOrEmpty(_bgAudioPath), _hoverBtn == "audio", false);

            // 2. Preview Canvas
            Rectangle previewArea = new Rectangle(24, TopBarH + 16, ClientSize.Width - 48, ClientSize.Height - TopBarH - TimelinePanelH - 32);
            using (var brPv = new SolidBrush(Color.FromArgb(6, 8, 14)))
            using (var penPv = new Pen(Color.FromArgb(30, 255, 255, 255), 1f))
            {
                g.FillRectangle(brPv, previewArea);
                g.DrawRectangle(penPv, previewArea);
            }
            if (_previewBmp != null && previewArea.Width > 20 && previewArea.Height > 20)
            {
                float ia = (float)_previewBmp.Width / Math.Max(1, _previewBmp.Height);
                float ba = (float)previewArea.Width / previewArea.Height;
                float dw = ia > ba ? previewArea.Width : previewArea.Height * ia;
                float dh = ia > ba ? previewArea.Width / ia : previewArea.Height;
                float dx = previewArea.X + (previewArea.Width - dw) * 0.5f;
                float dy = previewArea.Y + (previewArea.Height - dh) * 0.5f;
                g.DrawImage(_previewBmp, dx, dy, dw, dh);
            }

            // 3. Bottom Timeline Panel
            int ty = ClientSize.Height - TimelinePanelH;
            using (var br = new SolidBrush(Color.FromArgb(238, 14, 18, 30)))
            using (var pen = new Pen(Color.FromArgb(32, 255, 255, 255), 1f))
            {
                g.FillRectangle(br, 0, ty, ClientSize.Width, TimelinePanelH);
                g.DrawLine(pen, 0, ty, ClientSize.Width, ty);
            }

            // Timeline bar
            _timelineRect = new Rectangle(28, ty + 24, ClientSize.Width - 56, 28);
            using (var brTr = new SolidBrush(Color.FromArgb(32, 255, 255, 255)))
                g.FillRectangle(brTr, _timelineRect);

            if (_durationSec > 0)
            {
                int inX = TimeToX(_inSec);
                int outX = TimeToX(_outSec);
                int pvX = TimeToX(_previewSec);

                // Selected range
                using (var brSel = new SolidBrush(Color.FromArgb(72, 56, 189, 248)))
                using (var penSel = new Pen(Color.FromArgb(220, 56, 189, 248), 2f))
                {
                    Rectangle selR = new Rectangle(inX, _timelineRect.Top, Math.Max(2, outX - inX), _timelineRect.Height);
                    g.FillRectangle(brSel, selR);
                    g.DrawRectangle(penSel, selR);
                }

                // Keyframe bookmarks
                using (var brMk = new SolidBrush(Color.FromArgb(245, 158, 11)))
                {
                    for (int i = 0; i < _bookmarks.Count; i++)
                    {
                        int mx = TimeToX(_bookmarks[i]);
                        g.FillEllipse(brMk, mx - 4, _timelineRect.Top - 9, 8, 8);
                    }
                }

                // Playhead line
                using (var penPh = new Pen(Color.White, 1.5f))
                    g.DrawLine(penPh, pvX, _timelineRect.Top - 4, pvX, _timelineRect.Bottom + 4);

                // In & Out handles
                using (var brH = new SolidBrush(Color.FromArgb(56, 189, 248)))
                {
                    g.FillRectangle(brH, inX - 5, _timelineRect.Top - 3, 10, _timelineRect.Height + 6);
                    g.FillRectangle(brH, outX - 5, _timelineRect.Top - 3, 10, _timelineRect.Height + 6);
                }
            }

            // Bottom HUD row: timestamps + bookmark buttons
            string timeHud = "IN " + FormatTime(_inSec) + "  →  OUT " + FormatTime(_outSec) + "  (Clip " + FormatTime(_outSec - _inSec) + ")   •   " + _statusMsg;
            using (var brT = new SolidBrush(Color.FromArgb(190, 206, 226)))
                g.DrawString(timeHud, _fSmall, brT, 28, ty + 72);

            Rectangle rMark = new Rectangle(ClientSize.Width - 236, ty + 64, 96, 28);
            _buttons.Add(new KeyValuePair<Rectangle, string>(rMark, "mark"));
            DrawPill(g, rMark, "+ Mark [M]", false, _hoverBtn == "mark", false);

            Rectangle rSheet = new Rectangle(ClientSize.Width - 132, ty + 64, 108, 28);
            _buttons.Add(new KeyValuePair<Rectangle, string>(rSheet, "sheet"));
            DrawPill(g, rSheet, "Export (" + _bookmarks.Count + ")", _bookmarks.Count > 0, _hoverBtn == "sheet", false);
        }

        private void DrawPill(Graphics g, Rectangle r, string text, bool active, bool hover, bool primary)
        {
            Color fill = primary
                ? (hover ? Color.FromArgb(125, 211, 252) : Color.FromArgb(56, 189, 248))
                : active
                    ? Color.FromArgb(56, 56, 189, 248)
                    : (hover ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(15, 255, 255, 255));
            Color border = (active || primary) ? Color.FromArgb(150, 56, 189, 248) : Color.FromArgb(36, 255, 255, 255);
            Color fg = primary ? Color.FromArgb(8, 12, 20) : Color.FromArgb(248, 250, 252);

            using (var gp = new GraphicsPath())
            {
                int d = 16;
                gp.AddArc(r.X, r.Y, d, d, 180, 90);
                gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                gp.CloseFigure();
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(border, 1f))
                using (var brT = new SolidBrush(fg))
                {
                    g.FillPath(br, gp);
                    g.DrawPath(pen, gp);
                    g.DrawString(text, _fUi, brT, r, _sfC);
                }
            }
        }

        private void SafeUi(Action act)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(act); } catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_previewBmp != null) { _previewBmp.Dispose(); _previewBmp = null; }
                _fUi.Dispose();
                _fSmall.Dispose();
                _fHud.Dispose();
                _sfC.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
