using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AuraWall
{
    /// <summary>
    /// 100% offline batch file converter with multi-hop routing (A -> B -> C), parallel queue,
    /// error isolation, PDF/ZIP aggregation, and zero-dependency built-in image/text/PDF/ZIP converters.
    /// </summary>
    public class ConverterService
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            public string pFrom;
            public string pTo;
            public ushort fFlags;
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            public string lpszProgressTitle;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);

        private readonly EngineManager _engines;
        private readonly List<ConvertJobItem> _jobs = new List<ConvertJobItem>();
        private readonly object _jobLock = new object();
        private readonly SemaphoreSlim _concurrency;

        public event Action<List<ConvertJobItem>> OnQueueChanged;

        public EngineManager Engines { get { return _engines; } }

        public ConverterService(EngineManager engines)
        {
            _engines = engines;
            int workers = Math.Max(2, Math.Min(6, Environment.ProcessorCount / 2));
            _concurrency = new SemaphoreSlim(workers, workers);
        }

        public List<ConvertJobItem> GetJobsSnapshot()
        {
            lock (_jobLock)
            {
                return new List<ConvertJobItem>(_jobs);
            }
        }

        public void ClearCompleted()
        {
            lock (_jobLock)
            {
                _jobs.RemoveAll(j => j.Status == "done" || j.Status == "error");
            }
            NotifyQueue();
        }

        public void EnqueueBatch(List<string> inputPaths, ConvertJobOptions opts)
        {
            if (inputPaths == null || inputPaths.Count == 0 || opts == null) return;
            List<string> valid = new List<string>();
            foreach (string p in inputPaths)
            {
                if (!string.IsNullOrWhiteSpace(p) && File.Exists(p)) valid.Add(p);
            }
            if (valid.Count == 0) return;

            // Aggregation modes: Merge multiple files into 1 PDF or 1 ZIP
            if (string.Equals(opts.AggregateMode, "merge_zip", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(opts.AggregateMode, "merge_pdf", StringComparison.OrdinalIgnoreCase))
            {
                bool isPdf = string.Equals(opts.AggregateMode, "merge_pdf", StringComparison.OrdinalIgnoreCase);
                ConvertJobItem aggJob = new ConvertJobItem
                {
                    SourcePath = valid[0],
                    FileName = isPdf ? ("Merged (" + valid.Count + " files).pdf") : ("Archive (" + valid.Count + " files).zip"),
                    SourceExt = "batch",
                    TargetFormat = isPdf ? "pdf" : "zip",
                    RouteText = valid.Count + " files → " + (isPdf ? "PDF" : "ZIP"),
                    Status = "queued"
                };
                lock (_jobLock) { _jobs.Insert(0, aggJob); }
                NotifyQueue();
                Task.Run(delegate { ExecuteAggregateJob(aggJob, valid, opts, isPdf); });
                return;
            }

            string targetFmt = ConversionGraph.NormalizeExt(opts.TargetFormat);
            if (string.IsNullOrEmpty(targetFmt)) return;

            foreach (string path in valid)
            {
                string srcPath = path;
                string srcExt = ConversionGraph.NormalizeExt(srcPath);
                long srcLen = 0;
                try { srcLen = new FileInfo(srcPath).Length; } catch { }

                List<FormatRouteStep> route = ConversionGraph.FindRoute(srcExt, targetFmt, _engines.IsReady);
                string routeTxt = srcExt.ToUpperInvariant() + " → " + targetFmt.ToUpperInvariant();
                if (route != null && route.Count > 1)
                {
                    StringBuilder sb = new StringBuilder(srcExt.ToUpperInvariant());
                    foreach (FormatRouteStep st in route) sb.Append(" → ").Append(st.ToExt.ToUpperInvariant());
                    routeTxt = sb.ToString();
                }

                ConvertJobItem job = new ConvertJobItem
                {
                    SourcePath = srcPath,
                    FileName = Path.GetFileName(srcPath),
                    SourceExt = srcExt,
                    TargetFormat = targetFmt,
                    RouteText = routeTxt,
                    SourceBytes = srcLen,
                    Status = "queued",
                    Progress = 0
                };
                lock (_jobLock)
                {
                    _jobs.Insert(0, job);
                    if (_jobs.Count > 150) _jobs.RemoveRange(150, _jobs.Count - 150);
                }
                NotifyQueue();

                Task.Run(delegate { ExecuteSingleJob(job, route, opts); });
            }
        }

        private void ExecuteAggregateJob(ConvertJobItem job, List<string> files, ConvertJobOptions opts, bool isPdf)
        {
            _concurrency.Wait();
            try
            {
                job.Status = "running";
                job.Progress = 10;
                NotifyQueue();

                string outDir = !string.IsNullOrWhiteSpace(opts.OutputDir) && Directory.Exists(opts.OutputDir)
                    ? opts.OutputDir
                    : Path.GetDirectoryName(files[0]);
                string baseName = isPdf ? "AuraWall_Merged" : "AuraWall_Archive";
                string outPath = GetUniqueOutputPath(outDir, baseName, isPdf ? "pdf" : "zip");

                if (isPdf)
                {
                    BuildPdfFromImages(files, outPath, opts, delegate(int pct)
                    {
                        job.Progress = pct;
                        NotifyQueue();
                    });
                }
                else
                {
                    using (ZipArchive za = ZipFile.Open(outPath, ZipArchiveMode.Create))
                    {
                        for (int i = 0; i < files.Count; i++)
                        {
                            string entryName = Path.GetFileName(files[i]);
                            za.CreateEntryFromFile(files[i], entryName, CompressionLevel.Optimal);
                            job.Progress = Math.Min(98, 10 + (int)((i + 1) * 88.0 / files.Count));
                            NotifyQueue();
                        }
                    }
                }

                job.OutputPath = outPath;
                try { job.OutputBytes = new FileInfo(outPath).Length; } catch { }
                job.Progress = 100;
                job.Status = "done";
            }
            catch (Exception ex)
            {
                job.Status = "error";
                job.ErrorMessage = ex.Message;
            }
            finally
            {
                _concurrency.Release();
                NotifyQueue();
            }
        }

        private void ExecuteSingleJob(ConvertJobItem job, List<FormatRouteStep> route, ConvertJobOptions opts)
        {
            _concurrency.Wait();
            List<string> tempFiles = new List<string>();
            try
            {
                job.Status = "running";
                job.Progress = 5;
                NotifyQueue();

                if (route == null || route.Count == 0)
                {
                    throw new Exception("No conversion route from ." + job.SourceExt + " to ." + job.TargetFormat);
                }

                // Verify required engines are installed
                foreach (FormatRouteStep st in route)
                {
                    if (st.EngineId != "builtin" && !_engines.IsReady(st.EngineId))
                    {
                        throw new Exception("Engine required: " + st.EngineId.ToUpperInvariant() + " (install in Engine Manager)");
                    }
                }

                string outDir = !string.IsNullOrWhiteSpace(opts.OutputDir) && Directory.Exists(opts.OutputDir)
                    ? opts.OutputDir
                    : Path.GetDirectoryName(job.SourcePath);
                string baseName = Path.GetFileNameWithoutExtension(job.SourcePath);
                string finalPath = GetUniqueOutputPath(outDir, baseName, job.TargetFormat);

                string currentIn = job.SourcePath;
                for (int i = 0; i < route.Count; i++)
                {
                    FormatRouteStep step = route[i];
                    bool isLast = (i == route.Count - 1);
                    string stepOut = isLast
                        ? finalPath
                        : Path.Combine(Path.GetTempPath(), "aw_conv_" + Guid.NewGuid().ToString("N").Substring(0, 8) + "." + step.ToExt);
                    if (!isLast) tempFiles.Add(stepOut);

                    int basePct = (int)(i * 100.0 / route.Count);
                    int spanPct = (int)(100.0 / route.Count);

                    ExecuteStep(step, currentIn, stepOut, opts, delegate(int stepPct)
                    {
                        int totalPct = Math.Min(99, basePct + (int)(stepPct * spanPct / 100.0));
                        if (totalPct > job.Progress)
                        {
                            job.Progress = totalPct;
                            NotifyQueue();
                        }
                    });
                    currentIn = stepOut;
                }

                if (opts.PreserveModifiedDate && File.Exists(finalPath))
                {
                    try { File.SetLastWriteTimeUtc(finalPath, File.GetLastWriteTimeUtc(job.SourcePath)); } catch { }
                }
                if (opts.MoveOriginalToTrash && File.Exists(finalPath) && !string.Equals(job.SourcePath, finalPath, StringComparison.OrdinalIgnoreCase))
                {
                    MoveToRecycleBin(job.SourcePath);
                }

                job.OutputPath = finalPath;
                try { job.OutputBytes = new FileInfo(finalPath).Length; } catch { }
                job.Progress = 100;
                job.Status = "done";
            }
            catch (Exception ex)
            {
                job.Status = "error";
                job.ErrorMessage = ex.Message;
                Program.LogError("ConverterService(" + job.FileName + "): " + ex.Message);
            }
            finally
            {
                foreach (string tf in tempFiles) { try { if (File.Exists(tf)) File.Delete(tf); } catch { } }
                _concurrency.Release();
                NotifyQueue();
            }
        }

        private void ExecuteStep(FormatRouteStep step, string inPath, string outPath, ConvertJobOptions opts, Action<int> onProgress)
        {
            if (step.EngineId == "builtin")
            {
                RunBuiltinStep(step.FromExt, step.ToExt, inPath, outPath, opts);
                onProgress(100);
                return;
            }
            if (step.EngineId == "ffmpeg")
            {
                RunFfmpegStep(inPath, outPath, step.ToExt, opts, onProgress);
                return;
            }
            if (step.EngineId == "7zip")
            {
                Run7ZipStep(inPath, outPath, step.ToExt, opts);
                onProgress(100);
                return;
            }
            if (step.EngineId == "libreoffice")
            {
                RunLibreOfficeStep(inPath, outPath, step.ToExt);
                onProgress(100);
                return;
            }
            if (step.EngineId == "pandoc")
            {
                RunExternalCli(_engines.GetExecutable("pandoc"), "\"" + inPath + "\" -o \"" + outPath + "\"", 60000);
                onProgress(100);
                return;
            }
            if (step.EngineId == "calibre")
            {
                RunExternalCli(_engines.GetExecutable("calibre"), "\"" + inPath + "\" \"" + outPath + "\"", 120000);
                onProgress(100);
                return;
            }
            if (step.EngineId == "ghostscript")
            {
                RunGhostscriptStep(inPath, outPath, step.ToExt, opts);
                onProgress(100);
                return;
            }
            throw new Exception("Unsupported engine: " + step.EngineId);
        }

        // === BUILT-IN ZERO-DEPENDENCY CONVERTERS ===

        private void RunBuiltinStep(string fromExt, string toExt, string inPath, string outPath, ConvertJobOptions opts)
        {
            string dom = ConversionGraph.GetDomain(fromExt);
            if (dom == "image")
            {
                if (toExt == "pdf")
                {
                    BuildPdfFromImages(new List<string> { inPath }, outPath, opts, null);
                    return;
                }
                ConvertImageBuiltin(inPath, outPath, toExt, opts);
                return;
            }
            if (fromExt == "zip" && toExt == "zip")
            {
                File.Copy(inPath, outPath, true);
                return;
            }
            // Text / Data / Markup conversions
            string raw = File.ReadAllText(inPath, Encoding.UTF8);
            if (toExt == "txt")
            {
                string txt = (fromExt == "html" || fromExt == "htm")
                    ? Regex.Replace(Regex.Replace(raw, "<script[\\s\\S]*?</script>|<style[\\s\\S]*?</style>", "", RegexOptions.IgnoreCase), "<[^>]+>", "").Trim()
                    : raw;
                File.WriteAllText(outPath, txt, new UTF8Encoding(false));
                return;
            }
            if (toExt == "html")
            {
                string body = fromExt == "md" ? SimpleMarkdownToHtml(raw) : ("<pre>" + System.Net.WebUtility.HtmlEncode(raw) + "</pre>");
                string doc = "<!doctype html><html><head><meta charset=\"utf-8\"><style>body{font-family:Segoe UI,sans-serif;max-width:860px;margin:32px auto;line-height:1.6;color:#1e293b;padding:0 16px;}pre{background:#f1f5f9;padding:12px;border-radius:8px;overflow:auto;}</style></head><body>" + body + "</body></html>";
                File.WriteAllText(outPath, doc, new UTF8Encoding(false));
                return;
            }
            if ((fromExt == "csv" || fromExt == "tsv") && toExt == "json")
            {
                char sep = fromExt == "tsv" ? '\t' : ',';
                File.WriteAllText(outPath, CsvToJson(raw, sep), new UTF8Encoding(false));
                return;
            }
            if (fromExt == "csv" && toExt == "tsv") { File.WriteAllText(outPath, raw.Replace(",", "\t"), new UTF8Encoding(false)); return; }
            if (fromExt == "tsv" && toExt == "csv") { File.WriteAllText(outPath, raw.Replace("\t", ","), new UTF8Encoding(false)); return; }
            if (fromExt == "json" && toExt == "csv") { File.WriteAllText(outPath, JsonToCsv(raw), new UTF8Encoding(false)); return; }
            if (toExt == "pdf")
            {
                BuildPdfFromText(raw, outPath);
                return;
            }
            throw new Exception("Built-in converter does not support ." + fromExt + " -> ." + toExt);
        }

        private static void ConvertImageBuiltin(string inPath, string outPath, string toExt, ConvertJobOptions opts)
        {
            using (Image srcImg = Image.FromFile(inPath))
            {
                int w = srcImg.Width;
                int h = srcImg.Height;
                if (opts.MaxWidth > 0 && w > opts.MaxWidth)
                {
                    h = Math.Max(1, (int)Math.Round(h * (opts.MaxWidth / (double)w)));
                    w = opts.MaxWidth;
                }

                using (Bitmap work = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(work))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        if (toExt == "jpg" || toExt == "jpeg" || toExt == "bmp")
                            g.Clear(Color.White);

                        if (opts.Grayscale)
                        {
                            ColorMatrix cm = new ColorMatrix(new float[][] {
                                new float[] { 0.299f, 0.299f, 0.299f, 0, 0 },
                                new float[] { 0.587f, 0.587f, 0.587f, 0, 0 },
                                new float[] { 0.114f, 0.114f, 0.114f, 0, 0 },
                                new float[] { 0, 0, 0, 1, 0 },
                                new float[] { 0, 0, 0, 0, 1 }
                            });
                            using (ImageAttributes ia = new ImageAttributes())
                            {
                                ia.SetColorMatrix(cm);
                                g.DrawImage(srcImg, new Rectangle(0, 0, w, h), 0, 0, srcImg.Width, srcImg.Height, GraphicsUnit.Pixel, ia);
                            }
                        }
                        else
                        {
                            g.DrawImage(srcImg, new Rectangle(0, 0, w, h));
                        }
                    }

                    if (opts.RotateDeg == 90) work.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    else if (opts.RotateDeg == 180) work.RotateFlip(RotateFlipType.Rotate180FlipNone);
                    else if (opts.RotateDeg == 270) work.RotateFlip(RotateFlipType.Rotate270FlipNone);
                    if (opts.FlipH) work.RotateFlip(RotateFlipType.RotateNoneFlipX);

                    if (toExt == "ico")
                    {
                        WriteMultiSizeIco(work, outPath);
                        return;
                    }
                    if (toExt == "jpg" || toExt == "jpeg")
                    {
                        SaveJpeg(work, outPath, Math.Max(10, Math.Min(100, opts.Quality)));
                        return;
                    }
                    if (toExt == "png") { work.Save(outPath, ImageFormat.Png); return; }
                    if (toExt == "bmp") { work.Save(outPath, ImageFormat.Bmp); return; }
                    if (toExt == "gif") { work.Save(outPath, ImageFormat.Gif); return; }
                    if (toExt == "tif" || toExt == "tiff") { work.Save(outPath, ImageFormat.Tiff); return; }
                    work.Save(outPath, ImageFormat.Png);
                }
            }
        }

        private static void SaveJpeg(Bitmap bmp, string outPath, int quality)
        {
            ImageCodecInfo jpgCodec = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
            {
                if (c.FormatID == ImageFormat.Jpeg.Guid) { jpgCodec = c; break; }
            }
            if (jpgCodec == null) { bmp.Save(outPath, ImageFormat.Jpeg); return; }
            using (EncoderParameters ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                bmp.Save(outPath, jpgCodec, ep);
            }
        }

        private static void WriteMultiSizeIco(Bitmap src, string outPath)
        {
            int[] sizes = new int[] { 16, 32, 48, 256 };
            List<byte[]> pngFrames = new List<byte[]>();
            foreach (int sz in sizes)
            {
                using (Bitmap frame = new Bitmap(sz, sz, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(frame))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        double ratio = Math.Min((double)sz / src.Width, (double)sz / src.Height);
                        int dw = Math.Max(1, (int)Math.Round(src.Width * ratio));
                        int dh = Math.Max(1, (int)Math.Round(src.Height * ratio));
                        g.DrawImage(src, (sz - dw) / 2, (sz - dh) / 2, dw, dh);
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        frame.Save(ms, ImageFormat.Png);
                        pngFrames.Add(ms.ToArray());
                    }
                }
            }
            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((short)0); // reserved
                bw.Write((short)1); // type = icon
                bw.Write((short)sizes.Length);
                int offset = 6 + sizes.Length * 16;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(pngFrames[i].Length);
                    bw.Write(offset);
                    offset += pngFrames[i].Length;
                }
                foreach (byte[] data in pngFrames) bw.Write(data);
            }
        }

        // Pure C# multi-page PDF generator from JPEG-encoded images (zero external dependencies)
        private static void BuildPdfFromImages(List<string> imgPaths, string outPath, ConvertJobOptions opts, Action<int> onProgress)
        {
            List<byte[]> jpegs = new List<byte[]>();
            List<Size> dims = new List<Size>();
            for (int i = 0; i < imgPaths.Count; i++)
            {
                using (Image src = Image.FromFile(imgPaths[i]))
                using (Bitmap bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.DrawImage(src, 0, 0, src.Width, src.Height);
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        ImageCodecInfo jc = null;
                        foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) { jc = c; break; }
                        if (jc != null)
                        {
                            using (EncoderParameters ep = new EncoderParameters(1))
                            {
                                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)Math.Max(40, Math.Min(96, opts != null ? opts.Quality : 88)));
                                bmp.Save(ms, jc, ep);
                            }
                        }
                        else bmp.Save(ms, ImageFormat.Jpeg);
                        jpegs.Add(ms.ToArray());
                        dims.Add(new Size(bmp.Width, bmp.Height));
                    }
                }
                if (onProgress != null) onProgress(10 + (int)((i + 1) * 70.0 / imgPaths.Count));
            }

            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            {
                List<long> offsets = new List<long>();
                WriteAscii(fs, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");

                int pageCount = jpegs.Count;
                // Object 1: Catalog, Object 2: Pages
                // For each page i (0..N-1): PageObj = 3 + i*3, ImgObj = 4 + i*3, ContentObj = 5 + i*3
                offsets.Add(fs.Position);
                WriteAscii(fs, "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

                StringBuilder kids = new StringBuilder();
                for (int i = 0; i < pageCount; i++) kids.Append((3 + i * 3) + " 0 R ");
                offsets.Add(fs.Position);
                WriteAscii(fs, "2 0 obj\n<< /Type /Pages /Kids [ " + kids + "] /Count " + pageCount + " >>\nendobj\n");

                for (int i = 0; i < pageCount; i++)
                {
                    int pObj = 3 + i * 3;
                    int iObj = 4 + i * 3;
                    int cObj = 5 + i * 3;
                    int w = dims[i].Width, h = dims[i].Height;
                    double pw = w * 0.75, ph = h * 0.75; // 96dpi -> 72pt

                    offsets.Add(fs.Position);
                    WriteAscii(fs, string.Format(CultureInfo.InvariantCulture,
                        "{0} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {1:0.##} {2:0.##}] /Resources << /XObject << /Im0 {3} 0 R >> >> /Contents {4} 0 R >>\nendobj\n",
                        pObj, pw, ph, iObj, cObj));

                    offsets.Add(fs.Position);
                    WriteAscii(fs, string.Format(CultureInfo.InvariantCulture,
                        "{0} 0 obj\n<< /Type /XObject /Subtype /Image /Width {1} /Height {2} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {3} >>\nstream\n",
                        iObj, w, h, jpegs[i].Length));
                    fs.Write(jpegs[i], 0, jpegs[i].Length);
                    WriteAscii(fs, "\nendstream\nendobj\n");

                    string cmd = string.Format(CultureInfo.InvariantCulture, "q\n{0:0.##} 0 0 {1:0.##} 0 0 cm\n/Im0 Do\nQ\n", pw, ph);
                    offsets.Add(fs.Position);
                    WriteAscii(fs, cObj + " 0 obj\n<< /Length " + cmd.Length + " >>\nstream\n" + cmd + "endstream\nendobj\n");
                }

                long xrefPos = fs.Position;
                WriteAscii(fs, "xref\n0 " + (offsets.Count + 1) + "\n0000000000 65535 f \n");
                foreach (long off in offsets) WriteAscii(fs, off.ToString("D10") + " 00000 n \n");
                WriteAscii(fs, "trailer\n<< /Size " + (offsets.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + xrefPos + "\n%%EOF\n");
            }
            if (onProgress != null) onProgress(100);
        }

        private static void BuildPdfFromText(string text, string outPath)
        {
            // Render text cleanly onto A4 bitmap pages (supports full Cyrillic/Unicode!) and save as PDF
            string[] lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
            List<string> tmpPngs = new List<string>();
            try
            {
                int pageW = 1240, pageH = 1754, margin = 80, lineH = 28;
                int maxLines = (pageH - margin * 2) / lineH;
                int idx = 0;
                do
                {
                    using (Bitmap bmp = new Bitmap(pageW, pageH, PixelFormat.Format24bppRgb))
                    using (Graphics g = Graphics.FromImage(bmp))
                    using (Font f = new Font("Consolas", 13f))
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(24, 30, 42)))
                    {
                        g.Clear(Color.White);
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        for (int l = 0; l < maxLines && idx < lines.Length; l++, idx++)
                        {
                            string ln = lines[idx];
                            if (ln.Length > 105) ln = ln.Substring(0, 105);
                            g.DrawString(ln, f, br, margin, margin + l * lineH);
                        }
                        string tp = Path.Combine(Path.GetTempPath(), "aw_txtpdf_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".png");
                        bmp.Save(tp, ImageFormat.Png);
                        tmpPngs.Add(tp);
                    }
                } while (idx < lines.Length && tmpPngs.Count < 40);

                BuildPdfFromImages(tmpPngs, outPath, new ConvertJobOptions { Quality = 90 }, null);
            }
            finally
            {
                foreach (string tp in tmpPngs) { try { File.Delete(tp); } catch { } }
            }
        }

        private static void WriteAscii(Stream s, string text)
        {
            byte[] b = Encoding.ASCII.GetBytes(text);
            s.Write(b, 0, b.Length);
        }

        private static string SimpleMarkdownToHtml(string md)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string rawLine in (md ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string l = System.Net.WebUtility.HtmlEncode(rawLine);
                if (l.StartsWith("### ")) sb.Append("<h3>").Append(l.Substring(4)).AppendLine("</h3>");
                else if (l.StartsWith("## ")) sb.Append("<h2>").Append(l.Substring(3)).AppendLine("</h2>");
                else if (l.StartsWith("# ")) sb.Append("<h1>").Append(l.Substring(2)).AppendLine("</h1>");
                else if (string.IsNullOrWhiteSpace(l)) sb.AppendLine("<br/>");
                else sb.Append("<p>").Append(l).AppendLine("</p>");
            }
            return sb.ToString();
        }

        private static string CsvToJson(string csv, char sep)
        {
            string[] lines = (csv ?? "").Replace("\r\n", "\n").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return "[]";
            string[] headers = lines[0].Split(sep);
            List<Dictionary<string, string>> rows = new List<Dictionary<string, string>>();
            for (int i = 1; i < lines.Length; i++)
            {
                string[] vals = lines[i].Split(sep);
                Dictionary<string, string> obj = new Dictionary<string, string>();
                for (int c = 0; c < headers.Length; c++)
                {
                    string h = headers[c].Trim().Trim('"');
                    string v = c < vals.Length ? vals[c].Trim().Trim('"') : "";
                    obj[h] = v;
                }
                rows.Add(obj);
            }
            return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(rows);
        }

        private static string JsonToCsv(string json)
        {
            System.Web.Script.Serialization.JavaScriptSerializer ser = new System.Web.Script.Serialization.JavaScriptSerializer();
            object parsed = ser.DeserializeObject(json);
            object[] arr = parsed as object[];
            if (arr == null || arr.Length == 0) return "";
            List<string> cols = new List<string>();
            foreach (object item in arr)
            {
                Dictionary<string, object> d = item as Dictionary<string, object>;
                if (d == null) continue;
                foreach (string k in d.Keys) if (!cols.Contains(k)) cols.Add(k);
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Join(",", cols.ToArray()));
            foreach (object item in arr)
            {
                Dictionary<string, object> d = item as Dictionary<string, object>;
                if (d == null) continue;
                List<string> vals = new List<string>();
                foreach (string k in cols)
                {
                    string v = d.ContainsKey(k) && d[k] != null ? Convert.ToString(d[k]) : "";
                    if (v.IndexOf(',') >= 0 || v.IndexOf('"') >= 0) v = "\"" + v.Replace("\"", "\"\"") + "\"";
                    vals.Add(v);
                }
                sb.AppendLine(string.Join(",", vals.ToArray()));
            }
            return sb.ToString();
        }

        // === EXTERNAL ENGINE RUNNERS ===

        private void RunFfmpegStep(string inPath, string outPath, string toExt, ConvertJobOptions opts, Action<int> onProgress)
        {
            string exe = _engines.GetExecutable("ffmpeg");
            if (string.IsNullOrEmpty(exe)) throw new Exception("FFmpeg is not installed");

            StringBuilder args = new StringBuilder();
            args.Append("-y -i \"").Append(inPath).Append("\" ");

            // Image / Video filters
            List<string> vfs = new List<string>();
            if (opts.MaxWidth > 0) vfs.Add("scale='min(" + opts.MaxWidth + ",iw)':-2");
            if (opts.Grayscale) vfs.Add("format=gray");
            if (opts.RotateDeg == 90) vfs.Add("transpose=1");
            else if (opts.RotateDeg == 180) vfs.Add("transpose=1,transpose=1");
            else if (opts.RotateDeg == 270) vfs.Add("transpose=2");
            if (opts.FlipH) vfs.Add("hflip");

            string domOut = ConversionGraph.GetDomain(toExt);
            if (vfs.Count > 0 && (domOut == "video" || domOut == "image"))
            {
                args.Append("-vf \"").Append(string.Join(",", vfs.ToArray())).Append("\" ");
            }
            if (opts.StripMetadata) args.Append("-map_metadata -1 ");

            if (toExt == "mp3") args.Append("-vn -codec:a libmp3lame -q:a 2 ");
            else if (toExt == "wav") args.Append("-vn -codec:a pcm_s16le ");
            else if (toExt == "flac") args.Append("-vn -codec:a flac ");
            else if (toExt == "ogg") args.Append("-vn -codec:a libvorbis -q:a 5 ");
            else if (toExt == "opus") args.Append("-vn -codec:a libopus -b:a 128k ");
            else if (toExt == "aac" || toExt == "m4a") args.Append("-vn -codec:a aac -b:a 192k ");
            else if (toExt == "webp") args.Append("-quality ").Append(Math.Max(10, Math.Min(100, opts.Quality))).Append(" ");
            else if (toExt == "mp4" || toExt == "mov" || toExt == "mkv")
            {
                int crf = Math.Max(16, Math.Min(34, 38 - (int)(opts.Quality * 0.2)));
                args.Append("-c:v libx264 -preset fast -crf ").Append(crf).Append(" -pix_fmt yuv420p -c:a aac -b:a 160k ");
            }
            else if (toExt == "webm") args.Append("-c:v libvpx-vp9 -crf 30 -b:v 0 -c:a libopus ");
            else if (toExt == "gif") args.Append("-r 15 ");

            args.Append("\"").Append(outPath).Append("\"");

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args.ToString(),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            double totalSec = 0;
            StringBuilder errTail = new StringBuilder();
            using (Process p = Process.Start(psi))
            {
                if (p == null) throw new Exception("Failed to start FFmpeg");
                string line;
                while ((line = p.StandardError.ReadLine()) != null)
                {
                    if (errTail.Length > 1000) errTail.Remove(0, 500);
                    errTail.AppendLine(line);
                    if (totalSec <= 0)
                    {
                        Match dm = Regex.Match(line, @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)");
                        if (dm.Success)
                        {
                            totalSec = int.Parse(dm.Groups[1].Value) * 3600 + int.Parse(dm.Groups[2].Value) * 60 + double.Parse(dm.Groups[3].Value, CultureInfo.InvariantCulture);
                        }
                    }
                    Match tm = Regex.Match(line, @"time=(\d+):(\d+):(\d+(?:\.\d+)?)");
                    if (tm.Success && totalSec > 0)
                    {
                        double cur = int.Parse(tm.Groups[1].Value) * 3600 + int.Parse(tm.Groups[2].Value) * 60 + double.Parse(tm.Groups[3].Value, CultureInfo.InvariantCulture);
                        int pct = Math.Max(1, Math.Min(99, (int)((cur / totalSec) * 100.0)));
                        onProgress(pct);
                    }
                }
                p.WaitForExit();
                if (p.ExitCode != 0 || !File.Exists(outPath))
                {
                    throw new Exception("FFmpeg error (code " + p.ExitCode + ")");
                }
            }
            onProgress(100);
        }

        private void Run7ZipStep(string inPath, string outPath, string toExt, ConvertJobOptions opts)
        {
            string exe = _engines.GetExecutable("7zip");
            if (string.IsNullOrEmpty(exe)) throw new Exception("7-Zip is not installed");
            string tmpDir = Path.Combine(Path.GetTempPath(), "aw_7z_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmpDir);
            string pwd = (opts != null && !string.IsNullOrEmpty(opts.ArchivePassword)) ? opts.ArchivePassword : "";
            string pFlag = string.IsNullOrEmpty(pwd) ? "" : (" -p\"" + pwd.Replace("\"", "") + "\"");
            try
            {
                RunExternalCli(exe, "x \"" + inPath + "\" -o\"" + tmpDir + "\"" + pFlag + " -y", 120000);
                string tFlag = toExt == "7z" ? "-t7z" : (toExt == "tar" ? "-ttar" : (toExt == "gz" ? "-tgzip" : "-tzip"));
                RunExternalCli(exe, "a " + tFlag + pFlag + " \"" + outPath + "\" \"" + tmpDir + "\\*\" -y", 120000);
            }
            finally
            {
                pwd = "";
                pFlag = "";
                if (opts != null) opts.ArchivePassword = "";
                try { Directory.Delete(tmpDir, true); } catch { }
            }
        }

        private void RunLibreOfficeStep(string inPath, string outPath, string toExt)
        {
            string exe = _engines.GetExecutable("libreoffice");
            if (string.IsNullOrEmpty(exe)) throw new Exception("LibreOffice is not installed");
            string tmpDir = Path.Combine(Path.GetTempPath(), "aw_lo_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmpDir);
            try
            {
                RunExternalCli(exe, "--headless --convert-to " + toExt + " --outdir \"" + tmpDir + "\" \"" + inPath + "\"", 120000);
                string[] produced = Directory.GetFiles(tmpDir, "*." + toExt);
                if (produced.Length == 0) throw new Exception("LibreOffice produced no output");
                if (File.Exists(outPath)) File.Delete(outPath);
                File.Move(produced[0], outPath);
            }
            finally
            {
                try { Directory.Delete(tmpDir, true); } catch { }
            }
        }

        private void RunGhostscriptStep(string inPath, string outPath, string toExt, ConvertJobOptions opts)
        {
            string exe = _engines.GetExecutable("ghostscript");
            if (string.IsNullOrEmpty(exe)) throw new Exception("Ghostscript is not installed");
            string dev = toExt == "jpg" ? "jpeg" : (toExt == "tif" ? "tiff24nc" : (toExt == "pdf" ? "pdfwrite" : "png16m"));
            string extra = toExt == "pdf" ? "-dPDFSETTINGS=/ebook " : "-r150 -dFirstPage=1 -dLastPage=1 ";
            if (toExt == "pdf" && opts != null && opts.Grayscale)
                extra += "-sColorConversionStrategy=Gray -dProcessColorModel=/DeviceGray ";
            if (toExt == "pdf" && opts != null && (opts.PdfNUp == 2 || opts.PdfNUp == 4 || opts.PdfNUp == 6 || opts.PdfNUp == 9))
            {
                int cols = opts.PdfNUp == 2 ? 2 : (opts.PdfNUp == 4 ? 2 : (opts.PdfNUp == 6 ? 3 : 3));
                int rows = opts.PdfNUp == 2 ? 1 : (opts.PdfNUp == 4 ? 2 : (opts.PdfNUp == 6 ? 2 : 3));
                string ps = string.Format(
                    CultureInfo.InvariantCulture,
                    "-c \"<< /PageSize [595 842] /BeginPage {{ {0} mod dup {1} mod 595 {1} div mul exch {1} idiv {2} sub neg 1 sub 842 {2} div mul translate {3:0.###} {4:0.###} scale }} /EndPage {{ exch pop 2 ne exch 1 add {0} mod 0 eq and }} >> setpagedevice\" -f ",
                    opts.PdfNUp, cols, rows, 1.0 / cols, 1.0 / rows);
                extra += ps;
            }
            RunExternalCli(exe, "-dNOPAUSE -dBATCH -sDEVICE=" + dev + " " + extra + "-sOutputFile=\"" + outPath + "\" \"" + inPath + "\"", 120000);
        }

        private static void RunExternalCli(string exe, string args, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };
            using (Process p = Process.Start(psi))
            {
                if (p == null) throw new Exception("Cannot launch " + Path.GetFileName(exe));
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new Exception("Timeout running " + Path.GetFileName(exe));
                }
                if (p.ExitCode != 0)
                {
                    throw new Exception(Path.GetFileName(exe) + " exited with code " + p.ExitCode);
                }
            }
        }

        private static string GetUniqueOutputPath(string dir, string baseName, string ext)
        {
            string cand = Path.Combine(dir, baseName + "." + ext);
            if (!File.Exists(cand)) return cand;
            for (int i = 1; i < 999; i++)
            {
                string next = Path.Combine(dir, baseName + "_" + i + "." + ext);
                if (!File.Exists(next)) return next;
            }
            return Path.Combine(dir, baseName + "_" + DateTime.UtcNow.Ticks + "." + ext);
        }

        private static void MoveToRecycleBin(string path)
        {
            try
            {
                SHFILEOPSTRUCT op = new SHFILEOPSTRUCT
                {
                    wFunc = 0x0003, // FO_DELETE
                    pFrom = path + "\0\0",
                    fFlags = 0x0040 | 0x0010 | 0x0004 // FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT
                };
                SHFileOperation(ref op);
            }
            catch { }
        }

        private void NotifyQueue()
        {
            Action<List<ConvertJobItem>> cb = OnQueueChanged;
            if (cb != null)
            {
                try { cb(GetJobsSnapshot()); } catch { }
            }
        }
    }
}
