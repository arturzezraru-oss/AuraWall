using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AuraWall
{
    public class WorkshopQuality
    {
        public string Label { get; set; }
        public string Url { get; set; }
        public string MediaType { get; set; }
    }

    public class WorkshopItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Source { get; set; }
        public string MediaType { get; set; } // "video" | "image"
        public string ThumbUrl { get; set; }
        public string PreviewUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string FallbackUrl { get; set; }
        public string Resolution { get; set; }
        public List<WorkshopQuality> Qualities { get; set; }
    }

    public static class WorkshopService
    {
        private const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

        static WorkshopService()
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls; } catch { }
        }

        public static Task<List<WorkshopItem>> SearchAllAsync(string query, string sourceFilter, int page, string minQuality)
        {
            return Task.Run(delegate
            {
                string q = (query ?? "").Trim();
                string sf = (sourceFilter ?? "all").Trim().ToLowerInvariant();
                string mq = (minQuality ?? "all").Trim().ToLowerInvariant();
                if (page < 1) page = 1;

                List<Task<List<WorkshopItem>>> tasks = new List<Task<List<WorkshopItem>>>();
                bool isAll = (sf == "all");
                bool isLive = (sf == "live");
                bool isStatic = (sf == "static");

                bool allowDH = (sf == "desktophut") || ((isAll || isLive) && (mq != "ultrawide" || isLive));
                bool allowMB = (sf == "motionbgs")  || ((isAll || isLive) && (mq == "all" || mq == "4k" || mq == "720p" || mq == "eco" || (isLive && mq == "ultrawide")));
                bool allowCV = (sf == "coverr")     || ((isAll || isLive) && (mq == "all" || mq == "1080p" || mq == "eco"));
                bool allowMK = (sf == "mixkit")     || ((isAll || isLive) && (mq == "all" || mq == "720p" || mq == "eco"));
                bool allowWH = (sf == "wallhaven")  || ((isAll || isStatic) && (mq != "eco" || isStatic));
                bool allowWC = (sf == "wallpaperscraft") || ((isAll || isStatic) && mq != "ultrawide" && (mq != "eco" || isStatic));

                if (allowDH) tasks.Add(Task.Run(delegate { return FetchDesktopHut(q, page, mq); }));
                if (allowMB) tasks.Add(Task.Run(delegate { return FetchMotionBgs(q, page, mq); }));
                if (allowCV) tasks.Add(Task.Run(delegate { return FetchCoverr(q, mq); }));
                if (allowMK) tasks.Add(Task.Run(delegate { return FetchMixkit(q, mq); }));
                if (allowWH) tasks.Add(Task.Run(delegate { return FetchWallhaven(q, page, mq); }));
                if (allowWC) tasks.Add(Task.Run(delegate { return FetchWallpapersCraft(q, page, mq); }));

                try { Task.WaitAll(tasks.ToArray(), 9500); } catch { }

                List<List<WorkshopItem>> buckets = new List<List<WorkshopItem>>();
                foreach (Task<List<WorkshopItem>> t in tasks)
                {
                    if (t.IsCompleted && !t.IsFaulted && t.Result != null && t.Result.Count > 0)
                    {
                        buckets.Add(t.Result);
                    }
                }

                // Interleave across sources so "All Sites" shows a balanced mix of live MP4 + 4K wallpapers
                List<WorkshopItem> merged = new List<WorkshopItem>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int maxLen = buckets.Count > 0 ? buckets.Max(b => b.Count) : 0;
                for (int i = 0; i < maxLen; i++)
                {
                    foreach (List<WorkshopItem> b in buckets)
                    {
                        if (i < b.Count && !string.IsNullOrEmpty(b[i].DownloadUrl) && seen.Add(b[i].DownloadUrl))
                        {
                            merged.Add(b[i]);
                        }
                    }
                }
                return merged;
            });
        }

        private static string HttpGet(string url, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = UA;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
            catch { return ""; }
        }

        private static string CleanTitle(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return "Live Wallpaper";
            string s = Regex.Replace(slug, @"^[A-Za-z0-9]{8,12}-", "");
            s = Regex.Replace(s, @"-?(live-wallpaper|wallpaper|preview|free|hd|4k)$", "", RegexOptions.IgnoreCase);
            s = s.Replace("-", " ").Replace("_", " ").Trim();
            if (s.Length == 0) return "Live Wallpaper";
            return char.ToUpper(s[0]) + (s.Length > 1 ? s.Substring(1) : "");
        }

        private static List<WorkshopItem> FetchDesktopHut(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string url = string.IsNullOrEmpty(query)
                ? ("https://www.desktophut.com/?page=" + page)
                : ("https://www.desktophut.com/search?q=" + Uri.EscapeDataString(query) + "&page=" + page);
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool preferLite = (minQuality == "720p" || minQuality == "eco");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(html, @"https://www\.desktophut\.com/previews/([A-Za-z0-9_-]+)-preview\.mp4");
            foreach (Match m in matches)
            {
                string prev = m.Value;
                if (!seen.Add(prev)) continue;
                string slug = m.Groups[1].Value;
                string fullMp4 = "https://www.desktophut.com/files/" + slug + ".mp4";
                List<WorkshopQuality> quals = preferLite
                    ? new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "Lite (Eco MP4)", Url = prev, MediaType = "video" },
                        new WorkshopQuality { Label = "Full HD (MP4)", Url = fullMp4, MediaType = "video" }
                    }
                    : new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "Full HD (MP4)", Url = fullMp4, MediaType = "video" },
                        new WorkshopQuality { Label = "Lite (Eco MP4)", Url = prev, MediaType = "video" }
                    };
                list.Add(new WorkshopItem
                {
                    Id = "dh_" + slug.GetHashCode().ToString("x"),
                    Title = CleanTitle(slug),
                    Source = "DesktopHut",
                    MediaType = "video",
                    ThumbUrl = "",
                    PreviewUrl = prev,
                    DownloadUrl = preferLite ? prev : fullMp4,
                    FallbackUrl = prev,
                    Resolution = preferLite ? "Lite MP4" : "Full HD MP4",
                    Qualities = quals
                });
                if (list.Count >= 14) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchMotionBgs(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string url = string.IsNullOrEmpty(query)
                ? (page > 1 ? "https://motionbgs.com/page/" + page : "https://motionbgs.com/")
                : ("https://motionbgs.com/?s=" + Uri.EscapeDataString(query));
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool prefer4k = (minQuality == "4k");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(html, @"/media/(\d+)/([a-z0-9-]+)\.(\d+x\d+)\.jpg");
            foreach (Match m in matches)
            {
                string num = m.Groups[1].Value;
                string slug = m.Groups[2].Value;
                string res = m.Groups[3].Value;
                if (prefer4k && !res.StartsWith("3840")) continue;
                string key = num + "/" + slug;
                if (!seen.Add(key)) continue;

                string thumb = "https://motionbgs.com/i/c/546x308/media/" + num + "/" + slug + "." + res + ".jpg";
                string mp4 = "https://motionbgs.com/media/" + num + "/" + slug + ".960x540.mp4";
                string fullImg = "https://motionbgs.com/media/" + num + "/" + slug + "." + res + ".jpg";
                List<WorkshopQuality> quals = prefer4k
                    ? new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "4K (" + res + ")", Url = fullImg, MediaType = "image" },
                        new WorkshopQuality { Label = "Live MP4 (540p)", Url = mp4, MediaType = "video" }
                    }
                    : new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "Live MP4 (540p)", Url = mp4, MediaType = "video" },
                        new WorkshopQuality { Label = "Static " + res, Url = fullImg, MediaType = "image" }
                    };
                list.Add(new WorkshopItem
                {
                    Id = "mb_" + num,
                    Title = CleanTitle(slug),
                    Source = "MotionBGs",
                    MediaType = prefer4k ? "image" : "video",
                    ThumbUrl = thumb,
                    PreviewUrl = mp4,
                    DownloadUrl = prefer4k ? fullImg : mp4,
                    FallbackUrl = fullImg,
                    Resolution = prefer4k ? "4K" : "540p MP4",
                    Qualities = quals
                });
                if (list.Count >= 14) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchCoverr(string query, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string q = string.IsNullOrEmpty(query) ? "space" : query;
            string url = "https://coverr.co/s?q=" + Uri.EscapeDataString(q);
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool preferEco = (minQuality == "eco");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(html, @"https://cdn\.coverr\.co/videos/([A-Za-z0-9_-]+)/360p\.mp4");
            foreach (Match m in matches)
            {
                string vidId = m.Groups[1].Value;
                if (!seen.Add(vidId)) continue;
                string mp41080 = "https://cdn.coverr.co/videos/" + vidId + "/1080p.mp4";
                string mp4360 = m.Value;
                List<WorkshopQuality> quals = preferEco
                    ? new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "360p Eco (MP4)", Url = mp4360, MediaType = "video" },
                        new WorkshopQuality { Label = "1080p Full HD", Url = mp41080, MediaType = "video" }
                    }
                    : new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "1080p Full HD", Url = mp41080, MediaType = "video" },
                        new WorkshopQuality { Label = "360p Eco (MP4)", Url = mp4360, MediaType = "video" }
                    };
                list.Add(new WorkshopItem
                {
                    Id = "cv_" + vidId.GetHashCode().ToString("x"),
                    Title = CleanTitle(vidId),
                    Source = "Coverr",
                    MediaType = "video",
                    ThumbUrl = "",
                    PreviewUrl = mp4360,
                    DownloadUrl = preferEco ? mp4360 : mp41080,
                    FallbackUrl = mp4360,
                    Resolution = preferEco ? "360p MP4" : "1080p MP4",
                    Qualities = quals
                });
                if (list.Count >= 12) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchWallpapersCraft(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string resTag = minQuality == "4k" ? "3840x2160" : (minQuality == "2k" ? "2560x1440" : (minQuality == "720p" ? "1280x720" : "1920x1080"));
            string url = string.IsNullOrEmpty(query)
                ? ("https://wallpaperscraft.com/all/" + resTag + "/page" + page)
                : ("https://wallpaperscraft.com/search/?query=" + Uri.EscapeDataString(query) + "&page=" + page);
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(html, @"https://images\.wallpaperscraft\.com/image/single/([a-z0-9_]+)_300x168\.jpg");
            foreach (Match m in matches)
            {
                string slug = m.Groups[1].Value;
                if (!seen.Add(slug)) continue;
                string baseUrl = "https://images.wallpaperscraft.com/image/single/" + slug;
                string url1080 = baseUrl + "_1920x1080.jpg";
                string url2k = baseUrl + "_2560x1440.jpg";
                string url4k = baseUrl + "_3840x2160.jpg";
                string url720 = baseUrl + "_1280x720.jpg";
                string primary = minQuality == "4k" ? url4k : (minQuality == "2k" ? url2k : (minQuality == "720p" ? url720 : url1080));
                list.Add(new WorkshopItem
                {
                    Id = "wc_" + slug.GetHashCode().ToString("x"),
                    Title = CleanTitle(Regex.Replace(slug, @"_\d+$", "")),
                    Source = "WallpapersCraft",
                    MediaType = "image",
                    ThumbUrl = m.Value,
                    PreviewUrl = "",
                    DownloadUrl = primary,
                    FallbackUrl = url1080,
                    Resolution = resTag.Replace("x", "×"),
                    Qualities = new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "Full HD (1920×1080)", Url = url1080, MediaType = "image" },
                        new WorkshopQuality { Label = "2K (2560×1440)", Url = url2k, MediaType = "image" },
                        new WorkshopQuality { Label = "4K (3840×2160)", Url = url4k, MediaType = "image" },
                        new WorkshopQuality { Label = "HD (1280×720)", Url = url720, MediaType = "image" }
                    }
                });
                if (list.Count >= 12) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchMixkit(string query, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string slug = string.IsNullOrEmpty(query) ? "space" : Regex.Replace(query.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(slug)) slug = "space";
            string url = "https://mixkit.co/free-stock-video/" + Uri.EscapeDataString(slug) + "/";
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool preferEco = (minQuality == "eco");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(html, @"https://assets\.mixkit\.co/videos/(\d+)/\1-720\.mp4");
            foreach (Match m in matches)
            {
                string id = m.Groups[1].Value;
                if (!seen.Add(id)) continue;
                string mp4 = m.Value;
                string mp4Low = "https://assets.mixkit.co/videos/" + id + "/" + id + "-360.mp4";
                string thumb = "https://assets.mixkit.co/videos/" + id + "/" + id + "-thumb-720-0.jpg";
                List<WorkshopQuality> quals = preferEco
                    ? new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "360p Eco (MP4)", Url = mp4Low, MediaType = "video" },
                        new WorkshopQuality { Label = "720p HD (MP4)", Url = mp4, MediaType = "video" }
                    }
                    : new List<WorkshopQuality>
                    {
                        new WorkshopQuality { Label = "720p HD (MP4)", Url = mp4, MediaType = "video" },
                        new WorkshopQuality { Label = "360p Eco (MP4)", Url = mp4Low, MediaType = "video" }
                    };
                list.Add(new WorkshopItem
                {
                    Id = "mk_" + id,
                    Title = char.ToUpper(slug[0]) + slug.Substring(1).Replace("-", " ") + " Loop #" + id,
                    Source = "Mixkit",
                    MediaType = "video",
                    ThumbUrl = thumb,
                    PreviewUrl = mp4,
                    DownloadUrl = preferEco ? mp4Low : mp4,
                    FallbackUrl = mp4Low,
                    Resolution = preferEco ? "360p MP4" : "720p MP4",
                    Qualities = quals
                });
                if (list.Count >= 12) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchWallhaven(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string atLeast = minQuality == "4k" ? "3840x2160"
                : (minQuality == "ultrawide" ? "3440x1440"
                : (minQuality == "2k" ? "2560x1440"
                : (minQuality == "720p" || minQuality == "eco" ? "1280x720" : "1920x1080")));
            string extraRatio = minQuality == "ultrawide" ? "&ratios=21x9" : "";
            string url = string.IsNullOrEmpty(query)
                ? ("https://wallhaven.cc/api/v1/search?sorting=toplist&topRange=1M&purity=100&atleast=" + atLeast + extraRatio + "&page=" + page)
                : ("https://wallhaven.cc/api/v1/search?q=" + Uri.EscapeDataString(query) + "&sorting=relevance&purity=100&atleast=" + atLeast + extraRatio + "&page=" + page);
            string raw = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(raw)) return list;

            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(raw);
                if (obj == null || !obj.ContainsKey("data")) return list;
                object[] data = obj["data"] as object[];
                if (data == null) return list;

                foreach (object row in data)
                {
                    Dictionary<string, object> d = row as Dictionary<string, object>;
                    if (d == null || !d.ContainsKey("path")) continue;
                    string id = Convert.ToString(d["id"]);
                    string path = Convert.ToString(d["path"]);
                    string res = d.ContainsKey("resolution") ? Convert.ToString(d["resolution"]) : "4K";
                    string thumb = path;
                    if (d.ContainsKey("thumbs"))
                    {
                        Dictionary<string, object> th = d["thumbs"] as Dictionary<string, object>;
                        if (th != null && th.ContainsKey("large")) thumb = Convert.ToString(th["large"]);
                        else if (th != null && th.ContainsKey("small")) thumb = Convert.ToString(th["small"]);
                    }
                    string cat = d.ContainsKey("category") ? Convert.ToString(d["category"]) : "4K";
                    list.Add(new WorkshopItem
                    {
                        Id = "wh_" + id,
                        Title = (string.IsNullOrEmpty(query) ? (char.ToUpper(cat[0]) + cat.Substring(1)) : (char.ToUpper(query[0]) + query.Substring(1))) + " #" + id.ToUpperInvariant(),
                        Source = "Wallhaven",
                        MediaType = "image",
                        ThumbUrl = thumb,
                        PreviewUrl = "",
                        DownloadUrl = path,
                        FallbackUrl = thumb,
                        Resolution = res,
                        Qualities = new List<WorkshopQuality>
                        {
                            new WorkshopQuality { Label = "Original (" + res + ")", Url = path, MediaType = "image" },
                            new WorkshopQuality { Label = "Lite (Fast)", Url = thumb, MediaType = "image" }
                        }
                    });
                    if (list.Count >= 14) break;
                }
            }
            catch { }
            return list;
        }

        public static Task<string> DownloadFileAsync(string primaryUrl, string fallbackUrl, string suggestedTitle, string mediaType, Action<int> onProgress)
        {
            return Task.Run(delegate
            {
                string safe = Regex.Replace(suggestedTitle ?? "wallpaper", @"[^a-zA-Z0-9а-яА-ЯёЁіїєґІЇЄҐ_\- ]+", "").Trim();
                if (safe.Length > 48) safe = safe.Substring(0, 48).Trim();
                if (string.IsNullOrEmpty(safe)) safe = "wallpaper";

                string ext = (mediaType == "video") ? ".mp4" : ".jpg";
                try
                {
                    string pathExt = Path.GetExtension(new Uri(primaryUrl).AbsolutePath);
                    if (!string.IsNullOrEmpty(pathExt) && pathExt.Length <= 5) ext = pathExt;
                }
                catch { }

                string dest = Path.Combine(ConfigStore.DownloadsDir, safe + "_" + DateTime.UtcNow.ToString("HHmmss") + ext);
                string[] urls = new string[] { primaryUrl, fallbackUrl };

                Exception lastEx = null;
                foreach (string u in urls)
                {
                    if (string.IsNullOrWhiteSpace(u)) continue;
                    try
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(u);
                        req.UserAgent = UA;
                        req.Timeout = 15000;
                        req.ReadWriteTimeout = 20000;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (Stream src = resp.GetResponseStream())
                        using (FileStream fs = File.Create(dest))
                        {
                            long total = resp.ContentLength;
                            byte[] buf = new byte[32768];
                            long copied = 0;
                            int read;
                            int lastPct = -1;
                            while ((read = src.Read(buf, 0, buf.Length)) > 0)
                            {
                                fs.Write(buf, 0, read);
                                copied += read;
                                if (total > 0 && onProgress != null)
                                {
                                    int pct = (int)Math.Min(99, (copied * 100L) / total);
                                    if (pct != lastPct && (pct - lastPct >= 4 || pct >= 98))
                                    {
                                        lastPct = pct;
                                        onProgress(pct);
                                    }
                                }
                            }
                        }
                        if (File.Exists(dest) && new FileInfo(dest).Length > 10000)
                        {
                            if (onProgress != null) onProgress(100);
                            return dest;
                        }
                    }
                    catch (Exception ex)
                    {
                        lastEx = ex;
                        try { if (File.Exists(dest)) File.Delete(dest); } catch { }
                    }
                }
                throw lastEx ?? new Exception("Download failed");
            });
        }
    }
}
