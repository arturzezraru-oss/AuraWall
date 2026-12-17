using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading.Tasks;

namespace AuraWall
{
    public class EngineManager
    {
        public static readonly string EnginesDir = Path.Combine(ConfigStore.DataDir, "engines");
        private readonly Dictionary<string, EngineStatusInfo> _engines = new Dictionary<string, EngineStatusInfo>(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new object();

        public event Action<List<EngineStatusInfo>> OnEnginesChanged;

        public EngineManager()
        {
            try { Directory.CreateDirectory(EnginesDir); } catch { }
            RegisterDefinitions();
            ScanAll();
        }

        private void RegisterDefinitions()
        {
            _engines["ffmpeg"] = new EngineStatusInfo
            {
                Id = "ffmpeg",
                Name = "FFmpeg",
                Description = "Video, Audio, GIF, WebP, AVIF, Subtitles",
                CanAutoInstall = true,
                DownloadUrl = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip",
                HomeUrl = "https://www.gyan.dev/ffmpeg/builds/"
            };
            _engines["7zip"] = new EngineStatusInfo
            {
                Id = "7zip",
                Name = "7-Zip CLI",
                Description = "7Z, RAR, TAR, GZ, ZST, ISO Archives",
                CanAutoInstall = true,
                DownloadUrl = "https://www.7-zip.org/a/7zr.exe",
                HomeUrl = "https://www.7-zip.org/"
            };
            _engines["pandoc"] = new EngineStatusInfo
            {
                Id = "pandoc",
                Name = "Pandoc",
                Description = "Markdown, DOCX, HTML, EPUB, LaTeX, RST",
                CanAutoInstall = true,
                DownloadUrl = "https://github.com/jgm/pandoc/releases/download/3.6.4/pandoc-3.6.4-windows-x86_64.zip",
                HomeUrl = "https://pandoc.org/"
            };
            _engines["libreoffice"] = new EngineStatusInfo
            {
                Id = "libreoffice",
                Name = "LibreOffice",
                Description = "DOCX, XLSX, PPTX, ODT, HWP -> PDF/Office",
                CanAutoInstall = false,
                HomeUrl = "https://www.libreoffice.org/download/download-libreoffice/"
            };
            _engines["ghostscript"] = new EngineStatusInfo
            {
                Id = "ghostscript",
                Name = "Ghostscript",
                Description = "PDF -> PNG/JPG, PDF Compression & N-up",
                CanAutoInstall = false,
                HomeUrl = "https://ghostscript.com/releases/gsdnld.html"
            };
            _engines["calibre"] = new EngineStatusInfo
            {
                Id = "calibre",
                Name = "Calibre",
                Description = "EPUB, MOBI, AZW3, FB2, CBZ E-books",
                CanAutoInstall = false,
                HomeUrl = "https://calibre-ebook.com/download_windows"
            };
        }

        public void ScanAll()
        {
            lock (_lock)
            {
                DetectEngine("ffmpeg", new string[] { "ffmpeg.exe" }, new string[] {
                    Path.Combine(EnginesDir, "ffmpeg"),
                    @"C:\ffmpeg\bin",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ffmpeg", "bin")
                });
                DetectEngine("7zip", new string[] { "7z.exe", "7za.exe", "7zr.exe" }, new string[] {
                    Path.Combine(EnginesDir, "7zip"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "7-Zip")
                });
                DetectEngine("pandoc", new string[] { "pandoc.exe" }, new string[] {
                    Path.Combine(EnginesDir, "pandoc"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pandoc"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Pandoc")
                });
                DetectEngine("libreoffice", new string[] { "soffice.exe" }, new string[] {
                    Path.Combine(EnginesDir, "libreoffice"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LibreOffice", "program"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "LibreOffice", "program")
                });
                DetectEngine("ghostscript", new string[] { "gswin64c.exe", "gswin32c.exe" }, FindGhostscriptDirs());
                DetectEngine("calibre", new string[] { "ebook-convert.exe" }, new string[] {
                    Path.Combine(EnginesDir, "calibre"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Calibre2"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Calibre2")
                });
            }
            NotifyChanged();
        }

        private static string[] FindGhostscriptDirs()
        {
            List<string> dirs = new List<string>();
            dirs.Add(Path.Combine(EnginesDir, "ghostscript"));
            string gsRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "gs");
            if (Directory.Exists(gsRoot))
            {
                try
                {
                    foreach (string d in Directory.GetDirectories(gsRoot))
                        dirs.Add(Path.Combine(d, "bin"));
                }
                catch { }
            }
            return dirs.ToArray();
        }

        private void DetectEngine(string id, string[] exeNames, string[] searchDirs)
        {
            EngineStatusInfo info;
            if (!_engines.TryGetValue(id, out info)) return;
            string found = null;

            // 1. Search explicit directories (including recursive inside EnginesDir\<id>)
            foreach (string dir in searchDirs)
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                foreach (string exe in exeNames)
                {
                    string direct = Path.Combine(dir, exe);
                    if (File.Exists(direct)) { found = direct; break; }
                    if (dir.StartsWith(EnginesDir, StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            string[] deep = Directory.GetFiles(dir, exe, SearchOption.AllDirectories);
                            if (deep.Length > 0) { found = deep[0]; break; }
                        }
                        catch { }
                    }
                }
                if (found != null) break;
            }

            // 2. Search PATH
            if (found == null)
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string seg in pathEnv.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string s = seg.Trim().Trim('"');
                    if (string.IsNullOrEmpty(s) || !Directory.Exists(s)) continue;
                    foreach (string exe in exeNames)
                    {
                        string cand = Path.Combine(s, exe);
                        if (File.Exists(cand)) { found = cand; break; }
                    }
                    if (found != null) break;
                }
            }

