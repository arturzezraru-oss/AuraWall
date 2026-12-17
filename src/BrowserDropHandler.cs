using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AuraWall
{
    /// <summary>
    /// Handles files selected in Windows Explorer, Clipboard file lists, and Drag & Drop directly from web browsers
    /// (downloading images/links with live speed & progress callbacks).
    /// </summary>
    public static class BrowserDropHandler
    {
        public static List<string> GetActiveExplorerOrClipboardFiles()
        {
            List<string> result = new List<string>();
            try
            {
                IntPtr fg = ShellNative.GetForegroundWindow();
                Type shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    try
                    {
                        object windows = shellType.InvokeMember("Windows", BindingFlags.InvokeMethod, null, shell, null);
                        if (windows != null)
                        {
                            int count = Convert.ToInt32(windows.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, windows, null));
                            for (int i = 0; i < count; i++)
                            {
                                object win = windows.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, windows, new object[] { i });
                                if (win == null) continue;
                                try
                                {
                                    long hwndVal = Convert.ToInt64(win.GetType().InvokeMember("HWND", BindingFlags.GetProperty, null, win, null));
                                    if (fg != IntPtr.Zero && new IntPtr(hwndVal) != fg) continue;
                                    object doc = win.GetType().InvokeMember("Document", BindingFlags.GetProperty, null, win, null);
                                    if (doc == null) continue;
                                    object sel = doc.GetType().InvokeMember("SelectedItems", BindingFlags.InvokeMethod, null, doc, null);
                                    if (sel == null) continue;
                                    int sc = Convert.ToInt32(sel.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, sel, null));
                                    for (int j = 0; j < sc; j++)
                                    {
                                        object it = sel.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, sel, new object[] { j });
                                        if (it == null) continue;
                                        string p = Convert.ToString(it.GetType().InvokeMember("Path", BindingFlags.GetProperty, null, it, null));
                                        if (!string.IsNullOrWhiteSpace(p) && File.Exists(p)) result.Add(p);
                                    }
                                    if (result.Count > 0) break;
                                }
                                catch { }
                            }
                        }
                    }
                    finally
                    {
                        try { Marshal.FinalReleaseComObject(shell); } catch { }
                    }
                }
            }
            catch { }

            if (result.Count == 0)
            {
                try
                {
                    if (Clipboard.ContainsFileDropList())
                    {
                        foreach (string f in Clipboard.GetFileDropList())
                        {
                            if (!string.IsNullOrWhiteSpace(f) && File.Exists(f)) result.Add(f);
                        }
                    }
                }
                catch { }
            }
            return result;
        }

        public static bool CanAcceptDrop(IDataObject data)
        {
            if (data == null) return false;
            return data.GetDataPresent(DataFormats.FileDrop) ||
                   data.GetDataPresent(DataFormats.Bitmap) ||
                   data.GetDataPresent("HTML Format") ||
                   data.GetDataPresent(DataFormats.UnicodeText) ||
                   data.GetDataPresent(DataFormats.Text);
        }

        public static string ExtractUrlFromDrop(IDataObject data)
        {
            if (data == null) return null;
            try
            {
                if (data.GetDataPresent("HTML Format"))
                {
                    string html = data.GetData("HTML Format") as string;
                    if (!string.IsNullOrEmpty(html))
                    {
                        Match mImg = Regex.Match(html, "<img[^>]+src=[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                        if (mImg.Success && mImg.Groups[1].Value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                            return mImg.Groups[1].Value;
                        Match mHref = Regex.Match(html, "href=[\"'](https?://[^\"']+)[\"']", RegexOptions.IgnoreCase);
                        if (mHref.Success) return mHref.Groups[1].Value;
                    }
                }
                string txt = (data.GetDataPresent(DataFormats.UnicodeText) ? data.GetData(DataFormats.UnicodeText) as string : null)
                    ?? (data.GetDataPresent(DataFormats.Text) ? data.GetData(DataFormats.Text) as string : null);
                if (!string.IsNullOrWhiteSpace(txt))
                {
                    txt = txt.Trim();
                    if (txt.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || txt.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        return txt;
                }
            }
            catch { }
            return null;
        }

        public static string SaveDroppedBitmap(IDataObject data)
        {
            try
            {
                if (data != null && data.GetDataPresent(DataFormats.Bitmap))
                {
                    using (Image img = data.GetData(DataFormats.Bitmap) as Image)
                    {
                        if (img != null)
                        {
                            string dir = GetDropDownloadsDir();
                            string p = Path.Combine(dir, "BrowserDrop_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                            img.Save(p, ImageFormat.Png);
                            return p;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static void DownloadUrlAsync(string url, Action<int, string> onProgress, Action<string, string> onDone)
        {
            Task.Run(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AuraWall/1.0";
                    req.Timeout = 15000;
                    req.ReadWriteTimeout = 20000;

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        string ext = GuessExtension(url, resp.ContentType);
                        string rawName = "BrowserFile_" + DateTime.Now.ToString("HHmmss");
                        try
                        {
                            string uName = Path.GetFileNameWithoutExtension(new Uri(url).LocalPath);
                            if (!string.IsNullOrWhiteSpace(uName))
                            {
                                uName = Regex.Replace(uName, "[^A-Za-z0-9_\\-]", "_");
                                if (uName.Length > 40) uName = uName.Substring(0, 40);
                                if (uName.Length >= 2) rawName = uName;
                            }
                        }
                        catch { }

                        string dir = GetDropDownloadsDir();
                        string outPath = Path.Combine(dir, rawName + "." + ext);
                        for (int i = 2; File.Exists(outPath) && i < 99; i++)
                            outPath = Path.Combine(dir, rawName + "_" + i + "." + ext);

                        long total = resp.ContentLength;
                        long readTotal = 0;
                        Stopwatch sw = Stopwatch.StartNew();
                        long lastRep = 0;
                        byte[] buf = new byte[32768];
                        using (Stream rs = resp.GetResponseStream())
                        using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            int n;
                            while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                            {
                                fs.Write(buf, 0, n);
                                readTotal += n;
                                long ms = sw.ElapsedMilliseconds;
                                if (ms - lastRep >= 80)
                                {
                                    lastRep = ms;
                                    int pct = total > 0 ? (int)Math.Min(99, (readTotal * 100L) / total) : 50;
                                    double mbps = (readTotal / (1024.0 * 1024.0)) / Math.Max(0.08, ms / 1000.0);
                                    if (onProgress != null) onProgress(pct, mbps.ToString("0.0") + " MB/s");
                                }
                            }
                        }
                        if (onDone != null) onDone(outPath, null);
                    }
                }
                catch (Exception ex)
                {
                    if (onDone != null) onDone(null, ex.Message);
                }
            });
        }

        private static string GetDropDownloadsDir()
        {
            string dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (!Directory.Exists(dl)) dl = ConfigStore.DownloadsDir;
            try { Directory.CreateDirectory(dl); } catch { }
            return dl;
        }

        private static string GuessExtension(string url, string contentType)
        {
            string ct = (contentType ?? "").ToLowerInvariant();
            if (ct.Contains("image/png")) return "png";
            if (ct.Contains("image/jpeg") || ct.Contains("image/jpg")) return "jpg";
            if (ct.Contains("image/webp")) return "webp";
            if (ct.Contains("image/gif")) return "gif";
            if (ct.Contains("image/svg")) return "svg";
            if (ct.Contains("image/avif")) return "avif";
            if (ct.Contains("video/mp4")) return "mp4";
            if (ct.Contains("video/webm")) return "webm";
            if (ct.Contains("audio/mpeg")) return "mp3";
            if (ct.Contains("application/pdf")) return "pdf";
            if (ct.Contains("application/zip")) return "zip";
            try
            {
                string ext = Path.GetExtension(new Uri(url).LocalPath).TrimStart('.').ToLowerInvariant();
                if (!string.IsNullOrEmpty(ext) && ext.Length <= 5) return ext;
            }
            catch { }
            return "png";
        }
    }
}
