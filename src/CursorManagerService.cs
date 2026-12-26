using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace AuraWall
{
    public class CursorPackInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string Source { get; set; } // "builtin" | "installed" | "online"
        public string PreviewUrl { get; set; }
        public string DownloadUrl { get; set; }
        public int CursorCount { get; set; }
        public bool IsActive { get; set; }
        public string AccentHex { get; set; }
    }

    /// <summary>
    /// Full Windows Cursor Workshop & System Manager:
    /// - Searches online cursor packs directly inside AuraWall (rw-designer.com cursor library, zero browser needed)
    /// - 1-click ZIP download, extraction, smart role mapping (.cur / .ani), and instant system-wide apply via SPI_SETCURSORS
    /// - Built-in HD vector-generated signature packs (Glacial Cyan, Obsidian Violet, macOS Dark, Cyberpunk Emerald, Crimson)
    /// - Safe automatic backup & 1-click restore of original Windows cursors + live cursor size control
    /// </summary>
    public class CursorManagerService
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        public static readonly string CursorsDir = Path.Combine(ConfigStore.DataDir, "cursors");
        private static readonly string BackupFile = Path.Combine(CursorsDir, "original_cursors_backup.json");
        private static readonly string ActiveMetaFile = Path.Combine(CursorsDir, "active_pack.txt");

        private static readonly string[] WinRoles = new string[]
        {
            "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam",
            "NWPen", "No", "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW",
            "SizeAll", "UpArrow", "Hand", "Person", "Pin"
        };

        private static readonly Regex RxOnlinePack = new Regex(
            @"<a\s+class=""item""\s+href=""/cursor-set/([^""]+)""[^>]*>\s*<img\s+src=""([^""]+)""[^>]*>\s*<span\s+class=""setname"">([^<]+)</span>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex RxSanitizeId = new Regex(@"[^a-z0-9_\-]+", RegexOptions.Compiled);

        private readonly object _ioLock = new object();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        private bool _activePackLoaded = false;
        private string _cachedActivePackId = "";

        static CursorManagerService()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        public CursorManagerService()
        {
            try
            {
                if (!Directory.Exists(CursorsDir)) Directory.CreateDirectory(CursorsDir);
            }
            catch { }
        }

        public string GetActivePackId()
        {
            lock (_ioLock)
            {
                if (_activePackLoaded) return _cachedActivePackId;
                try
                {
                    if (File.Exists(ActiveMetaFile))
                        _cachedActivePackId = File.ReadAllText(ActiveMetaFile, Encoding.UTF8).Trim();
                    else
                        _cachedActivePackId = "";
                }
                catch { _cachedActivePackId = ""; }
                _activePackLoaded = true;
                return _cachedActivePackId;
            }
        }

        public int GetCursorBaseSize()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("CursorBaseSize");
                        int sz;
                        if (v != null && int.TryParse(Convert.ToString(v), out sz))
                        {
                            if (sz >= 32 && sz <= 96) return sz;
                        }
                    }
                }
            }
            catch { }
            return 32;
        }

        public void SetCursorBaseSize(int px)
        {
            int clamped = Math.Max(32, Math.Min(64, px));
            lock (_ioLock)
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                    {
                        if (k != null) k.SetValue("CursorBaseSize", clamped, RegistryValueKind.DWord);
                    }
                    SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                }
                catch { }
            }
        }

        public List<CursorPackInfo> GetLocalAndBuiltinPacks()
        {
            string activeId = GetActivePackId();
            var list = new List<CursorPackInfo>();

            // 1. Built-in HD procedural packs (always available offline — full 15-role sets!)
            list.Add(new CursorPackInfo { Id = "builtin_glacial", Name = "Glacial Cyan Glass", Author = "AuraWall", Source = "builtin", AccentHex = "#38bdf8", CursorCount = 15, IsActive = activeId == "builtin_glacial" });
            list.Add(new CursorPackInfo { Id = "builtin_violet", Name = "Obsidian Neon Violet", Author = "AuraWall", Source = "builtin", AccentHex = "#8b5cf6", CursorCount = 15, IsActive = activeId == "builtin_violet" });
            list.Add(new CursorPackInfo { Id = "builtin_macos", Name = "macOS Crisp Dark", Author = "AuraWall", Source = "builtin", AccentHex = "#111827", CursorCount = 15, IsActive = activeId == "builtin_macos" });
            list.Add(new CursorPackInfo { Id = "builtin_emerald", Name = "Cyberpunk Emerald", Author = "AuraWall", Source = "builtin", AccentHex = "#10b981", CursorCount = 15, IsActive = activeId == "builtin_emerald" });
            list.Add(new CursorPackInfo { Id = "builtin_crimson", Name = "Crimson Esports", Author = "AuraWall", Source = "builtin", AccentHex = "#f43f5e", CursorCount = 15, IsActive = activeId == "builtin_crimson" });

            // 2. Installed / Downloaded packs from disk
            try
            {
                if (Directory.Exists(CursorsDir))
                {
                    foreach (string dir in Directory.GetDirectories(CursorsDir))
                    {
                        string id = Path.GetFileName(dir);
                        if (string.IsNullOrEmpty(id) || id.StartsWith("builtin_")) continue;
                        string[] curFiles = GetCursorFilesRecursive(dir);
                        if (curFiles.Length == 0) continue;

                        CursorPackInfo meta = null;
                        string metaFile = Path.Combine(dir, "pack.json");
                        if (File.Exists(metaFile))
                        {
                            try
                            {
                                string rawMeta = File.ReadAllText(metaFile, Encoding.UTF8);
                                lock (_ioLock) { meta = _json.Deserialize<CursorPackInfo>(rawMeta); }
                            }
                            catch { }
                        }
                        if (meta == null)
                        {
                            meta = new CursorPackInfo { Id = id, Name = id.Replace("-", " ").Replace("_", " "), Author = "Installed" };
                        }
                        meta.Id = id;
                        meta.Source = "installed";
                        meta.CursorCount = curFiles.Length;
                        meta.IsActive = string.Equals(activeId, id, StringComparison.OrdinalIgnoreCase);
                        list.Add(meta);
                    }
                }
            }
            catch { }

            return list;
        }

        public Task<List<CursorPackInfo>> SearchOnlineAsync(string query, int page)
        {
            return Task.Run(delegate
            {
                var results = new List<CursorPackInfo>();
                string activeId = GetActivePackId();
                try
                {
                    string q = (query ?? "").Trim();
                    string url;
                    if (!string.IsNullOrEmpty(q))
                    {
                        url = "https://www.rw-designer.com/cursor-library?search=" + Uri.EscapeDataString(q);
                        if (page > 0) url += "&page=" + page;
                    }
                    else
                    {
                        int offset = Math.Max(0, page) * 40;
                        url = "https://www.rw-designer.com/cursor-library/set-" + offset;
                    }

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AuraWall/5.0";
                    req.Timeout = 10000;
                    req.ReadWriteTimeout = 10000;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    string html = "";
                    try
                    {
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (Stream rs = resp.GetResponseStream())
                        {
                            if (rs != null)
                            {
                                using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                                {
                                    html = sr.ReadToEnd();
                                }
                            }
                        }
                    }
                    catch
                    {
                        try { req.Abort(); } catch { }
                        throw;
                    }

                    MatchCollection matches = RxOnlinePack.Matches(html);

                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < matches.Count && results.Count < 36; i++)
                    {
                        string slug = matches[i].Groups[1].Value.Trim();
                        string imgRel = matches[i].Groups[2].Value.Trim();
                        string title = WebUtility.HtmlDecode(matches[i].Groups[3].Value).Trim();
                        if (string.IsNullOrEmpty(slug) || !seen.Add(slug)) continue;

                        string safeId = SanitizeId(slug);
                        results.Add(new CursorPackInfo
                        {
                            Id = safeId,
                            Name = string.IsNullOrEmpty(title) ? slug : title,
                            Author = "Cursor Workshop",
                            Source = "online",
                            PreviewUrl = imgRel.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? imgRel : ("https://www.rw-designer.com" + imgRel),
                            DownloadUrl = "https://www.rw-designer.com/cursor-downloadset/" + slug + ".zip",
                            IsActive = string.Equals(activeId, safeId, StringComparison.OrdinalIgnoreCase)
                        });
                    }
                }
                catch (Exception ex)
                {
                    Program.LogError("CursorManager.SearchOnlineAsync: " + ex.Message);
                }
                return results;
            });
        }

        public Task<CursorPackInfo> DownloadAndApplyOnlineAsync(string id, string name, string previewUrl, string downloadUrl)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrEmpty(downloadUrl)) throw new Exception("Missing download URL.");
                string safeId = SanitizeId(string.IsNullOrEmpty(id) ? name : id);
                string packDir = Path.Combine(CursorsDir, safeId);
                string tmpZip = Path.Combine(Path.GetTempPath(), "aw_cur_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip");

                try
                {
                    HttpWebRequest dlReq = (HttpWebRequest)WebRequest.Create(downloadUrl);
                    dlReq.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AuraWall/5.0";
                    dlReq.Timeout = 15000;
                    dlReq.ReadWriteTimeout = 25000;
                    try
                    {
                        using (HttpWebResponse dlResp = (HttpWebResponse)dlReq.GetResponse())
                        using (Stream dlSrc = dlResp.GetResponseStream())
                        {
                            if (dlSrc == null) throw new Exception("Empty cursor download stream.");
                            using (FileStream dlFs = File.Create(tmpZip))
                            {
                                byte[] buf = new byte[32768];
                                int read;
                                while ((read = dlSrc.Read(buf, 0, buf.Length)) > 0)
                                {
                                    dlFs.Write(buf, 0, read);
                                }
                            }
                        }
                    }
                    catch
                    {
                        try { dlReq.Abort(); } catch { }
                        throw;
                    }

                    if (!File.Exists(tmpZip) || new FileInfo(tmpZip).Length < 64)
                        throw new Exception("Downloaded cursor archive is empty.");

                    Directory.CreateDirectory(packDir);
                    ExtractZipSafeOverwrite(tmpZip, packDir);

                    string[] files = GetCursorFilesRecursive(packDir);
                    if (files.Length == 0)
                        throw new Exception("Archive contains no .cur or .ani cursor files.");

                    var info = new CursorPackInfo
                    {
                        Id = safeId,
                        Name = string.IsNullOrEmpty(name) ? safeId : name,
                        Author = "Cursor Workshop",
                        Source = "installed",
                        PreviewUrl = previewUrl ?? "",
                        DownloadUrl = downloadUrl,
                        CursorCount = files.Length,
                        IsActive = true
                    };
                    string metaJson;
                    lock (_ioLock) { metaJson = _json.Serialize(info); }
                    File.WriteAllText(Path.Combine(packDir, "pack.json"), metaJson, new UTF8Encoding(false));

                    ApplyPack(safeId);
                    return info;
                }
                finally
                {
                    try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
                }
            });
        }

        public CursorPackInfo ImportLocalFiles(string[] paths)
        {
            if (paths == null || paths.Length == 0) return null;
            string first = paths[0];
            string baseName = Path.GetFileNameWithoutExtension(first);
            string safeId = SanitizeId("local_" + baseName + "_" + DateTime.UtcNow.Ticks.ToString().Substring(10));
            string packDir = Path.Combine(CursorsDir, safeId);
            Directory.CreateDirectory(packDir);

            foreach (string p in paths)
            {
                if (!File.Exists(p)) continue;
                string ext = (Path.GetExtension(p) ?? "").ToLowerInvariant();
                if (ext == ".zip")
                {
                    ExtractZipSafeOverwrite(p, packDir);
                }
                else if (ext == ".cur" || ext == ".ani")
                {
                    File.Copy(p, Path.Combine(packDir, Path.GetFileName(p)), true);
                }
            }

            string[] files = GetCursorFilesRecursive(packDir);
            if (files.Length == 0)
            {
                try { Directory.Delete(packDir, true); } catch { }
                throw new Exception("No .cur or .ani files found in selection.");
            }

            var info = new CursorPackInfo
            {
                Id = safeId,
                Name = baseName,
                Author = "Local Import",
                Source = "installed",
                CursorCount = files.Length,
                IsActive = true
            };
            string impJson;
            lock (_ioLock) { impJson = _json.Serialize(info); }
            File.WriteAllText(Path.Combine(packDir, "pack.json"), impJson, new UTF8Encoding(false));
            ApplyPack(safeId);
            return info;
        }

        public void ApplyPack(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId)) return;
            lock (_ioLock)
            {
                BackupOriginalCursorsOnce();

                string packDir = Path.Combine(CursorsDir, packId);
                if (packId.StartsWith("builtin_"))
                {
                    EnsureBuiltinPackFiles(packId, packDir);
                }

                if (!Directory.Exists(packDir)) throw new Exception("Cursor pack directory not found.");
                string[] files = GetCursorFilesRecursive(packDir);
                if (files.Length == 0) throw new Exception("No cursor files found in pack.");

                Dictionary<string, string> mapped = MapCursorRoles(packDir, files);
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (k == null) throw new Exception("Cannot open Windows Cursors registry key.");
                    foreach (string role in WinRoles)
                    {
                        if (mapped.ContainsKey(role) && !string.IsNullOrEmpty(mapped[role]))
                        {
                            k.SetValue(role, mapped[role], RegistryValueKind.ExpandString);
                        }
                        else
                        {
                            // Leave unmapped secondary roles at default instead of broken path
                            k.SetValue(role, "", RegistryValueKind.ExpandString);
                        }
                    }
                    k.SetValue("", "AuraWall (" + packId + ")", RegistryValueKind.String);
                    k.SetValue("Scheme Source", 1, RegistryValueKind.DWord);
                }

                SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                _cachedActivePackId = packId;
                _activePackLoaded = true;
                try { File.WriteAllText(ActiveMetaFile, packId, Encoding.UTF8); } catch { }
            }
        }

        public void ResetToWindowsDefault()
        {
            lock (_ioLock)
            {
                Dictionary<string, string> backup = null;
                try
                {
                    if (File.Exists(BackupFile))
                        backup = _json.Deserialize<Dictionary<string, string>>(File.ReadAllText(BackupFile, Encoding.UTF8));
                }
                catch { }

                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (k != null)
                    {
                        foreach (string role in WinRoles)
                        {
                            string val = (backup != null && backup.ContainsKey(role)) ? (backup[role] ?? "") : "";
                            k.SetValue(role, val, RegistryValueKind.ExpandString);
                        }
                        k.SetValue("", (backup != null && backup.ContainsKey("__Scheme")) ? backup["__Scheme"] : "Windows Default", RegistryValueKind.String);
                        k.SetValue("CursorBaseSize", 32, RegistryValueKind.DWord);
                    }
                }
                SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                _cachedActivePackId = "";
                _activePackLoaded = true;
                try { if (File.Exists(ActiveMetaFile)) File.Delete(ActiveMetaFile); } catch { }
            }
        }

        public void DeleteInstalledPack(string packId)
        {
            if (string.IsNullOrEmpty(packId) || packId.StartsWith("builtin_")) return;
            if (string.Equals(GetActivePackId(), packId, StringComparison.OrdinalIgnoreCase))
            {
                ResetToWindowsDefault();
            }
            string packDir = Path.Combine(CursorsDir, packId);
            if (Directory.Exists(packDir))
            {
                try { Directory.Delete(packDir, true); } catch { }
            }
        }

        private void BackupOriginalCursorsOnce()
        {
            if (File.Exists(BackupFile)) return;
            try
            {
                var dict = new Dictionary<string, string>();
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (k != null)
                    {
                        dict["__Scheme"] = Convert.ToString(k.GetValue("") ?? "Windows Default");
                        foreach (string role in WinRoles)
                        {
                            dict[role] = Convert.ToString(k.GetValue(role) ?? "");
                        }
                    }
                }
                File.WriteAllText(BackupFile, _json.Serialize(dict), new UTF8Encoding(false));
            }
            catch { }
        }

        private static Dictionary<string, string> MapCursorRoles(string packDir, string[] files)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // 1. Try parsing Windows .inf installer inside the pack first (exact author-defined 15-17 role mapping!)
            try
            {
                string[] infs = Directory.GetFiles(packDir, "*.inf", SearchOption.AllDirectories);
                if (infs.Length > 0)
                {
                    ParseInfRoleMap(infs[0], files, map);
                }
            }
            catch { }

            // 2. Smart priority filename heuristics for all 17 Windows cursor roles
            string fallbackArrow = "";
            foreach (string f in files)
            {
                string n = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                if (string.IsNullOrEmpty(fallbackArrow) && f.EndsWith(".cur", StringComparison.OrdinalIgnoreCase))
                    fallbackArrow = f;

                // Match specific roles BEFORE generic Arrow/Normal
                if (!map.ContainsKey("Hand") && (n.Contains("hand") && !n.Contains("handwrit") || n.Contains("link") || n.Contains("finger") || n.Contains("click")))
                    map["Hand"] = f;
                else if (!map.ContainsKey("IBeam") && (n.Contains("beam") || n.Contains("text") || n.Contains("caret")))
                    map["IBeam"] = f;
                else if (!map.ContainsKey("AppStarting") && (n.Contains("work") || n.Contains("appstart") || n.Contains("background") || n.Contains("bg")))
                    map["AppStarting"] = f;
                else if (!map.ContainsKey("Wait") && (n.Contains("busy") || n.Contains("wait") || n.Contains("load") || n.Contains("spin")))
                    map["Wait"] = f;
                else if (!map.ContainsKey("Help") && (n.Contains("help") || n.Contains("question")))
                    map["Help"] = f;
                else if (!map.ContainsKey("Crosshair") && (n.Contains("cross") || n.Contains("prec") || n.Contains("aim")))
                    map["Crosshair"] = f;
                else if (!map.ContainsKey("No") && (n.Contains("unavail") || n.Contains("forbid") || n.Contains("deny") || n.Contains("block") || n.Contains("notallow") || n == "no" || n.EndsWith("_no") || n.EndsWith("-no")))
                    map["No"] = f;
                else if (!map.ContainsKey("SizeAll") && (n.Contains("move") || n.Contains("sizeall") || n.Contains("size_all") || n.Contains("fourway") || n.EndsWith("all")))
                    map["SizeAll"] = f;
                else if (!map.ContainsKey("SizeNS") && (n.Contains("vert") || n.Contains("ns") || n.Contains("n_s") || n.Contains("updown") || n.Contains("sizens")))
                    map["SizeNS"] = f;
                else if (!map.ContainsKey("SizeWE") && (n.Contains("horz") || n.Contains("horiz") || n.Contains("we") || n.Contains("e_w") || n.Contains("leftright") || n.Contains("sizewe")))
                    map["SizeWE"] = f;
                else if (!map.ContainsKey("SizeNWSE") && (n.Contains("dgn1") || n.Contains("diag1") || n.Contains("diag_1") || n.Contains("diagonal 1") || n.Contains("diagonal1") || n.Contains("nwse")))
                    map["SizeNWSE"] = f;
                else if (!map.ContainsKey("SizeNESW") && (n.Contains("dgn2") || n.Contains("diag2") || n.Contains("diag_2") || n.Contains("diagonal 2") || n.Contains("diagonal2") || n.Contains("nesw")))
                    map["SizeNESW"] = f;
                else if (!map.ContainsKey("NWPen") && (n.Contains("pen") || n.Contains("handwrit") || n.Contains("write")))
                    map["NWPen"] = f;
                else if (!map.ContainsKey("UpArrow") && (n.Contains("alt") || n.Contains("uparrow") || n.Contains("up_arrow")))
                    map["UpArrow"] = f;
                else if (!map.ContainsKey("Person") && n.Contains("person"))
                    map["Person"] = f;
                else if (!map.ContainsKey("Pin") && (n.Contains("pin") || n.Contains("locat")))
                    map["Pin"] = f;
                else if (!map.ContainsKey("Arrow") && (n.Contains("arrow") || n.Contains("normal") || n.Contains("pointer") || n.Contains("default") || n.Contains("main") || n.Contains("select")))
                    map["Arrow"] = f;
            }

            if (!map.ContainsKey("Arrow"))
                map["Arrow"] = !string.IsNullOrEmpty(fallbackArrow) ? fallbackArrow : files[0];
            if (!map.ContainsKey("Hand"))
                map["Hand"] = map["Arrow"];
            if (!map.ContainsKey("Person"))
                map["Person"] = map["Hand"];
            if (!map.ContainsKey("Pin"))
                map["Pin"] = map["Hand"];

            return map;
        }

        private static void ParseInfRoleMap(string infPath, string[] files, Dictionary<string, string> map)
        {
            string[] lines = File.ReadAllLines(infPath);
            var vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("[")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim().Trim('"');
                if (!string.IsNullOrEmpty(k) && !string.IsNullOrEmpty(v))
                    vars[k] = v;
            }

            // Standard Windows INF cursor variable names -> registry role names
            string[,] pairs = new string[,]
            {
                { "pointer", "Arrow" }, { "normal", "Arrow" }, { "arrow", "Arrow" },
                { "help", "Help" },
                { "work", "AppStarting" }, { "working", "AppStarting" }, { "appstarting", "AppStarting" },
                { "busy", "Wait" }, { "wait", "Wait" },
                { "cross", "Crosshair" }, { "precision", "Crosshair" },
                { "text", "IBeam" }, { "beam", "IBeam" },
                { "hand", "NWPen" }, { "handwriting", "NWPen" }, { "pen", "NWPen" },
                { "unavailiable", "No" }, { "unavailable", "No" }, { "no", "No" },
                { "vert", "SizeNS" }, { "vertical", "SizeNS" },
                { "horz", "SizeWE" }, { "horizontal", "SizeWE" },
                { "dgn1", "SizeNWSE" }, { "diag1", "SizeNWSE" },
                { "dgn2", "SizeNESW" }, { "diag2", "SizeNESW" },
                { "move", "SizeAll" },
                { "alternate", "UpArrow" }, { "alt", "UpArrow" },
                { "link", "Hand" },
                { "person", "Person" },
                { "pin", "Pin" }
            };

            for (int i = 0; i < pairs.GetLength(0); i++)
            {
                string varKey = pairs[i, 0];
                string role = pairs[i, 1];
                if (map.ContainsKey(role) || !vars.ContainsKey(varKey)) continue;
                string targetFile = Path.GetFileName(vars[varKey]);
                foreach (string f in files)
                {
                    if (string.Equals(Path.GetFileName(f), targetFile, StringComparison.OrdinalIgnoreCase))
                    {
                        map[role] = f;
                        break;
                    }
                }
            }
        }

        private static void ExtractZipSafeOverwrite(string zipPath, string destDir)
        {
            string fullDest = Path.GetFullPath(destDir);
            string sep = Path.DirectorySeparatorChar.ToString();
            string fullDestWithSep = fullDest.EndsWith(sep, StringComparison.Ordinal) ? fullDest : (fullDest + sep);
            using (ZipArchive arch = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in arch.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string target = Path.GetFullPath(Path.Combine(fullDest, entry.FullName));
                    // Guard against Zip Slip path traversal (including sibling directory prefix collision)
                    if (!target.StartsWith(fullDestWithSep, StringComparison.OrdinalIgnoreCase)) continue;
                    string parent = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                    try { entry.ExtractToFile(target, true); } catch { }
                }
            }
        }

        private static string[] GetCursorFilesRecursive(string dir)
        {
            var list = new List<string>();
            if (!Directory.Exists(dir)) return list.ToArray();
            try
            {
                foreach (string f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".ani", StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(f);
                    }
                }
            }
            catch { }
            return list.ToArray();
        }

        private static string SanitizeId(string raw)
        {
            string s = RxSanitizeId.Replace((raw ?? "pack").ToLowerInvariant(), "_").Trim('_');
            if (string.IsNullOrEmpty(s)) s = "pack_" + DateTime.UtcNow.Ticks;
            if (s.Length > 48) s = s.Substring(0, 48);
            return s;
        }

        private static bool IsValidCurFile(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                return fi.Exists && fi.Length > 22;
            }
            catch { return false; }
        }

        // === BUILT-IN HD VECTOR .CUR GENERATOR ===
        private void EnsureBuiltinPackFiles(string packId, string packDir)
        {
            Directory.CreateDirectory(packDir);
            Color fill = Color.FromArgb(235, 56, 189, 248);
            Color rim = Color.FromArgb(255, 240, 249, 255);
            if (packId == "builtin_violet") { fill = Color.FromArgb(240, 139, 92, 246); rim = Color.FromArgb(255, 233, 213, 255); }
            else if (packId == "builtin_macos") { fill = Color.FromArgb(255, 16, 18, 24); rim = Color.FromArgb(255, 255, 255, 255); }
            else if (packId == "builtin_emerald") { fill = Color.FromArgb(240, 16, 185, 129); rim = Color.FromArgb(255, 209, 250, 229); }
            else if (packId == "builtin_crimson") { fill = Color.FromArgb(245, 244, 63, 94); rim = Color.FromArgb(255, 255, 228, 230); }

            string p;
            if (!IsValidCurFile(p = Path.Combine(packDir, "normal_arrow.cur"))) GenerateArrowCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "link_hand.cur"))) GenerateHandCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "text_ibeam.cur"))) GenerateIBeamCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "busy_wait.cur"))) GenerateWaitCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "working_appstarting.cur"))) GenerateAppStartingCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "help_select.cur"))) GenerateHelpCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "precision_cross.cur"))) GenerateCrossCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "unavailable_no.cur"))) GenerateNoCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "vert_ns.cur"))) GenerateResizeCur(p, fill, rim, 0);
            if (!IsValidCurFile(p = Path.Combine(packDir, "horz_we.cur"))) GenerateResizeCur(p, fill, rim, 90);
            if (!IsValidCurFile(p = Path.Combine(packDir, "diag1_nwse.cur"))) GenerateResizeCur(p, fill, rim, -45);
            if (!IsValidCurFile(p = Path.Combine(packDir, "diag2_nesw.cur"))) GenerateResizeCur(p, fill, rim, 45);
            if (!IsValidCurFile(p = Path.Combine(packDir, "move_all.cur"))) GenerateMoveCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "alt_uparrow.cur"))) GenerateUpArrowCur(p, fill, rim);
            if (!IsValidCurFile(p = Path.Combine(packDir, "handwriting_pen.cur"))) GeneratePenCur(p, fill, rim);
        }

        private static void GenerateArrowCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] pts = new PointF[]
                {
                    new PointF(3f, 2f),
                    new PointF(3f, 25f),
                    new PointF(9.5f, 19.2f),
                    new PointF(14.5f, 28.5f),
                    new PointF(18.2f, 26.7f),
                    new PointF(13.2f, 17.5f),
                    new PointF(21.5f, 17.5f)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.8f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.FillPolygon(br, pts);
                    g.DrawPolygon(pen, pts);
                }
                SaveBitmapAsCur(bmp, 3, 2, path);
            }
        }

        private static void GenerateHandCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                // Crisp pointing hand cursor (index finger at hotspot 11,2)
                PointF[] hand = new PointF[]
                {
                    new PointF(11f, 2f), new PointF(13.5f, 2f), new PointF(14f, 11f),
                    new PointF(16.5f, 9.5f), new PointF(18.5f, 11f), new PointF(18.5f, 12.5f),
                    new PointF(20.5f, 11f), new PointF(22.5f, 12.5f), new PointF(22.5f, 14f),
                    new PointF(24.5f, 13f), new PointF(26f, 15f), new PointF(25.5f, 22f),
                    new PointF(22f, 27.5f), new PointF(12f, 27.5f), new PointF(7f, 21f),
                    new PointF(5.5f, 16f), new PointF(8f, 14.5f), new PointF(10.5f, 17f),
                    new PointF(10.5f, 3.5f)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.6f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.FillPolygon(br, hand);
                    g.DrawPolygon(pen, hand);
                }
                SaveBitmapAsCur(bmp, 11, 2, path);
            }
        }

        private static void GenerateWaitCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var penBg = new Pen(Color.FromArgb(70, rim), 3.2f))
                using (var penArc = new Pen(fill, 3.4f))
                {
                    penArc.StartCap = LineCap.Round;
                    penArc.EndCap = LineCap.Round;
                    g.DrawEllipse(penBg, 6, 6, 20, 20);
                    g.DrawArc(penArc, 6, 6, 20, 20, -90, 230);
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void GenerateAppStartingCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] pts = new PointF[]
                {
                    new PointF(2f, 2f), new PointF(2f, 20f), new PointF(7f, 15.5f),
                    new PointF(10.5f, 22.5f), new PointF(13.2f, 21.2f), new PointF(9.6f, 14.2f), new PointF(15.5f, 14.2f)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.5f))
                using (var penArc = new Pen(fill, 2.6f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.FillPolygon(br, pts);
                    g.DrawPolygon(pen, pts);
                    g.DrawEllipse(pen, 17, 17, 12, 12);
                    g.DrawArc(penArc, 17, 17, 12, 12, -90, 220);
                }
                SaveBitmapAsCur(bmp, 2, 2, path);
            }
        }

        private static void GenerateHelpCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] pts = new PointF[]
                {
                    new PointF(2f, 2f), new PointF(2f, 20f), new PointF(7f, 15.5f),
                    new PointF(10.5f, 22.5f), new PointF(13.2f, 21.2f), new PointF(9.6f, 14.2f), new PointF(15.5f, 14.2f)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.5f))
                using (var fnt = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (var brQ = new SolidBrush(rim))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.FillPolygon(br, pts);
                    g.DrawPolygon(pen, pts);
                    g.DrawString("?", fnt, brQ, 17f, 12f);
                }
                SaveBitmapAsCur(bmp, 2, 2, path);
            }
        }

        private static void GenerateCrossCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var penOut = new Pen(rim, 3.6f))
                using (var penIn = new Pen(fill, 1.8f))
                {
                    g.DrawLine(penOut, 16, 4, 16, 28);
                    g.DrawLine(penOut, 4, 16, 28, 16);
                    g.DrawLine(penIn, 16, 4, 16, 28);
                    g.DrawLine(penIn, 4, 16, 28, 16);
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void GenerateNoCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var penOut = new Pen(rim, 4.2f))
                using (var penIn = new Pen(Color.FromArgb(245, 244, 63, 94), 2.4f))
                {
                    g.DrawEllipse(penOut, 6, 6, 20, 20);
                    g.DrawLine(penOut, 9, 9, 23, 23);
                    g.DrawEllipse(penIn, 6, 6, 20, 20);
                    g.DrawLine(penIn, 9, 9, 23, 23);
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void GenerateResizeCur(string path, Color fill, Color rim, float angleDeg)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.TranslateTransform(16f, 16f);
                g.RotateTransform(angleDeg);
                PointF[] arr = new PointF[]
                {
                    new PointF(0, -12), new PointF(5, -6), new PointF(2, -6),
                    new PointF(2, 6), new PointF(5, 6), new PointF(0, 12),
                    new PointF(-5, 6), new PointF(-2, 6), new PointF(-2, -6), new PointF(-5, -6)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.4f))
                {
                    g.FillPolygon(br, arr);
                    g.DrawPolygon(pen, arr);
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void GenerateMoveCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] tip = new PointF[] { new PointF(0, -12), new PointF(4.5f, -6.5f), new PointF(1.6f, -6.5f), new PointF(1.6f, -1.6f), new PointF(-1.6f, -1.6f), new PointF(-1.6f, -6.5f), new PointF(-4.5f, -6.5f) };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.4f))
                {
                    for (int a = 0; a < 360; a += 90)
                    {
                        var st = g.Save();
                        g.TranslateTransform(16f, 16f);
                        g.RotateTransform(a);
                        g.FillPolygon(br, tip);
                        g.DrawPolygon(pen, tip);
                        g.Restore(st);
                    }
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void GenerateUpArrowCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] arr = new PointF[]
                {
                    new PointF(16, 3), new PointF(23, 13), new PointF(18.5f, 13),
                    new PointF(18.5f, 27), new PointF(13.5f, 27), new PointF(13.5f, 13), new PointF(9, 13)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.5f))
                {
                    g.FillPolygon(br, arr);
                    g.DrawPolygon(pen, arr);
                }
                SaveBitmapAsCur(bmp, 16, 3, path);
            }
        }

        private static void GeneratePenCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                PointF[] penPts = new PointF[]
                {
                    new PointF(5, 27), new PointF(9, 18), new PointF(23, 4),
                    new PointF(27, 8), new PointF(13, 22)
                };
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(rim, 1.5f))
                {
                    g.FillPolygon(br, penPts);
                    g.DrawPolygon(pen, penPts);
                }
                SaveBitmapAsCur(bmp, 5, 27, path);
            }
        }

        private static void GenerateIBeamCur(string path, Color fill, Color rim)
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var penOut = new Pen(rim, 4f))
                using (var penIn = new Pen(fill, 2f))
                {
                    g.DrawLine(penOut, 16, 5, 16, 27);
                    g.DrawLine(penOut, 11, 5, 21, 5);
                    g.DrawLine(penOut, 11, 27, 21, 27);
                    g.DrawLine(penIn, 16, 5, 16, 27);
                    g.DrawLine(penIn, 11, 5, 21, 5);
                    g.DrawLine(penIn, 11, 27, 21, 27);
                }
                SaveBitmapAsCur(bmp, 16, 16, path);
            }
        }

        private static void SaveBitmapAsCur(Bitmap bmp, ushort hotX, ushort hotY, string outPath)
        {
            using (var msPng = new MemoryStream())
            {
                bmp.Save(msPng, ImageFormat.Png);
                int pngLen = (int)msPng.Length;
                byte[] pngBuf = msPng.GetBuffer();
                using (var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
                using (var bw = new BinaryWriter(fs))
                {
                    // ICONDIR header (type = 2 for CUR)
                    bw.Write((ushort)0);
                    bw.Write((ushort)2);
                    bw.Write((ushort)1);
                    // ICONDIRENTRY
                    bw.Write((byte)(bmp.Width >= 256 ? 0 : bmp.Width));
                    bw.Write((byte)(bmp.Height >= 256 ? 0 : bmp.Height));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write(hotX);
                    bw.Write(hotY);
                    bw.Write((uint)pngLen);
                    bw.Write((uint)22); // offset = 6 + 16
                    bw.Write(pngBuf, 0, pngLen);
                }
            }
        }
    }
}