            info.Installed = (found != null);
            info.ExecutablePath = found ?? "";
            info.Version = found != null ? "Ready" : "";
        }

        public bool IsReady(string engineId)
        {
            if (string.Equals(engineId, "builtin", StringComparison.OrdinalIgnoreCase)) return true;
            lock (_lock)
            {
                EngineStatusInfo info;
                return _engines.TryGetValue(engineId, out info) && info.Installed && File.Exists(info.ExecutablePath);
            }
        }

        public string GetExecutable(string engineId)
        {
            lock (_lock)
            {
                EngineStatusInfo info;
                return (_engines.TryGetValue(engineId, out info) && info.Installed) ? info.ExecutablePath : "";
            }
        }

        public List<EngineStatusInfo> GetAllStatuses()
        {
            lock (_lock)
            {
                List<EngineStatusInfo> list = new List<EngineStatusInfo>();
                foreach (EngineStatusInfo e in _engines.Values)
                {
                    list.Add(new EngineStatusInfo
                    {
                        Id = e.Id,
                        Name = e.Name,
                        Description = e.Description,
                        Installed = e.Installed,
                        ExecutablePath = e.ExecutablePath,
                        Version = e.Version,
                        CanAutoInstall = e.CanAutoInstall,
                        IsDownloading = e.IsDownloading,
                        DownloadProgress = e.DownloadProgress,
                        DownloadSpeed = e.DownloadSpeed,
                        DownloadEta = e.DownloadEta,
                        DownloadUrl = e.DownloadUrl,
                        HomeUrl = e.HomeUrl
                    });
                }
                return list;
            }
        }

        public void InstallEngineAsync(string engineId)
        {
            EngineStatusInfo info;
            lock (_lock)
            {
                if (!_engines.TryGetValue(engineId, out info)) return;
                if (info.IsDownloading) return;
                if (!info.CanAutoInstall || string.IsNullOrEmpty(info.DownloadUrl))
                {
                    if (!string.IsNullOrEmpty(info.HomeUrl))
                    {
                        try { Process.Start(new ProcessStartInfo { FileName = info.HomeUrl, UseShellExecute = true }); } catch { }
                    }
                    return;
                }
                info.IsDownloading = true;
                info.DownloadProgress = 0;
                info.DownloadSpeed = "0 MB/s";
                info.DownloadEta = "...";
            }
            NotifyChanged();

            Task.Run(delegate
            {
                string destDir = Path.Combine(EnginesDir, engineId);
                string tmpFile = Path.Combine(EnginesDir, engineId + "_dl.tmp");
                try
                {
                    Directory.CreateDirectory(destDir);
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(info.DownloadUrl);
                    req.UserAgent = "AuraWall-EngineManager/1.0";
                    req.Timeout = 20000;
                    req.ReadWriteTimeout = 30000;

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (FileStream fs = new FileStream(tmpFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        long total = resp.ContentLength;
                        byte[] buf = new byte[65536];
                        long readTotal = 0;
                        Stopwatch sw = Stopwatch.StartNew();
                        long lastNotify = 0;
                        int n;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, n);
                            readTotal += n;
                            long nowMs = sw.ElapsedMilliseconds;
                            if (nowMs - lastNotify >= 220)
                            {
                                lastNotify = nowMs;
                                double sec = Math.Max(0.1, nowMs / 1000.0);
                                double mbps = (readTotal / (1024.0 * 1024.0)) / sec;
                                int pct = total > 0 ? (int)Math.Min(98, (readTotal * 100L) / total) : 50;
                                string eta = "";
                                if (total > 0 && readTotal > 0)
                                {
                                    double remSec = ((total - readTotal) / (double)readTotal) * sec;
                                    eta = remSec < 60 ? ((int)Math.Ceiling(remSec) + "s") : ((int)Math.Ceiling(remSec / 60.0) + "m");
                                }
                                lock (_lock)
                                {
                                    info.DownloadProgress = pct;
                                    info.DownloadSpeed = mbps.ToString("0.0") + " MB/s";
                                    info.DownloadEta = eta;
                                }
                                NotifyChanged();
                            }
                        }
                    }

                    // Extract or place executable
                    if (info.DownloadUrl.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        lock (_lock) { info.DownloadProgress = 99; info.DownloadSpeed = "Extracting..."; info.DownloadEta = ""; }
                        NotifyChanged();
                        string fullDest = Path.GetFullPath(destDir);
                        using (ZipArchive za = ZipFile.OpenRead(tmpFile))
                        {
                            foreach (ZipArchiveEntry entry in za.Entries)
                            {
                                if (string.IsNullOrEmpty(entry.Name)) continue;
                                string outP = Path.GetFullPath(Path.Combine(fullDest, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                                if (!outP.StartsWith(fullDest, StringComparison.OrdinalIgnoreCase)) continue;
                                string parent = Path.GetDirectoryName(outP);
                                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                                entry.ExtractToFile(outP, true);
                            }
                        }
                        try { File.Delete(tmpFile); } catch { }
                    }
                    else
                    {
                        string fileName = Path.GetFileName(new Uri(info.DownloadUrl).LocalPath);
                        string targetExe = Path.Combine(destDir, fileName);
                        if (File.Exists(targetExe)) File.Delete(targetExe);
                        File.Move(tmpFile, targetExe);
                    }
                }
                catch (Exception ex)
                {
                    Program.LogError("EngineManager.Install(" + engineId + "): " + ex.Message);
                    try { if (File.Exists(tmpFile)) File.Delete(tmpFile); } catch { }
                }
                finally
                {
                    lock (_lock)
                    {
                        info.IsDownloading = false;
                        info.DownloadProgress = 0;
                        info.DownloadSpeed = "";
                        info.DownloadEta = "";
                    }
                    ScanAll();
                }
            });
        }

        private void NotifyChanged()
        {
            Action<List<EngineStatusInfo>> cb = OnEnginesChanged;
            if (cb != null)
            {
                try { cb(GetAllStatuses()); } catch { }
            }
        }
    }
}
