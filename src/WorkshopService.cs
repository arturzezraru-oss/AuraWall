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

        private class CacheEntry
        {
            public DateTime ExpiresUtc;
            public List<WorkshopItem> Items;
        }

        private static readonly object _cacheLock = new object();
        private static readonly Dictionary<string, CacheEntry> _searchCache = new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);

        private static readonly Regex RxDesktopHut = new Regex(@"https://www\.desktophut\.com/previews/([A-Za-z0-9_-]+)-preview\.mp4", RegexOptions.Compiled);
        private static readonly Regex RxMotionBgs = new Regex(@"/media/(\d+)/([a-z0-9-]+)\.(\d+x\d+)\.jpg", RegexOptions.Compiled);
        private static readonly Regex RxCoverr = new Regex(@"https://cdn\.coverr\.co/videos/([A-Za-z0-9_-]+)/360p\.mp4", RegexOptions.Compiled);
        private static readonly Regex RxWallpapersCraft = new Regex(@"https://images\.wallpaperscraft\.com/image/single/([a-z0-9_]+)_300x168\.jpg", RegexOptions.Compiled);
        private static readonly Regex RxMixkit = new Regex(@"https://assets\.mixkit\.co/videos/(\d+)/\1-720\.mp4", RegexOptions.Compiled);

        static WorkshopService()
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                ServicePointManager.DefaultConnectionLimit = 24;
                ServicePointManager.Expect100Continue = false;
            }
            catch { }
        }

        public static Task<List<WorkshopItem>> SearchAllAsync(string query, string sourceFilter, int page, string minQuality)
        {
            return Task.Run(delegate
            {
                string q = (query ?? "").Trim();
                string sf = (sourceFilter ?? "all").Trim().ToLowerInvariant();
                string mq = (minQuality ?? "all").Trim().ToLowerInvariant();
                if (page < 1) page = 1;

                string cacheKey = sf + "|" + mq + "|" + page + "|" + q.ToLowerInvariant();
                lock (_cacheLock)
                {
                    CacheEntry hit;
                    if (_searchCache.TryGetValue(cacheKey, out hit) && hit.ExpiresUtc > DateTime.UtcNow)
                    {
                        return new List<WorkshopItem>(hit.Items);
                    }
                }

                List<Task<List<WorkshopItem>>> tasks = new List<Task<List<WorkshopItem>>>();
                bool isAll = (sf == "all");
                bool isLive = (sf == "live");
                bool isStatic = (sf == "static");

                bool allowDH = (sf == "desktophut") || ((isAll || isLive) && (mq == "all" || mq == "1080p" || mq == "720p" || mq == "eco"));
                bool allowMB = (sf == "motionbgs")  || ((isAll || isLive) && (mq == "all" || mq == "4k" || mq == "2k" || mq == "1080p" || mq == "eco" || (isLive && mq == "ultrawide")));
                bool allowCV = (sf == "coverr")     || ((isAll || isLive) && (mq == "all" || mq == "1080p" || mq == "eco"));
                bool allowMK = (sf == "mixkit")     || ((isAll || isLive) && (mq == "all" || mq == "720p" || mq == "eco"));
                bool allowWH = (sf == "wallhaven")  || ((isAll || isStatic));
                bool allowWC = (sf == "wallpaperscraft") || ((isAll || isStatic) && mq != "ultrawide");

                if (allowDH) tasks.Add(Task.Run(delegate { return FetchDesktopHut(q, page, mq); }));
                if (allowMB) tasks.Add(Task.Run(delegate { return FetchMotionBgs(q, page, mq); }));
                if (allowCV) tasks.Add(Task.Run(delegate { return FetchCoverr(q, page, mq); }));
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
                if (merged.Count > 0)
                {
                    lock (_cacheLock)
                    {
                        if (_searchCache.Count >= 60) _searchCache.Clear();
                        _searchCache[cacheKey] = new CacheEntry { ExpiresUtc = DateTime.UtcNow.AddMinutes(5), Items = merged };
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

        private static string MapDesktopHutCategory(string query)
        {
            string q = (query ?? "").Trim().ToLowerInvariant();
            if (q == "cars" || q == "car" || q == "vehicles" || q == "jdm") return "cars-motorcycles-live-wallpapers";
            if (q == "anime") return "anime-live-wallpapers";
            if (q == "cyberpunk" || q == "tech") return "tech-live-wallpapers";
            if (q == "space" || q == "sci-fi" || q == "scifi" || q == "fantasy") return "sci-fi-fantasy-live-wallpapers";
            if (q == "dark" || q == "black") return "black-live-wallpapers";
            if (q == "nature") return "nature-live-wallpapers";
            if (q == "rain" || q == "landscape") return "landscape-live-wallpapers";
            if (q == "neon" || q == "rgb") return "rgb-live-wallpapers";
            if (q == "games" || q == "gaming") return "games-live-wallpapers";
            if (q == "abstract") return "abstract-live-wallpapers";
            if (q == "lofi" || q == "lo-fi") return "Lofi";
            if (q == "pixel" || q == "pixel art" || q == "pixel-art") return "pixel-art-live-wallpapers";
            return null;
        }

        private static List<WorkshopItem> FetchDesktopHut(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string cat = MapDesktopHutCategory(query);
            string url;
            if (string.IsNullOrEmpty(query))
            {
                url = "https://www.desktophut.com/?page=" + page;
            }
            else if (cat != null)
            {
                url = "https://www.desktophut.com/category/" + cat + "?page=" + page;
            }
            else
            {
                string slugQ = Regex.Replace(query.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
                url = "https://www.desktophut.com/tags/" + Uri.EscapeDataString(slugQ) + "?page=" + page;
            }
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool preferLite = (minQuality == "720p" || minQuality == "eco");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = RxDesktopHut.Matches(html);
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
                if (list.Count >= 24) break;
            }
            return list;
        }

        private static string MapMotionBgsTag(string query)
        {
            string q = (query ?? "").Trim().ToLowerInvariant();
            if (q == "cars" || q == "car" || q == "vehicles") return "car";
            if (q == "gaming") return "games";
            if (q == "lo-fi") return "lofi";
            if (q == "pixel art" || q == "pixel-art") return "pixel-art";
            return Regex.Replace(q, @"[^a-z0-9]+", "-").Trim('-');
        }

        private static List<WorkshopItem> FetchMotionBgs(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            bool want4k = (minQuality == "4k" || minQuality == "2k" || minQuality == "ultrawide");
            bool want1080 = (minQuality == "1080p");
            bool wantEco = (minQuality == "eco" || minQuality == "720p");

            string html = "";
            if (string.IsNullOrEmpty(query))
            {
                string basePath = want4k ? "https://motionbgs.com/4k/" : "https://motionbgs.com/";
                string url = page > 1 ? (basePath + page) : basePath;
                html = HttpGet(url, 7500);
            }
            else
            {
                string tag = MapMotionBgsTag(query);
                if (!string.IsNullOrEmpty(tag))
                {
                    string url = page > 1
                        ? ("https://motionbgs.com/tag:" + Uri.EscapeDataString(tag) + "/" + page)
                        : ("https://motionbgs.com/tag:" + Uri.EscapeDataString(tag) + "/");
                    html = HttpGet(url, 7500);
                    if (string.IsNullOrEmpty(html) && tag.EndsWith("s") && tag.Length > 3)
                    {
                        string sing = tag.Substring(0, tag.Length - 1);
                        string url2 = page > 1
                            ? ("https://motionbgs.com/tag:" + Uri.EscapeDataString(sing) + "/" + page)
                            : ("https://motionbgs.com/tag:" + Uri.EscapeDataString(sing) + "/");
                        html = HttpGet(url2, 7500);
                    }
                }
            }
            if (string.IsNullOrEmpty(html)) return list;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = RxMotionBgs.Matches(html);
            foreach (Match m in matches)
            {
                string num = m.Groups[1].Value;
                string slug = m.Groups[2].Value;
                string res = m.Groups[3].Value;
                bool has4k = res.StartsWith("3840");
                if (want4k && !has4k) continue;
                string key = num + "/" + slug;
                if (!seen.Add(key)) continue;

                string thumb = "https://motionbgs.com/i/c/546x308/media/" + num + "/" + slug + "." + res + ".jpg";
                string mp4_540 = "https://motionbgs.com/media/" + num + "/" + slug + ".960x540.mp4";
                string mp4_1080 = "https://motionbgs.com/media/" + num + "/" + slug + ".1920x1080.mp4";
                string mp4_4k = "https://motionbgs.com/media/" + num + "/" + slug + ".3840x2160.mp4";

                List<WorkshopQuality> quals = new List<WorkshopQuality>();
                if (wantEco)
                {
                    quals.Add(new WorkshopQuality { Label = "540p Eco (MP4)", Url = mp4_540, MediaType = "video" });
                    quals.Add(new WorkshopQuality { Label = "1080p Full HD (MP4)", Url = mp4_1080, MediaType = "video" });
                    if (has4k) quals.Add(new WorkshopQuality { Label = "4K Live (MP4)", Url = mp4_4k, MediaType = "video" });
                }
                else if (want1080)
                {
                    quals.Add(new WorkshopQuality { Label = "1080p Full HD (MP4)", Url = mp4_1080, MediaType = "video" });
                    if (has4k) quals.Add(new WorkshopQuality { Label = "4K Live (MP4)", Url = mp4_4k, MediaType = "video" });
                    quals.Add(new WorkshopQuality { Label = "540p Eco (MP4)", Url = mp4_540, MediaType = "video" });
                }
                else
                {
                    if (has4k) quals.Add(new WorkshopQuality { Label = "4K Live (MP4)", Url = mp4_4k, MediaType = "video" });
                    quals.Add(new WorkshopQuality { Label = "1080p Full HD (MP4)", Url = mp4_1080, MediaType = "video" });
                    quals.Add(new WorkshopQuality { Label = "540p Eco (MP4)", Url = mp4_540, MediaType = "video" });
                }

                string primaryUrl = quals[0].Url;
                string fallbackUrl = (primaryUrl == mp4_540) ? mp4_1080 : (primaryUrl == mp4_4k ? mp4_1080 : mp4_540);
                string badge = wantEco ? "540p MP4" : (want1080 ? "1080p MP4" : (has4k ? "4K MP4" : "1080p MP4"));

                list.Add(new WorkshopItem
                {
                    Id = "mb_" + num,
                    Title = CleanTitle(slug),
                    Source = "MotionBGs",
                    MediaType = "video",
                    ThumbUrl = thumb,
                    PreviewUrl = mp4_540,
                    DownloadUrl = primaryUrl,
                    FallbackUrl = fallbackUrl,
                    Resolution = badge,
                    Qualities = quals
                });
                if (list.Count >= 24) break;
            }
            return list;
        }

        private static List<WorkshopItem> FetchCoverr(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string q = string.IsNullOrEmpty(query) ? "space" : query;
            string url = "https://coverr.co/s?q=" + Uri.EscapeDataString(q);
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            bool preferEco = (minQuality == "eco");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> allIds = new List<string>();
            MatchCollection matches = RxCoverr.Matches(html);
            foreach (Match m in matches)
            {
                string vidId = m.Groups[1].Value;
                if (seen.Add(vidId)) allIds.Add(vidId);
            }

            int skip = (page - 1) * 20;
            for (int i = skip; i < allIds.Count && list.Count < 20; i++)
            {
                string vidId = allIds[i];
                string mp41080 = "https://cdn.coverr.co/videos/" + vidId + "/1080p.mp4";
                string mp4360 = "https://cdn.coverr.co/videos/" + vidId + "/360p.mp4";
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
            }
            return list;
        }

        private static List<WorkshopItem> FetchWallpapersCraft(string query, int page, string minQuality)
        {
            List<WorkshopItem> list = new List<WorkshopItem>();
            string resTag = minQuality == "4k" ? "3840x2160" : (minQuality == "2k" ? "2560x1440" : ((minQuality == "720p" || minQuality == "eco") ? "1280x720" : "1920x1080"));
            string url = string.IsNullOrEmpty(query)
                ? ("https://wallpaperscraft.com/all/" + resTag + "/page" + page)
                : ("https://wallpaperscraft.com/search/?query=" + Uri.EscapeDataString(query) + "&page=" + page);
            string html = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(html)) return list;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = RxWallpapersCraft.Matches(html);
            foreach (Match m in matches)
            {
                string slug = m.Groups[1].Value;
                if (!seen.Add(slug)) continue;
                string baseUrl = "https://images.wallpaperscraft.com/image/single/" + slug;
                string url1080 = baseUrl + "_1920x1080.jpg";
                string url2k = baseUrl + "_2560x1440.jpg";
                string url4k = baseUrl + "_3840x2160.jpg";
                string url720 = baseUrl + "_1280x720.jpg";

                WorkshopQuality q4k = new WorkshopQuality { Label = "4K (3840×2160)", Url = url4k, MediaType = "image" };
                WorkshopQuality q2k = new WorkshopQuality { Label = "2K (2560×1440)", Url = url2k, MediaType = "image" };
                WorkshopQuality q1080 = new WorkshopQuality { Label = "Full HD (1920×1080)", Url = url1080, MediaType = "image" };
                WorkshopQuality q720 = new WorkshopQuality { Label = "HD (1280×720)", Url = url720, MediaType = "image" };

                List<WorkshopQuality> quals = minQuality == "4k"
                    ? new List<WorkshopQuality> { q4k, q2k, q1080, q720 }
                    : (minQuality == "2k"
                        ? new List<WorkshopQuality> { q2k, q4k, q1080, q720 }
                        : ((minQuality == "720p" || minQuality == "eco")
                            ? new List<WorkshopQuality> { q720, q1080, q2k, q4k }
                            : new List<WorkshopQuality> { q1080, q2k, q4k, q720 }));

                list.Add(new WorkshopItem
                {
                    Id = "wc_" + slug.GetHashCode().ToString("x"),
                    Title = CleanTitle(Regex.Replace(slug, @"_\d+$", "")),
                    Source = "WallpapersCraft",
                    MediaType = "image",
                    ThumbUrl = m.Value,
                    PreviewUrl = "",
                    DownloadUrl = quals[0].Url,
                    FallbackUrl = url1080,
                    Resolution = resTag.Replace("x", "×"),
                    Qualities = quals
                });
                if (list.Count >= 24) break;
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
            MatchCollection matches = RxMixkit.Matches(html);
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
            string resFilter;
            if (minQuality == "4k") resFilter = "atleast=3840x2160";
            else if (minQuality == "ultrawide") resFilter = "atleast=3440x1440&ratios=21x9";
            else if (minQuality == "2k") resFilter = "resolutions=2560x1440,2560x1600";
            else if (minQuality == "1080p") resFilter = "resolutions=1920x1080";
            else if (minQuality == "720p" || minQuality == "eco") resFilter = "resolutions=1280x720,1366x768,1600x900";
            else resFilter = "atleast=1920x1080";

            string url = string.IsNullOrEmpty(query)
                ? ("https://wallhaven.cc/api/v1/search?sorting=toplist&topRange=1M&purity=100&" + resFilter + "&page=" + page)
                : ("https://wallhaven.cc/api/v1/search?q=" + Uri.EscapeDataString(query) + "&sorting=relevance&purity=100&" + resFilter + "&page=" + page);
            string raw = HttpGet(url, 7500);
            if (string.IsNullOrEmpty(raw)) return list;

            bool preferEco = (minQuality == "eco");
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(raw);
                if (obj == null || !obj.ContainsKey("data")) return list;
                System.Collections.IEnumerable data = obj["data"] as System.Collections.IEnumerable;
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
                    List<WorkshopQuality> quals = preferEco
                        ? new List<WorkshopQuality>
                        {
                            new WorkshopQuality { Label = "Lite (Fast)", Url = thumb, MediaType = "image" },
                            new WorkshopQuality { Label = "Original (" + res + ")", Url = path, MediaType = "image" }
                        }
                        : new List<WorkshopQuality>
                        {
                            new WorkshopQuality { Label = "Original (" + res + ")", Url = path, MediaType = "image" },
                            new WorkshopQuality { Label = "Lite (Fast)", Url = thumb, MediaType = "image" }
                        };
                    list.Add(new WorkshopItem
                    {
                        Id = "wh_" + id,
                        Title = (string.IsNullOrEmpty(query) ? (char.ToUpper(cat[0]) + cat.Substring(1)) : (char.ToUpper(query[0]) + query.Substring(1))) + " #" + id.ToUpperInvariant(),
                        Source = "Wallhaven",
                        MediaType = "image",
                        ThumbUrl = thumb,
                        PreviewUrl = "",
                        DownloadUrl = quals[0].Url,
                        FallbackUrl = thumb,
                        Resolution = res.Replace("x", "×"),
                        Qualities = quals
                    });
                    if (list.Count >= 24) break;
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

                string stamp = DateTime.UtcNow.ToString("HHmmss");
                string[] urls = new string[] { primaryUrl, fallbackUrl };

                Exception lastEx = null;
                foreach (string u in urls)
                {
                    if (string.IsNullOrWhiteSpace(u)) continue;
                    string ext = (mediaType == "video") ? ".mp4" : ".jpg";
                    try
                    {
                        string pathExt = Path.GetExtension(new Uri(u).AbsolutePath);
                        if (!string.IsNullOrEmpty(pathExt) && pathExt.Length <= 5) ext = pathExt;
                    }
                    catch { }
                    string dest = Path.Combine(ConfigStore.DownloadsDir, safe + "_" + stamp + ext);
                    try
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(u);
                        req.UserAgent = UA;
                        req.Timeout = 15000;
                        req.ReadWriteTimeout = 25000;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        {
                            string ct = (resp.ContentType ?? "").ToLowerInvariant();
                            if (ct.Contains("text/html")) throw new Exception("Invalid HTML response");
                            if (mediaType == "video" && ct.StartsWith("image/")) throw new Exception("Expected video, got image");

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
