using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AuraWall
{
    public static class AiUpscalerService
    {
        private const string ReleaseZipUrl = "https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip";
        private static readonly object _setupLock = new object();

        public static string EngineDir
        {
            get { return Path.Combine(ConfigStore.DataDir, "tools", "realesrgan"); }
        }

        public static string ExePath
        {
            get { return Path.Combine(EngineDir, "realesrgan-ncnn-vulkan.exe"); }
        }

        public static bool IsInstalled()
        {
            return File.Exists(ExePath) && Directory.Exists(Path.Combine(EngineDir, "models"));
        }

        private static void EnsureEngineInstalled(Action<string> onStatus)
        {
            if (IsInstalled()) return;
            lock (_setupLock)
            {
                if (IsInstalled()) return;
                if (!Directory.Exists(EngineDir)) Directory.CreateDirectory(EngineDir);

                string zipPath = Path.Combine(ConfigStore.DataDir, "realesrgan_tmp.zip");
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    if (onStatus != null) onStatus("downloading:0");

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ReleaseZipUrl);
                    req.UserAgent = "AuraWall-AI-Upscaler";
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream src = resp.GetResponseStream())
                    using (FileStream fs = File.Create(zipPath))
                    {
                        long total = resp.ContentLength;
                        byte[] buf = new byte[65536];
                        long copied = 0;
                        int read;
                        int lastPct = -1;
                        while ((read = src.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, read);
                            copied += read;
                            if (total > 0 && onStatus != null)
                            {
                                int pct = (int)Math.Min(99, (copied * 100L) / total);
                                if (pct != lastPct && pct - lastPct >= 5)
                                {
                                    lastPct = pct;
                                    onStatus("downloading:" + pct);
                                }
                            }
                        }
                    }

                    if (onStatus != null) onStatus("extracting");
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Expand-Archive -LiteralPath '" + zipPath.Replace("'", "''") + "' -DestinationPath '" + EngineDir.Replace("'", "''") + "' -Force\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(90000);
                    }

                    if (!File.Exists(ExePath))
                    {
                        // Handle nested folder if zip ever wraps files in a subfolder
                        string[] found = Directory.GetFiles(EngineDir, "realesrgan-ncnn-vulkan.exe", SearchOption.AllDirectories);
                        if (found.Length > 0)
                        {
                            string subDir = Path.GetDirectoryName(found[0]);
                            foreach (string f in Directory.GetFiles(subDir))
                            {
                                File.Copy(f, Path.Combine(EngineDir, Path.GetFileName(f)), true);
                            }
                            string subModels = Path.Combine(subDir, "models");
                            string dstModels = Path.Combine(EngineDir, "models");
                            if (Directory.Exists(subModels))
                            {
                                if (!Directory.Exists(dstModels)) Directory.CreateDirectory(dstModels);
                                foreach (string mf in Directory.GetFiles(subModels))
                                    File.Copy(mf, Path.Combine(dstModels, Path.GetFileName(mf)), true);
                            }
                        }
                    }

                    if (!IsInstalled())
                        throw new Exception("Real-ESRGAN installation incomplete.");
                }
                finally
                {
                    try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
                }
            }
        }

        public static Task<string> UpscaleImageTo4KAsync(string inputPath, string modelName, Action<string> onStatus)
        {
            return UpscaleImageAsync(inputPath, modelName, "3840x2160", onStatus);
        }

        public static Task<string> UpscaleImageAsync(string inputPath, string modelName, string targetRes, Action<string> onStatus)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
                    throw new FileNotFoundException("Source image not found");

                string mdl = string.IsNullOrWhiteSpace(modelName) ? "realesrgan-x4plus-anime" : modelName.Trim();
                int maxW = 3840, maxH = 2160;
                string tag = "4K_AI";
                string tr = (targetRes ?? "3840x2160").Trim().ToLowerInvariant();
                if (tr == "1920x1080") { maxW = 1920; maxH = 1080; tag = "1080p_AI"; }
                else if (tr == "2560x1440") { maxW = 2560; maxH = 1440; tag = "2K_AI"; }
                else if (tr == "3440x1440") { maxW = 3440; maxH = 1440; tag = "UW_AI"; }
                else if (tr == "5120x2880") { maxW = 5120; maxH = 2880; tag = "5K_AI"; }
                else if (tr == "7680x4320") { maxW = 7680; maxH = 4320; tag = "8K_AI"; }

                EnsureEngineInstalled(onStatus);

                if (onStatus != null) onStatus("upscaling");

                string baseName = Path.GetFileNameWithoutExtension(inputPath);
                baseName = Regex.Replace(baseName ?? "wallpaper", @"[^a-zA-Z0-9а-яА-ЯёЁіїєґІЇЄҐ_\- ]+", "").Trim();
                if (baseName.Length > 42) baseName = baseName.Substring(0, 42).Trim();
                if (string.IsNullOrEmpty(baseName)) baseName = "wallpaper";

                string rawOut = Path.Combine(ConfigStore.DataDir, "upscale_raw_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".png");
                string finalOut = Path.Combine(ConfigStore.DownloadsDir, baseName + "_" + tag + "_" + DateTime.UtcNow.ToString("HHmmss") + ".jpg");

                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = ExePath,
                        WorkingDirectory = EngineDir,
                        Arguments = "-i \"" + inputPath + "\" -o \"" + rawOut + "\" -n " + mdl + " -s 4 -f png",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    };

                    using (Process proc = Process.Start(psi))
                    {
                        if (proc == null) throw new Exception("Failed to launch Real-ESRGAN");
                        if (!proc.WaitForExit(180000))
                        {
                            try { proc.Kill(); } catch { }
                            throw new Exception("AI Upscale timed out");
                        }
                        if (proc.ExitCode != 0 || !File.Exists(rawOut))
                        {
                            string err = "";
                            try { err = proc.StandardError.ReadToEnd(); } catch { }
                            throw new Exception("Real-ESRGAN failed (code " + proc.ExitCode + "): " + err);
                        }
                    }

                    // Fit to requested target resolution (supersampling down or scaling up cleanly while keeping aspect ratio)
                    using (Image srcImg = Image.FromFile(rawOut))
                    {
                        double ratio = Math.Min((double)maxW / srcImg.Width, (double)maxH / srcImg.Height);
                        int tw = Math.Max(1, (int)Math.Round(srcImg.Width * ratio));
                        int th = Math.Max(1, (int)Math.Round(srcImg.Height * ratio));

                        using (Bitmap bmp = new Bitmap(tw, th, PixelFormat.Format24bppRgb))
                        {
                            bmp.SetResolution(srcImg.HorizontalResolution, srcImg.VerticalResolution);
                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.CompositingMode = CompositingMode.SourceCopy;
                                g.CompositingQuality = CompositingQuality.HighQuality;
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.SmoothingMode = SmoothingMode.HighQuality;
                                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                g.DrawImage(srcImg, 0, 0, tw, th);
                            }

                            ImageCodecInfo jpgEnc = GetEncoder(ImageFormat.Jpeg);
                            if (jpgEnc != null)
                            {
                                using (EncoderParameters ep = new EncoderParameters(1))
                                {
                                    ep.Param[0] = new EncoderParameter(Encoder.Quality, 95L);
                                    bmp.Save(finalOut, jpgEnc, ep);
                                }
                            }
                            else
                            {
                                bmp.Save(finalOut, ImageFormat.Png);
                            }
                        }
                    }

                    return finalOut;
                }
                finally
                {
                    try { if (File.Exists(rawOut)) File.Delete(rawOut); } catch { }
                }
            });
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            for (int i = 0; i < codecs.Length; i++)
            {
                if (codecs[i].FormatID == format.Guid) return codecs[i];
            }
            return null;
        }
    }
}
