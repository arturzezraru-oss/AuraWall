using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AuraWall
{
    /// <summary>
    /// Format routing graph covering 250+ extensions across 12 domains with BFS shortest-path routing (A -> B -> C).
    /// </summary>
    public static class ConversionGraph
    {
        private class Edge
        {
            public string To;
            public string Engine;
            public Edge(string to, string engine) { To = to; Engine = engine; }
        }

        private static readonly Dictionary<string, string> _extToDomain = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<Edge>> _adj = new Dictionary<string, List<Edge>>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string[]> _domainExtensions = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        static ConversionGraph()
        {
            RegisterDomains();
            BuildGraph();
        }

        private static void RegisterDomains()
        {
            _domainExtensions["image"] = new string[] {
                "png","jpg","jpeg","webp","bmp","gif","tif","tiff","ico","avif","heic","heif","jxl","tga","psd","dds","exr","hdr","svg","ppm","pgm","pbm","pnm","pcx","jp2","j2k","qoi","cur","icns","cr2","cr3","nef","arw","dng","orf","rw2","raf","srw","pef","raw"
            };
            _domainExtensions["video"] = new string[] {
                "mp4","mkv","webm","mov","avi","wmv","flv","m4v","mpg","mpeg","ts","mts","m2ts","3gp","3g2","ogv","vob","asf","rm","rmvb","f4v","mxf","divx","xvid","hevc","h264","h265","av1","prores","gif"
            };
            _domainExtensions["audio"] = new string[] {
                "mp3","wav","flac","ogg","opus","aac","m4a","wma","aiff","aif","alac","ac3","dts","amr","ape","wv","mka","mp2","au","caf","ra","mid","midi","voc","spx","tak","tta","dsf","dff"
            };
            _domainExtensions["document"] = new string[] {
                "pdf","docx","doc","odt","rtf","txt","md","html","htm","xlsx","xls","ods","pptx","ppt","odp","hwp","hwpx","pages","key","numbers","tex","rst","adoc","org","wpd","wps","xps","oxps","ps","eps","djvu"
            };
            _domainExtensions["ebook"] = new string[] {
                "epub","mobi","azw","azw3","fb2","lit","lrf","pdb","pml","rb","snb","tcr","cbz","cbr","cb7","kfx"
            };
            _domainExtensions["archive"] = new string[] {
                "zip","7z","tar","gz","tgz","bz2","tbz2","xz","txz","zst","rar","cab","iso","wim","lz4","lzma","cpio","ar","deb","rpm","jar","war","apk","xpi"
            };
            _domainExtensions["subtitle"] = new string[] {
                "srt","vtt","ass","ssa","sub","sbv","lrc","smi","sami","ttml","dfxp","scc","stl","usf"
            };
            _domainExtensions["data"] = new string[] {
                "json","csv","tsv","xml","yaml","yml","toml","ini","ndjson","jsonl","parquet","avro","sql","plist","env","properties","msgpack"
            };
            _domainExtensions["font"] = new string[] {
                "ttf","otf","woff","woff2","eot","bdf","pcf","pfb","pfa","svgf","fon","fnt"
            };
            _domainExtensions["3d"] = new string[] {
                "obj","stl","fbx","gltf","glb","dae","ply","3ds","step","stp","iges","igs","usd","usda","usdc","usdz","blend","3mf","amf","x3d","wrl","off"
            };
            _domainExtensions["cad"] = new string[] {
                "dxf","dwg","dwf","dgn","plt","hpgl","gerber","gbr","gds","sat","brep","fcstd","scad"
            };
            _domainExtensions["geo"] = new string[] {
                "geojson","kml","kmz","gpx","shp","topojson","gml","wkt","mbtiles","geotiff","osm","pbf"
            };

            foreach (KeyValuePair<string, string[]> kv in _domainExtensions)
            {
                foreach (string ext in kv.Value)
                {
                    if (!_extToDomain.ContainsKey(ext)) _extToDomain[ext] = kv.Key;
                }
            }
        }

        private static void AddEdge(string from, string to, string engine)
        {
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return;
            List<Edge> list;
            if (!_adj.TryGetValue(from, out list))
            {
                list = new List<Edge>();
                _adj[from] = list;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].To, to, StringComparison.OrdinalIgnoreCase)) return;
            }
            list.Add(new Edge(to, engine));
        }

        private static void AddClique(string[] exts, string engine)
        {
            for (int i = 0; i < exts.Length; i++)
            {
                for (int j = 0; j < exts.Length; j++)
                {
                    if (i != j) AddEdge(exts[i], exts[j], engine);
                }
            }
        }

        private static void AddManyToMany(string[] froms, string[] tos, string engine)
        {
            for (int i = 0; i < froms.Length; i++)
            {
                for (int j = 0; j < tos.Length; j++)
                {
                    AddEdge(froms[i], tos[j], engine);
                }
            }
        }

        private static void BuildGraph()
        {
            // 1. Built-in zero-dependency Image conversions (System.Drawing + pure C# ICO & PDF writer)
            string[] builtinImgIn = new string[] { "png", "jpg", "jpeg", "bmp", "gif", "tif", "tiff", "ico" };
            string[] builtinImgOut = new string[] { "png", "jpg", "jpeg", "bmp", "gif", "tif", "tiff", "ico", "pdf" };
            AddManyToMany(builtinImgIn, builtinImgOut, "builtin");

            // FFmpeg image support (WebP, AVIF, HEIC, TGA, PSD, DDS, EXR, PPM, etc.)
            string[] ffImgIn = new string[] { "webp", "avif", "heic", "heif", "tga", "psd", "dds", "exr", "hdr", "ppm", "pgm", "pbm", "pnm", "pcx", "jp2", "qoi", "png", "jpg", "jpeg", "bmp", "gif", "tif", "tiff" };
            string[] ffImgOut = new string[] { "png", "jpg", "webp", "bmp", "tif", "gif", "avif" };
            AddManyToMany(ffImgIn, ffImgOut, "ffmpeg");

            // 2. Video & Audio via FFmpeg
            string[] vidIn = new string[] { "mp4", "mkv", "webm", "mov", "avi", "wmv", "flv", "m4v", "mpg", "mpeg", "ts", "mts", "m2ts", "3gp", "ogv", "vob", "asf", "f4v", "mxf", "gif" };
            string[] vidOut = new string[] { "mp4", "mkv", "webm", "mov", "avi", "gif", "mp3", "wav", "aac", "m4a", "flac", "ogg", "opus" };
            AddManyToMany(vidIn, vidOut, "ffmpeg");

            string[] audIn = new string[] { "mp3", "wav", "flac", "ogg", "opus", "aac", "m4a", "wma", "aiff", "aif", "alac", "ac3", "amr", "ape", "wv", "mka", "mp2", "au", "caf" };
            string[] audOut = new string[] { "mp3", "wav", "flac", "ogg", "opus", "aac", "m4a", "aiff" };
            AddManyToMany(audIn, audOut, "ffmpeg");

            // 3. Subtitles via FFmpeg
            string[] subExts = new string[] { "srt", "vtt", "ass", "ssa" };
            AddClique(subExts, "ffmpeg");

            // 4. Built-in Text / Data / Markup conversions (zero dependencies!)
            string[] builtinTxt = new string[] { "txt", "md", "html", "htm", "json", "csv", "tsv", "xml" };
            AddManyToMany(builtinTxt, new string[] { "txt", "html", "pdf" }, "builtin");
            AddEdge("csv", "json", "builtin");
            AddEdge("tsv", "json", "builtin");
            AddEdge("tsv", "csv", "builtin");
            AddEdge("csv", "tsv", "builtin");
            AddEdge("json", "csv", "builtin");
            AddEdge("md", "html", "builtin");
            AddEdge("html", "txt", "builtin");
            AddEdge("htm", "txt", "builtin");

            // 5. Office & Documents via LibreOffice + Pandoc
            string[] officeIn = new string[] { "docx", "doc", "odt", "rtf", "xlsx", "xls", "ods", "pptx", "ppt", "odp", "hwp", "hwpx", "html", "txt" };
            string[] officeOut = new string[] { "pdf", "docx", "odt", "rtf", "html", "txt", "xlsx", "ods", "pptx" };
            AddManyToMany(officeIn, officeOut, "libreoffice");

            string[] pandocIn = new string[] { "md", "docx", "html", "htm", "rst", "tex", "org", "epub", "rtf", "odt" };
            string[] pandocOut = new string[] { "md", "docx", "html", "pdf", "epub", "rst", "tex", "txt", "rtf", "odt" };
            AddManyToMany(pandocIn, pandocOut, "pandoc");

            // 6. PDF -> Images / Compression via Ghostscript
            AddManyToMany(new string[] { "pdf", "ps", "eps" }, new string[] { "png", "jpg", "tif", "pdf" }, "ghostscript");

            // 7. E-books via Calibre
            string[] ebookExts = new string[] { "epub", "mobi", "azw3", "fb2", "pdf", "txt", "docx", "html", "cbz" };
            AddClique(ebookExts, "calibre");

            // 8. Archives: ZIP built-in + 7-Zip for 7z/rar/tar/gz/zst
            AddManyToMany(new string[] { "zip", "7z", "tar", "gz", "tgz", "bz2", "xz", "zst", "rar", "cab", "iso" }, new string[] { "zip", "7z", "tar", "gz" }, "7zip");
            AddEdge("zip", "zip", "builtin");
        }

        public static string NormalizeExt(string pathOrExt)
        {
            if (string.IsNullOrWhiteSpace(pathOrExt)) return "";
            string s = pathOrExt.Trim();
            if (s.IndexOf('.') >= 0 && (s.IndexOf('\\') >= 0 || s.IndexOf('/') >= 0 || !s.StartsWith(".")))
            {
                s = Path.GetExtension(s);
            }
            return (s ?? "").TrimStart('.').ToLowerInvariant();
        }

        public static string GetDomain(string ext)
        {
            string e = NormalizeExt(ext);
            string d;
            return _extToDomain.TryGetValue(e, out d) ? d : "other";
        }

        public static List<string> GetAllDomains()
        {
            return new List<string>(_domainExtensions.Keys);
        }

        public static int TotalKnownFormats
        {
            get { return _extToDomain.Count; }
        }

        /// <summary>
        /// Finds the shortest conversion chain A -> B -> C using BFS, preferring builtin / installed engines.
        /// </summary>
        public static List<FormatRouteStep> FindRoute(string fromExt, string toExt, Func<string, bool> isEngineReady)
        {
            string src = NormalizeExt(fromExt);
            string dst = NormalizeExt(toExt);
            if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst)) return null;
            if (src == dst)
            {
                // Allow same-format re-encode/compress (e.g. jpg->jpg quality, mp4->mp4 compress)
                string d = GetDomain(src);
                if (d == "image") return new List<FormatRouteStep> { new FormatRouteStep { FromExt = src, ToExt = dst, EngineId = (src == "webp" || src == "avif" || src == "heic") ? "ffmpeg" : "builtin" } };
                if (d == "video" || d == "audio") return new List<FormatRouteStep> { new FormatRouteStep { FromExt = src, ToExt = dst, EngineId = "ffmpeg" } };
                if (d == "archive") return new List<FormatRouteStep> { new FormatRouteStep { FromExt = src, ToExt = dst, EngineId = src == "zip" ? "builtin" : "7zip" } };
                return null;
            }

            // Try pass 1 with only ready engines, pass 2 with all engines (so UI can suggest downloading the engine)
            for (int pass = 0; pass < 2; pass++)
            {
                bool readyOnly = (pass == 0 && isEngineReady != null);
                Queue<List<FormatRouteStep>> q = new Queue<List<FormatRouteStep>>();
                HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                visited.Add(src);

                List<Edge> firstEdges;
                if (!_adj.TryGetValue(src, out firstEdges)) continue;

                foreach (Edge ed in firstEdges)
                {
                    if (readyOnly && ed.Engine != "builtin" && !isEngineReady(ed.Engine)) continue;
                    List<FormatRouteStep> path = new List<FormatRouteStep> { new FormatRouteStep { FromExt = src, ToExt = ed.To, EngineId = ed.Engine } };
                    if (string.Equals(ed.To, dst, StringComparison.OrdinalIgnoreCase)) return path;
                    if (visited.Add(ed.To)) q.Enqueue(path);
                }

                while (q.Count > 0)
                {
                    List<FormatRouteStep> cur = q.Dequeue();
                    if (cur.Count >= 3) continue; // cap chain at 3 hops (A -> B -> C -> D)
                    string last = cur[cur.Count - 1].ToExt;
                    List<Edge> nexts;
                    if (!_adj.TryGetValue(last, out nexts)) continue;
                    foreach (Edge ed in nexts)
                    {
                        if (readyOnly && ed.Engine != "builtin" && !isEngineReady(ed.Engine)) continue;
                        List<FormatRouteStep> nextPath = new List<FormatRouteStep>(cur);
                        nextPath.Add(new FormatRouteStep { FromExt = last, ToExt = ed.To, EngineId = ed.Engine });
                        if (string.Equals(ed.To, dst, StringComparison.OrdinalIgnoreCase)) return nextPath;
                        if (visited.Add(ed.To)) q.Enqueue(nextPath);
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Returns relevant target formats for a given list of input files (respecting disabled domains).
        /// </summary>
        public static List<FormatTargetInfo> GetRelevantTargets(IEnumerable<string> inputPaths, HashSet<string> disabledDomains, Func<string, bool> isEngineReady)
        {
            List<string> exts = new List<string>();
            HashSet<string> domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string p in inputPaths)
            {
                string e = NormalizeExt(p);
                if (!string.IsNullOrEmpty(e))
                {
                    if (!exts.Contains(e)) exts.Add(e);
                    domains.Add(GetDomain(e));
                }
            }
            if (exts.Count == 0) return new List<FormatTargetInfo>();

            // Curated high-signal target candidates per domain
            List<string> candidates = new List<string>();
            if (domains.Contains("image")) candidates.AddRange(new string[] { "png", "jpg", "webp", "ico", "bmp", "gif", "tiff", "pdf", "avif" });
            if (domains.Contains("video")) candidates.AddRange(new string[] { "mp4", "webm", "mkv", "mov", "gif", "mp3", "wav", "m4a", "flac" });
            if (domains.Contains("audio")) candidates.AddRange(new string[] { "mp3", "wav", "flac", "ogg", "opus", "m4a", "aac" });
            if (domains.Contains("document")) candidates.AddRange(new string[] { "pdf", "docx", "txt", "html", "md", "png", "jpg", "odt", "rtf" });
            if (domains.Contains("ebook")) candidates.AddRange(new string[] { "epub", "pdf", "mobi", "azw3", "fb2", "txt", "docx" });
            if (domains.Contains("archive")) candidates.AddRange(new string[] { "zip", "7z", "tar", "gz" });
            if (domains.Contains("subtitle")) candidates.AddRange(new string[] { "srt", "vtt", "ass", "txt" });
            if (domains.Contains("data")) candidates.AddRange(new string[] { "json", "csv", "tsv", "html", "txt", "pdf" });

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<FormatTargetInfo> result = new List<FormatTargetInfo>();
            string primaryExt = exts[0];

            foreach (string cand in candidates)
            {
                if (!seen.Add(cand)) continue;
                string dom = GetDomain(cand);
                if (disabledDomains != null && disabledDomains.Contains(dom)) continue;

                List<FormatRouteStep> route = FindRoute(primaryExt, cand, isEngineReady);
                if (route == null || route.Count == 0) continue;

                string reqEngine = "builtin";
                bool allReady = true;
                List<string> chain = new List<string> { primaryExt.ToUpperInvariant() };
                foreach (FormatRouteStep st in route)
                {
                    chain.Add(st.ToExt.ToUpperInvariant());
                    if (st.EngineId != "builtin")
                    {
                        reqEngine = st.EngineId;
                        if (isEngineReady != null && !isEngineReady(st.EngineId)) allReady = false;
                    }
                }
                result.Add(new FormatTargetInfo
                {
                    Ext = cand,
                    Domain = dom,
                    Label = cand.ToUpperInvariant(),
                    Route = chain,
                    RequiredEngine = reqEngine,
                    EngineReady = allReady
                });
            }
            return result;
        }
    }
}
