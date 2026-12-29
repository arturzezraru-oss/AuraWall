using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace AuraWall
{
    /// <summary>
    /// High-performance, thread-safe, non-blocking Windows Shell icon engine for AuraWall.
    /// Features:
    /// - 2-tier cache: bounded RAM LRU (220 entries, deferred bitmap disposal) + persistent PNG disk cache (FNV-1a 64-bit).
    /// - Zero UI-thread blocking on cache miss (instant AuraWall Glass Squircle Monogram + deduplicated background extraction).
    /// - 4-second async-refreshed Recycle Bin empty check (x64/x86 struct-aligned SHQueryRecycleBin).
    /// - 128x128 Format32bppPArgb master icons with single-pass LockBits optical bounds auto-trim (86% safe-zone),
    ///   HSV hue-clustered dominant brand color extraction, and generic blank white-sheet detection.
    /// - Native support for aura:start, uwp:&lt;AUMID&gt;, shell:RecycleBinFolder, .exe, .lnk, .url (including Steam games),
    ///   protocols (spotify:), folders, and image/icon files.
    /// Strictly C# 5 (.NET Framework 4.x) compatible.
    /// </summary>
    public static class IconEngine
    {
        public const int MasterSize = 128;
        public const int MaxRamEntries = 220;
        public const int EvictBatchSize = 40;

        private const int MaxMonogramEntries = 96;
        private const int DeferredDisposeSeconds = 20;
        private static readonly int MaxConcurrentWorkers = Math.Min(8, Math.Max(4, Environment.ProcessorCount));
        private const double RecycleBinRefreshSeconds = 4.0;
        private const float OpticalSafeZoneRatio = 0.86f;

        private const string AuraStartTarget = "aura:start";
        private const string RecycleBinTarget = "shell:recyclebinfolder";

        private sealed class IconEntry
        {
            public Bitmap Bitmap;
            public Color DominantColor;
            public bool HasDominantColor;
            public long LastAccessTick;
            public bool Pinned;
        }

        private sealed class PendingRequest
        {
            public readonly object SyncRoot = new object();
            public readonly List<Action> Callbacks = new List<Action>();
            public bool Completed;
        }

        private sealed class ExtractionJob
        {
            public string RawTarget;
            public string RamKey;
            public PendingRequest Pending;
        }

        private sealed class RetiredBitmap
        {
            public Bitmap Bitmap;
            public long RetiredTimestamp;
        }

        private struct AnalysisResult
        {
            public bool HasVisibleContent;
            public int MinX;
            public int MinY;
            public int MaxX;
            public int MaxY;
            public bool IsBlankWhiteSheet;
            public bool HasOpaqueCorners;
            public Color DominantColor;
            public bool HasDominantColor;
        }

        private struct ShortcutDetails
        {
            public string TargetPath;
            public string IconLocation;
            public int IconIndex;
        }

        private struct UrlDetails
        {
            public string Url;
            public string IconFile;
            public int IconIndex;
            public string SteamAppId;
        }

        private static readonly ConcurrentDictionary<string, IconEntry> _ramCache =
            new ConcurrentDictionary<string, IconEntry>(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<string, Bitmap> _monogramCache =
            new ConcurrentDictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<string, PendingRequest> _pendingKeys =
            new ConcurrentDictionary<string, PendingRequest>(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentQueue<ExtractionJob> _jobQueue =
            new ConcurrentQueue<ExtractionJob>();

        private static readonly ConcurrentQueue<RetiredBitmap> _retiredQueue =
            new ConcurrentQueue<RetiredBitmap>();

        private static readonly string _diskCacheDir = InitializeDiskCacheDir();
        private static readonly long _deferredDisposeTicks =
            (long)(Stopwatch.Frequency * (double)DeferredDisposeSeconds);
        private static readonly long _recycleBinRefreshTicks =
            (long)(Stopwatch.Frequency * RecycleBinRefreshSeconds);

        private static int _activeWorkers;
        private static int _evicting;
        private static int _monogramEvicting;
        private static int _diskDirEnsured;

        private static volatile bool _recycleBinEmpty = true;
        private static long _recycleBinLastCheckTicks;
        private static int _recycleBinUpdating;
        private static int _recycleBinInitialized;

        private static string _cachedSteamPath;
        private static int _steamPathChecked;

        private static readonly object _retireTimerLock = new object();
        private static Timer _retireTimer;

        private static readonly HashSet<string> _documentExtensions = CreateDocumentExtensionSet();

        private static readonly Color[] _monogramAccents = new Color[]
        {
            Color.FromArgb(139, 92, 246),  // Violet
            Color.FromArgb(56, 189, 248),  // Cyan
            Color.FromArgb(99, 102, 241),  // Indigo
            Color.FromArgb(16, 185, 129),  // Emerald
            Color.FromArgb(244, 63, 94),   // Rose
            Color.FromArgb(245, 158, 11),  // Amber
            Color.FromArgb(20, 184, 166),  // Teal
            Color.FromArgb(217, 70, 239)   // Fuchsia
        };

        /// <summary>
        /// Raised on a background thread when the 4-second async Recycle Bin probe observes a transition
        /// between empty and non-empty state.
        /// </summary>
        public static event Action RecycleBinStateChanged;

        /// <summary>
        /// Current number of cached master icons in RAM.
        /// </summary>
        public static int CachedCount
        {
            get { return _ramCache.Count; }
        }

        /// <summary>
        /// Directory used for the v2 persistent PNG icon disk cache.
        /// </summary>
        public static string DiskCacheDirectory
        {
            get { return _diskCacheDir; }
        }

        static IconEngine()
        {
            // Kick off an initial non-blocking Recycle Bin check at startup.
            TriggerRecycleBinRefreshAsync();
        }

        private static string InitializeDiskCacheDir()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(localAppData))
                {
                    return Path.Combine(Path.Combine(Path.Combine(localAppData, "AuraWall"), "icon_cache"), "v2");
                }
            }
            catch { }
            return Path.Combine(Path.GetTempPath(), "AuraWall_icon_cache_v2");
        }

        private static HashSet<string> CreateDocumentExtensionSet()
        {
            string[] exts = new string[]
            {
                ".txt", ".log", ".md", ".markdown", ".rtf", ".doc", ".docx", ".odt",
                ".pdf", ".xls", ".xlsx", ".xlsm", ".csv", ".tsv", ".ods",
                ".ppt", ".pptx", ".odp", ".ini", ".cfg", ".conf", ".toml",
                ".json", ".xml", ".yaml", ".yml", ".html", ".htm", ".css", ".svg",
                ".cs", ".vb", ".c", ".h", ".cpp", ".hpp", ".js", ".ts", ".jsx", ".tsx",
                ".py", ".java", ".go", ".rs", ".rb", ".php", ".sql", ".sh", ".ps1", ".bat", ".cmd",
                ".tex", ".epub", ".eml", ".msg", ".vcf", ".ics"
            };
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < exts.Length; i++)
            {
                set.Add(exts[i]);
            }
            return set;
        }

        // =====================================================================
        // PUBLIC API
        // =====================================================================

        /// <summary>
        /// Zero-stall icon lookup for UI threads (Dock, Launcher, Taskbar, Containers).
        /// Returns the cached 128x128 master bitmap lock-free in &lt;0.001ms on RAM hit.
        /// On RAM miss, immediately returns a cached AuraWall Glass Squircle Monogram and queues
        /// deduplicated background extraction (checking disk PNG cache first). Invokes <paramref name="onReady"/>
        /// once the real icon is cached in RAM.
        /// </summary>
        public static Bitmap GetIconFast(string target, int size, Action onReady = null)
        {
            if (string.IsNullOrWhiteSpace(target)) return null;

            string ramKey = BuildRamKey(target);
            if (string.IsNullOrEmpty(ramKey)) return null;

            IconEntry entry;
            if (_ramCache.TryGetValue(ramKey, out entry) && entry != null && entry.Bitmap != null)
            {
                Interlocked.Exchange(ref entry.LastAccessTick, Stopwatch.GetTimestamp());
                return entry.Bitmap;
            }

            // Built-in aura:start emblem is pure fast procedural GDI+ (no I/O, no COM).
            if (ramKey.Equals(AuraStartTarget, StringComparison.OrdinalIgnoreCase))
            {
                Bitmap startBmp = RenderAuraStartIcon();
                StoreRamEntry(ramKey, startBmp, Color.FromArgb(124, 124, 248), true, true);
                return startBmp;
            }

            // Deduplicate background extraction requests for the same key.
            PendingRequest newPending = new PendingRequest();
            if (onReady != null)
            {
                newPending.Callbacks.Add(onReady);
            }

            PendingRequest activePending = _pendingKeys.GetOrAdd(ramKey, newPending);
            if (ReferenceEquals(activePending, newPending))
            {
                EnqueueExtractionJob(new ExtractionJob
                {
                    RawTarget = target,
                    RamKey = ramKey,
                    Pending = newPending
                });
            }
            else
            {
                bool alreadyCompleted = false;
                lock (activePending.SyncRoot)
                {
                    if (activePending.Completed)
                    {
                        alreadyCompleted = true;
                    }
                    else if (onReady != null && !activePending.Callbacks.Contains(onReady))
                    {
                        activePending.Callbacks.Add(onReady);
                    }
                }

                if (alreadyCompleted)
                {
                    if (_ramCache.TryGetValue(ramKey, out entry) && entry != null && entry.Bitmap != null)
                    {
                        Interlocked.Exchange(ref entry.LastAccessTick, Stopwatch.GetTimestamp());
                        return entry.Bitmap;
                    }
                }
            }

            return GetMonogramPlaceholder(target);
        }

        /// <summary>
        /// Synchronous icon retrieval for background threads (Start Menu indexer, search, explicit sync callers).
        /// Uses the exact same 2-tier RAM LRU + persistent disk PNG cache + HD extraction pipeline.
        /// </summary>
        public static Bitmap GetIconSync(string target, int size = 128)
        {
            if (string.IsNullOrWhiteSpace(target)) return null;

            string ramKey = BuildRamKey(target);
            if (string.IsNullOrEmpty(ramKey)) return null;

            IconEntry entry;
            if (_ramCache.TryGetValue(ramKey, out entry) && entry != null && entry.Bitmap != null)
            {
                Interlocked.Exchange(ref entry.LastAccessTick, Stopwatch.GetTimestamp());
                return entry.Bitmap;
            }

            entry = ExtractAndCacheCore(target, ramKey);
            if (entry != null && entry.Bitmap != null)
            {
                return entry.Bitmap;
            }

            return GetMonogramPlaceholder(target);
        }

        /// <summary>
        /// Lock-free RAM cache lookup without queueing background extraction or returning a monogram.
        /// Returns null on RAM miss.
        /// </summary>
        public static Bitmap TryGetCached(string target, int size = 128)
        {
            if (string.IsNullOrWhiteSpace(target)) return null;
            string ramKey = BuildRamKey(target);
            if (string.IsNullOrEmpty(ramKey)) return null;

            IconEntry entry;
            if (_ramCache.TryGetValue(ramKey, out entry) && entry != null && entry.Bitmap != null)
            {
                Interlocked.Exchange(ref entry.LastAccessTick, Stopwatch.GetTimestamp());
                return entry.Bitmap;
            }
            return null;
        }

        /// <summary>
        /// Returns the cached HSV saturation-weighted dominant brand color of the app icon,
        /// or <paramref name="fallback"/> if monochrome or not yet cached in RAM. Never blocks.
        /// </summary>
        public static Color GetDominantColor(string target, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(target)) return fallback;

            string ramKey = BuildRamKey(target);
            if (string.IsNullOrEmpty(ramKey)) return fallback;

            IconEntry entry;
            if (_ramCache.TryGetValue(ramKey, out entry) && entry != null && entry.HasDominantColor)
            {
                Interlocked.Exchange(ref entry.LastAccessTick, Stopwatch.GetTimestamp());
                return entry.DominantColor;
            }

            return fallback;
        }

        /// <summary>
        /// Resolves executable, shortcut (.lnk), protocol (spotify:), App Paths, PATH, and Steam .url icon targets.
        /// </summary>
        public static string ResolveExecutablePath(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return "";

            string t = target.Trim().Trim('"');
            if (string.IsNullOrEmpty(t)) return "";

            if (t.Equals(AuraStartTarget, StringComparison.OrdinalIgnoreCase) ||
                t.Equals(RecycleBinTarget, StringComparison.OrdinalIgnoreCase) ||
                t.StartsWith("uwp:", StringComparison.OrdinalIgnoreCase) ||
                t.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }

            // Expand embedded environment variables if present.
            if (t.IndexOf('%') >= 0)
            {
                try { t = Environment.ExpandEnvironmentVariables(t).Trim().Trim('"'); }
                catch { }
            }

            // Protocol shortcuts
            if (t.Equals("spotify:", StringComparison.OrdinalIgnoreCase))
            {
                string sp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spotify\\Spotify.exe");
                if (FastFileExists(sp)) return sp;
                string spLocal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps\\Spotify.exe");
                if (FastFileExists(spLocal)) return spLocal;
                string spLocal2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spotify\\Spotify.exe");
                if (FastFileExists(spLocal2)) return spLocal2;
                return t;
            }

            bool isDir;
            long dummyTicks;
            if (TryStatPath(t, out isDir, out dummyTicks))
            {
                if (!isDir)
                {
                    if (t.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    {
                        ShortcutDetails lnk;
                        if (TryReadShortcut(t, out lnk))
                        {
                            if (!string.IsNullOrEmpty(lnk.TargetPath) && FastPathExists(lnk.TargetPath))
                            {
                                return lnk.TargetPath;
                            }
                            if (!string.IsNullOrEmpty(lnk.IconLocation) && FastFileExists(lnk.IconLocation))
                            {
                                return lnk.IconLocation;
                            }
                        }
                        return t;
                    }

                    if (t.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
                    {
                        UrlDetails urlInfo;
                        if (TryReadUrlShortcut(t, out urlInfo))
                        {
                            string resolvedUrlIcon = ResolveUrlIconPath(urlInfo);
                            if (!string.IsNullOrEmpty(resolvedUrlIcon) && FastFileExists(resolvedUrlIcon))
                            {
                                return resolvedUrlIcon;
                            }
                        }
                        return t;
                    }
                }
                return t;
            }

            // Bare executable / command name resolution
            string[] candidates = t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? new string[] { t }
                : new string[] { t, t + ".exe" };

            string[] dirs = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft\\Edge\\Application"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft\\Edge\\Application")
            };

            for (int c = 0; c < candidates.Length; c++)
            {
                string name = candidates[c];
                if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0 || name.IndexOf(':') >= 0) continue;

                for (int d = 0; d < dirs.Length; d++)
                {
                    string dir = dirs[d];
                    if (string.IsNullOrEmpty(dir)) continue;
                    string cand = Path.Combine(dir, name);
                    if (FastFileExists(cand)) return cand;
                }
            }

            // Registry App Paths (HKCU then HKLM & WOW6432Node)
            try
            {
                for (int c = 0; c < candidates.Length; c++)
                {
                    string name = candidates[c];
                    if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0 || name.IndexOf(':') >= 0) continue;

                    string[] regRoots = new string[]
                    {
                        @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + name,
                        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\" + name
                    };

                    for (int r = 0; r < regRoots.Length; r++)
                    {
                        string sub = regRoots[r];
                        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(sub) ?? Registry.LocalMachine.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            string val = Convert.ToString(k.GetValue("") ?? "").Trim().Trim('"');
                            if (val.IndexOf('%') >= 0)
                            {
                                try { val = Environment.ExpandEnvironmentVariables(val).Trim().Trim('"'); }
                                catch { }
                            }
                            if (!string.IsNullOrEmpty(val) && FastFileExists(val)) return val;
                        }
                    }
                }
            }
            catch { }

            // Process PATH directories
            try
            {
                if (t.IndexOf('\\') < 0 && t.IndexOf('/') < 0 && t.IndexOf(':') < 0)
                {
                    string pathEnv = Environment.GetEnvironmentVariable("PATH");
                    if (!string.IsNullOrEmpty(pathEnv))
                    {
                        string[] pathParts = pathEnv.Split(';');
                        for (int i = 0; i < pathParts.Length; i++)
                        {
                            string dir = pathParts[i].Trim().Trim('"');
                            if (string.IsNullOrEmpty(dir)) continue;
                            for (int c = 0; c < candidates.Length; c++)
                            {
                                string cand = Path.Combine(dir, candidates[c]);
                                if (FastFileExists(cand)) return cand;
                            }
                        }
                    }
                }
            }
            catch { }

            return t;
        }

        /// <summary>
        /// Prewarms a batch of Dock / Start Menu targets in parallel using bounded background workers.
        /// Invokes <paramref name="onBatchDone"/> once all targets have completed loading into RAM.
        /// </summary>
        public static void PrewarmAsync(IEnumerable<string> targets, Action onBatchDone = null)
        {
            if (targets == null)
            {
                SafeInvoke(onBatchDone);
                return;
            }

            List<string> workList = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string raw in targets)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string key = BuildRamKey(raw);
                if (string.IsNullOrEmpty(key) || !seen.Add(key)) continue;

                IconEntry existing;
                if (_ramCache.TryGetValue(key, out existing) && existing != null && existing.Bitmap != null)
                {
                    continue;
                }
                workList.Add(raw);
            }

            if (workList.Count == 0)
            {
                if (onBatchDone != null)
                {
                    ThreadPool.QueueUserWorkItem(delegate { SafeInvoke(onBatchDone); });
                }
                return;
            }

            int remaining = workList.Count;
            Action itemDone = null;
            if (onBatchDone != null)
            {
                itemDone = delegate
                {
                    if (Interlocked.Decrement(ref remaining) == 0)
                    {
                        SafeInvoke(onBatchDone);
                    }
                };
            }

            for (int i = 0; i < workList.Count; i++)
            {
                string t = workList[i];
                string key = BuildRamKey(t);

                if (key.Equals(AuraStartTarget, StringComparison.OrdinalIgnoreCase))
                {
                    Bitmap startBmp = RenderAuraStartIcon();
                    StoreRamEntry(key, startBmp, Color.FromArgb(124, 124, 248), true, true);
                    if (itemDone != null) itemDone();
                    continue;
                }

                PendingRequest newPending = new PendingRequest();
                if (itemDone != null)
                {
                    newPending.Callbacks.Add(itemDone);
                }

                PendingRequest activePending = _pendingKeys.GetOrAdd(key, newPending);
                if (ReferenceEquals(activePending, newPending))
                {
                    EnqueueExtractionJob(new ExtractionJob
                    {
                        RawTarget = t,
                        RamKey = key,
                        Pending = newPending
                    });
                }
                else
                {
                    bool alreadyDone = false;
                    lock (activePending.SyncRoot)
                    {
                        if (activePending.Completed)
                        {
                            alreadyDone = true;
                        }
                        else if (itemDone != null)
                        {
                            activePending.Callbacks.Add(itemDone);
                        }
                    }

                    if (alreadyDone && itemDone != null)
                    {
                        itemDone();
                    }
                }
            }
        }

        /// <summary>
        /// Returns whether the Windows Recycle Bin is empty using a 4-second lock-free cache.
        /// Never blocks the UI thread: triggers an asynchronous ThreadPool refresh when stale.
        /// </summary>
        public static bool GetRecycleBinEmptyCached()
        {
            long now = Stopwatch.GetTimestamp();
            long last = Interlocked.Read(ref _recycleBinLastCheckTicks);
            if (_recycleBinInitialized == 0 || (now - last) >= _recycleBinRefreshTicks)
            {
                TriggerRecycleBinRefreshAsync();
            }
            return _recycleBinEmpty;
        }

        /// <summary>
        /// Forces an immediate asynchronous Recycle Bin state refresh (e.g. after emptying Recycle Bin).
        /// </summary>
        public static void InvalidateRecycleBinCache()
        {
            Interlocked.Exchange(ref _recycleBinLastCheckTicks, 0L);
            TriggerRecycleBinRefreshAsync();
        }

        /// <summary>
        /// Returns a cached 128x128 AuraWall Glass Squircle Monogram for <paramref name="target"/>.
        /// Zero disk I/O and zero Shell COM calls.
        /// </summary>
        public static Bitmap GetMonogramPlaceholder(string target)
        {
            string letters = ExtractMonogramLetters(target);
            int accentIdx = (int)(ComputeFnv1a64((target ?? "").Trim().ToLowerInvariant()) % (ulong)_monogramAccents.Length);
            string cacheKey = letters + "|" + accentIdx.ToString(CultureInfo.InvariantCulture);

            Bitmap bmp;
            if (_monogramCache.TryGetValue(cacheKey, out bmp) && bmp != null)
            {
                return bmp;
            }

            Bitmap created = RenderGlassSquircleMonogram(letters, _monogramAccents[accentIdx]);
            Bitmap winner = _monogramCache.GetOrAdd(cacheKey, created);
            if (!ReferenceEquals(winner, created))
            {
                created.Dispose();
            }
            else if (_monogramCache.Count > MaxMonogramEntries)
            {
                TrimMonogramCache();
            }
            return winner;
        }

        /// <summary>
        /// Removes a single target from RAM cache so the next request re-checks disk/shell.
        /// </summary>
        public static void InvalidateTarget(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return;
            string ramKey = BuildRamKey(target);
            if (string.IsNullOrEmpty(ramKey)) return;

            IconEntry removed;
            if (_ramCache.TryRemove(ramKey, out removed) && removed != null && removed.Bitmap != null)
            {
                RetireBitmap(removed.Bitmap);
            }
        }

        /// <summary>
        /// Clears all entries from the RAM LRU cache using safe deferred bitmap disposal.
        /// </summary>
        public static void ClearMemoryCache()
        {
            KeyValuePair<string, IconEntry>[] snapshot = _ramCache.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                IconEntry removed;
                if (_ramCache.TryRemove(snapshot[i].Key, out removed) && removed != null && removed.Bitmap != null)
                {
                    RetireBitmap(removed.Bitmap);
                }
            }
            ScheduleRetiredCleanup();
        }

        /// <summary>
        /// Deletes cached PNG files from the persistent v2 disk cache directory.
        /// </summary>
        public static void ClearDiskCache()
        {
            try
            {
                if (!Directory.Exists(_diskCacheDir)) return;
                string[] files = Directory.GetFiles(_diskCacheDir, "*.png");
                for (int i = 0; i < files.Length; i++)
                {
                    try { File.Delete(files[i]); }
                    catch { }
                }
            }
            catch { }
        }

        /// <summary>
        /// Releases background cleanup timer and disposes all retired/cached bitmaps on app exit.
        /// Call only during final application shutdown when no UI painting can occur.
        /// </summary>
        public static void Shutdown()
        {
            lock (_retireTimerLock)
            {
                if (_retireTimer != null)
                {
                    try { _retireTimer.Dispose(); }
                    catch { }
                    _retireTimer = null;
                }
            }

            KeyValuePair<string, IconEntry>[] snapshot = _ramCache.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                IconEntry removed;
                if (_ramCache.TryRemove(snapshot[i].Key, out removed) && removed != null && removed.Bitmap != null)
                {
                    try { removed.Bitmap.Dispose(); }
                    catch { }
                }
            }

            KeyValuePair<string, Bitmap>[] monoSnap = _monogramCache.ToArray();
            for (int i = 0; i < monoSnap.Length; i++)
            {
                Bitmap removed;
                if (_monogramCache.TryRemove(monoSnap[i].Key, out removed) && removed != null)
                {
                    try { removed.Dispose(); }
                    catch { }
                }
            }

            DrainRetiredBitmaps(true);
        }

        // =====================================================================
        // BOUNDED WORKER QUEUE & ASYNC EXTRACTION
        // =====================================================================

        private static void EnqueueExtractionJob(ExtractionJob job)
        {
            _jobQueue.Enqueue(job);

            while (true)
            {
                int cur = Thread.VolatileRead(ref _activeWorkers);
                if (cur >= MaxConcurrentWorkers) return;
                if (Interlocked.CompareExchange(ref _activeWorkers, cur + 1, cur) == cur)
                {
                    ThreadPool.QueueUserWorkItem(WorkerLoop);
                    return;
                }
            }
        }

        private static void WorkerLoop(object state)
        {
            try
            {
                while (true)
                {
                    ExtractionJob job;
                    while (_jobQueue.TryDequeue(out job))
                    {
                        ProcessExtractionJob(job);
                    }

                    Interlocked.Decrement(ref _activeWorkers);

                    // Double-check queue after decrement to prevent stranded jobs.
                    if (!_jobQueue.IsEmpty)
                    {
                        int cur = Thread.VolatileRead(ref _activeWorkers);
                        if (cur < MaxConcurrentWorkers &&
                            Interlocked.CompareExchange(ref _activeWorkers, cur + 1, cur) == cur)
                        {
                            continue;
                        }
                    }
                    break;
                }
            }
            catch
            {
                Interlocked.Decrement(ref _activeWorkers);
            }
        }

        private static void ProcessExtractionJob(ExtractionJob job)
        {
            try
            {
                ExtractAndCacheCore(job.RawTarget, job.RamKey);
            }
            catch { }
            finally
            {
                PendingRequest removed;
                _pendingKeys.TryRemove(job.RamKey, out removed);

                Action[] callbacksToRun = null;
                PendingRequest pending = job.Pending;
                if (pending != null)
                {
                    lock (pending.SyncRoot)
                    {
                        pending.Completed = true;
                        if (pending.Callbacks.Count > 0)
                        {
                            callbacksToRun = pending.Callbacks.ToArray();
                            pending.Callbacks.Clear();
                        }
                    }
                }

                if (callbacksToRun != null)
                {
                    for (int i = 0; i < callbacksToRun.Length; i++)
                    {
                        SafeInvoke(callbacksToRun[i]);
                    }
                }
            }
        }

        private static void SafeInvoke(Action action)
        {
            if (action == null) return;
            try { action(); }
            catch { }
        }

        // =====================================================================
        // 2-TIER CACHE PIPELINE (DISK PNG CACHE -> HD EXTRACTION -> RAM LRU)
        // =====================================================================

        private static string BuildRamKey(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return "";
            string norm = target.Trim().Trim('"').ToLowerInvariant();
            if (norm.Equals(RecycleBinTarget, StringComparison.Ordinal))
            {
                return RecycleBinTarget + (GetRecycleBinEmptyCached() ? "|empty" : "|full");
            }
            return norm;
        }

        private static IconEntry ExtractAndCacheCore(string rawTarget, string ramKey)
        {
            IconEntry existing;
            if (_ramCache.TryGetValue(ramKey, out existing) && existing != null && existing.Bitmap != null)
            {
                Interlocked.Exchange(ref existing.LastAccessTick, Stopwatch.GetTimestamp());
                return existing;
            }

            // Built-in aura:start emblem (always generated procedurally, never disk-cached as stale)
            if (ramKey.Equals(AuraStartTarget, StringComparison.OrdinalIgnoreCase))
            {
                Bitmap startBmp = RenderAuraStartIcon();
                return StoreRamEntry(ramKey, startBmp, Color.FromArgb(124, 124, 248), true, true);
            }

            // Fast disk-cache key computation with ZERO Shell COM calls!
            string cleanTarget = rawTarget.Trim().Trim('"');
            if (cleanTarget.IndexOf('%') >= 0)
            {
                try { cleanTarget = Environment.ExpandEnvironmentVariables(cleanTarget).Trim().Trim('"'); }
                catch { }
            }

            long statTicks = 0L;
            bool isDir = false;
            bool directExists = false;
            string fastResolved = cleanTarget;

            if (!ramKey.StartsWith("uwp:", StringComparison.Ordinal) &&
                !ramKey.StartsWith("shell:", StringComparison.Ordinal))
            {
                if (TryStatPath(cleanTarget, out isDir, out statTicks))
                {
                    directExists = true;
                }
                else
                {
                    // Bare exe name or protocol like spotify:, wt.exe, msedge.exe (pure FS/Registry, zero COM)
                    fastResolved = ResolveNonComPath(cleanTarget);
                    if (!string.IsNullOrEmpty(fastResolved) &&
                        !string.Equals(fastResolved, cleanTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        directExists = TryStatPath(fastResolved, out isDir, out statTicks);
                    }
                }
            }

            string diskHashKey = BuildDiskHashInput(ramKey, fastResolved, directExists && !isDir ? statTicks : 0L);
            string diskPngPath = GetDiskCacheFilePath(diskHashKey);

            // Tier 2: Persistent PNG Disk Cache (ZERO Shell COM calls, fused 1-pass PArgb + DominantColor!)
            Color diskDominant;
            bool diskHasDominant;
            Bitmap fromDisk = TryLoadBitmapFromDiskCache(diskPngPath, out diskDominant, out diskHasDominant);
            if (fromDisk != null)
            {
                bool pinnedDisk = ramKey.StartsWith(RecycleBinTarget, StringComparison.Ordinal);
                return StoreRamEntry(ramKey, fromDisk, diskDominant, diskHasDominant, pinnedDisk);
            }

            // Tier 3: Full Studio-Grade HD Extraction Pipeline
            Color dominant = Color.Empty;
            bool hasDominant = false;
            bool usedMonogramFallback = false;
            Bitmap master = ExtractHighResMaster(cleanTarget, fastResolved, ramKey, directExists, isDir, out dominant, out hasDominant, out usedMonogramFallback);

            if (master == null)
            {
                master = CreateMonogramMaster(cleanTarget, out dominant);
                hasDominant = true;
                usedMonogramFallback = true;
            }

            // Save extracted master icon to disk cache atomically.
            // Skip persisting transient monogram fallbacks for virtual/missing targets (e.g., UWP during early boot)
            // so a future session can retry Shell extraction once ready.
            bool shouldPersist = (master != null) && (!usedMonogramFallback || (directExists && !isDir));
            if (shouldPersist)
            {
                TrySaveBitmapToDiskCache(diskPngPath, master);
            }

            bool pinned = ramKey.StartsWith(RecycleBinTarget, StringComparison.Ordinal);
            return StoreRamEntry(ramKey, master, dominant, hasDominant, pinned);
        }

        private static string ResolveNonComPath(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";

            if (t.Equals("spotify:", StringComparison.OrdinalIgnoreCase))
            {
                string sp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spotify\\Spotify.exe");
                if (FastFileExists(sp)) return sp;
                string spLocal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps\\Spotify.exe");
                if (FastFileExists(spLocal)) return spLocal;
                string spLocal2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spotify\\Spotify.exe");
                if (FastFileExists(spLocal2)) return spLocal2;
                return t;
            }

            if (t.IndexOf('\\') >= 0 || t.IndexOf('/') >= 0 || t.IndexOf(':') >= 0) return t;

            string[] candidates = t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? new string[] { t }
                : new string[] { t, t + ".exe" };

            string[] dirs = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft\\Edge\\Application"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft\\Edge\\Application")
            };

            for (int c = 0; c < candidates.Length; c++)
            {
                string name = candidates[c];
                for (int d = 0; d < dirs.Length; d++)
                {
                    string dir = dirs[d];
                    if (string.IsNullOrEmpty(dir)) continue;
                    string cand = Path.Combine(dir, name);
                    if (FastFileExists(cand)) return cand;
                }
            }

            try
            {
                for (int c = 0; c < candidates.Length; c++)
                {
                    string name = candidates[c];
                    string[] regRoots = new string[]
                    {
                        @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + name,
                        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\" + name
                    };
                    for (int r = 0; r < regRoots.Length; r++)
                    {
                        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(regRoots[r]) ?? Registry.LocalMachine.OpenSubKey(regRoots[r]))
                        {
                            if (k == null) continue;
                            string val = Convert.ToString(k.GetValue("") ?? "").Trim().Trim('"');
                            if (val.IndexOf('%') >= 0)
                            {
                                try { val = Environment.ExpandEnvironmentVariables(val).Trim().Trim('"'); }
                                catch { }
                            }
                            if (!string.IsNullOrEmpty(val) && FastFileExists(val)) return val;
                        }
                    }
                }
            }
            catch { }

            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    string[] parts = pathEnv.Split(';');
                    for (int i = 0; i < parts.Length; i++)
                    {
                        string dir = parts[i].Trim().Trim('"');
                        if (string.IsNullOrEmpty(dir)) continue;
                        for (int c = 0; c < candidates.Length; c++)
                        {
                            string cand = Path.Combine(dir, candidates[c]);
                            if (FastFileExists(cand)) return cand;
                        }
                    }
                }
            }
            catch { }

            return t;
        }

        private static string BuildDiskHashInput(string ramKey, string resolvedPath, long writeTicks)
        {
            StringBuilder sb = new StringBuilder(128);
            sb.Append("v2|");
            sb.Append(ramKey);
            if (!string.IsNullOrEmpty(resolvedPath))
            {
                string normResolved = resolvedPath.ToLowerInvariant();
                if (!normResolved.Equals(ramKey, StringComparison.Ordinal))
                {
                    sb.Append('|');
                    sb.Append(normResolved);
                }
            }
            if (writeTicks != 0L)
            {
                sb.Append("|w:");
                sb.Append(writeTicks.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static string GetDiskCacheFilePath(string hashInput)
        {
            ulong hash = ComputeFnv1a64(hashInput);
            return Path.Combine(_diskCacheDir, hash.ToString("x16", CultureInfo.InvariantCulture) + ".png");
        }

        private static ulong ComputeFnv1a64(string text)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;
            if (string.IsNullOrEmpty(text)) return hash;

            byte[] bytes = Encoding.UTF8.GetBytes(text);
            for (int i = 0; i < bytes.Length; i++)
            {
                hash ^= bytes[i];
                hash *= prime;
            }
            return hash;
        }

        private static void EnsureDiskCacheDirectory()
        {
            if (Thread.VolatileRead(ref _diskDirEnsured) != 0) return;
            try
            {
                if (!Directory.Exists(_diskCacheDir))
                {
                    Directory.CreateDirectory(_diskCacheDir);
                }
                Interlocked.Exchange(ref _diskDirEnsured, 1);
            }
            catch { }
        }

        private static Bitmap TryLoadBitmapFromDiskCache(string path, out Color dominantColor, out bool hasDominantColor)
        {
            dominantColor = Color.Empty;
            hasDominantColor = false;
            try
            {
                if (!FastFileExists(path)) return null;
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes == null || bytes.Length < 32) return null;

                using (MemoryStream ms = new MemoryStream(bytes, false))
                using (Image img = Image.FromStream(ms, false, false))
                {
                    if (img == null || img.Width <= 0 || img.Height <= 0) return null;

                    Bitmap decoded = img as Bitmap;
                    if (decoded != null && decoded.Width == MasterSize && decoded.Height == MasterSize)
                    {
                        // Fast fused path: single LockBits read -> dominant color + premultiply -> Format32bppPArgb (zero Graphics!)
                        int stride = MasterSize * 4;
                        byte[] buf = new byte[stride * MasterSize];
                        BitmapData srcData = decoded.LockBits(new Rectangle(0, 0, MasterSize, MasterSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                        try
                        {
                            if (srcData.Stride == stride)
                            {
                                Marshal.Copy(srcData.Scan0, buf, 0, buf.Length);
                            }
                            else
                            {
                                for (int y = 0; y < MasterSize; y++)
                                {
                                    IntPtr srcRow = new IntPtr(srcData.Scan0.ToInt64() + (long)y * srcData.Stride);
                                    Marshal.Copy(srcRow, buf, y * stride, stride);
                                }
                            }
                        }
                        finally
                        {
                            decoded.UnlockBits(srcData);
                        }

                        hasDominantColor = ComputeDominantColorFromArgbBuffer(buf, MasterSize, MasterSize, stride, out dominantColor);

                        // Premultiply RGB by Alpha in-place for fastest GDI+ Format32bppPArgb compositing
                        for (int i = 0; i < buf.Length; i += 4)
                        {
                            byte a = buf[i + 3];
                            if (a == 255) continue;
                            if (a == 0)
                            {
                                buf[i] = 0;
                                buf[i + 1] = 0;
                                buf[i + 2] = 0;
                            }
                            else
                            {
                                buf[i] = (byte)((buf[i] * a + 127) / 255);
                                buf[i + 1] = (byte)((buf[i + 1] * a + 127) / 255);
                                buf[i + 2] = (byte)((buf[i + 2] * a + 127) / 255);
                            }
                        }

                        Bitmap masterFast = new Bitmap(MasterSize, MasterSize, PixelFormat.Format32bppPArgb);
                        BitmapData dstData = masterFast.LockBits(new Rectangle(0, 0, MasterSize, MasterSize), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                        try
                        {
                            if (dstData.Stride == stride)
                            {
                                Marshal.Copy(buf, 0, dstData.Scan0, buf.Length);
                            }
                            else
                            {
                                for (int y = 0; y < MasterSize; y++)
                                {
                                    IntPtr dstRow = new IntPtr(dstData.Scan0.ToInt64() + (long)y * dstData.Stride);
                                    Marshal.Copy(buf, y * stride, dstRow, stride);
                                }
                            }
                        }
                        finally
                        {
                            masterFast.UnlockBits(dstData);
                        }
                        return masterFast;
                    }

                    // Fallback resize path if an older cached PNG had different dimensions
                    Bitmap master = new Bitmap(MasterSize, MasterSize, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(master))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(img, 0, 0, MasterSize, MasterSize);
                    }
                    hasDominantColor = ComputeDominantColorFast(master, out dominantColor);
                    return master;
                }
            }
            catch
            {
                try { File.Delete(path); }
                catch { }
                return null;
            }
        }

        private static void TrySaveBitmapToDiskCache(string path, Bitmap bmp)
        {
            if (bmp == null || string.IsNullOrEmpty(path)) return;
            string tmpPath = null;
            try
            {
                EnsureDiskCacheDirectory();
                tmpPath = path + "." + Thread.CurrentThread.ManagedThreadId.ToString(CultureInfo.InvariantCulture) + ".tmp";

                // Clone pixel bytes into a clean temporary bitmap or lock via MemoryStream to avoid concurrent GDI+ draw lock!
                byte[] pngBytes;
                using (Bitmap copy = CloneToArgbBitmap(bmp))
                using (MemoryStream ms = new MemoryStream())
                {
                    copy.Save(ms, ImageFormat.Png);
                    pngBytes = ms.ToArray();
                }

                File.WriteAllBytes(tmpPath, pngBytes);
                if (FastFileExists(path))
                {
                    try { File.Delete(path); }
                    catch { }
                }
                File.Move(tmpPath, path);
                tmpPath = null;
            }
            catch
            {
                if (tmpPath != null)
                {
                    try { File.Delete(tmpPath); }
                    catch { }
                }
            }
        }

        private static IconEntry StoreRamEntry(string ramKey, Bitmap bmp, Color dominantColor, bool hasDominant, bool pinned)
        {
            IconEntry newEntry = new IconEntry
            {
                Bitmap = bmp,
                DominantColor = dominantColor,
                HasDominantColor = hasDominant,
                LastAccessTick = Stopwatch.GetTimestamp(),
                Pinned = pinned
            };

            IconEntry previous = null;
            _ramCache.AddOrUpdate(
                ramKey,
                newEntry,
                delegate(string k, IconEntry old)
                {
                    previous = old;
                    return newEntry;
                });

            if (previous != null && previous.Bitmap != null && !ReferenceEquals(previous.Bitmap, bmp))
            {
                RetireBitmap(previous.Bitmap);
            }

            if (_ramCache.Count > MaxRamEntries)
            {
                EvictLruEntries();
            }

            return newEntry;
        }

        private static void EvictLruEntries()
        {
            if (Interlocked.CompareExchange(ref _evicting, 1, 0) != 0) return;
            try
            {
                KeyValuePair<string, IconEntry>[] snapshot = _ramCache.ToArray();
                if (snapshot.Length <= MaxRamEntries) return;

                List<KeyValuePair<string, long>> candidates = new List<KeyValuePair<string, long>>(snapshot.Length);
                for (int i = 0; i < snapshot.Length; i++)
                {
                    IconEntry e = snapshot[i].Value;
                    if (e == null || e.Pinned) continue;
                    candidates.Add(new KeyValuePair<string, long>(snapshot[i].Key, Interlocked.Read(ref e.LastAccessTick)));
                }

                candidates.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b)
                {
                    return a.Value.CompareTo(b.Value);
                });

                int overflow = snapshot.Length - MaxRamEntries;
                int toEvict = Math.Max(EvictBatchSize, overflow + EvictBatchSize);
                if (toEvict > candidates.Count) toEvict = candidates.Count;

                for (int i = 0; i < toEvict; i++)
                {
                    IconEntry removed;
                    if (_ramCache.TryRemove(candidates[i].Key, out removed) && removed != null && removed.Bitmap != null)
                    {
                        RetireBitmap(removed.Bitmap);
                    }
                }

                DrainRetiredBitmaps(false);
                ScheduleRetiredCleanup();
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _evicting, 0);
            }
        }

        private static void TrimMonogramCache()
        {
            if (Interlocked.CompareExchange(ref _monogramEvicting, 1, 0) != 0) return;
            try
            {
                KeyValuePair<string, Bitmap>[] snap = _monogramCache.ToArray();
                if (snap.Length <= MaxMonogramEntries) return;
                int removeCount = Math.Min(24, snap.Length - MaxMonogramEntries + 16);
                for (int i = 0; i < removeCount; i++)
                {
                    Bitmap removed;
                    if (_monogramCache.TryRemove(snap[i].Key, out removed) && removed != null)
                    {
                        RetireBitmap(removed);
                    }
                }
                DrainRetiredBitmaps(false);
                ScheduleRetiredCleanup();
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _monogramEvicting, 0);
            }
        }

        private static void RetireBitmap(Bitmap bmp)
        {
            if (bmp == null) return;
            _retiredQueue.Enqueue(new RetiredBitmap
            {
                Bitmap = bmp,
                RetiredTimestamp = Stopwatch.GetTimestamp()
            });
            ScheduleRetiredCleanup();
        }

        private static void ScheduleRetiredCleanup()
        {
            lock (_retireTimerLock)
            {
                int dueMs = (DeferredDisposeSeconds + 1) * 1000;
                if (_retireTimer == null)
                {
                    _retireTimer = new Timer(OnRetireTimerTick, null, dueMs, Timeout.Infinite);
                }
                else
                {
                    try { _retireTimer.Change(dueMs, Timeout.Infinite); }
                    catch { }
                }
            }
        }

        private static void OnRetireTimerTick(object state)
        {
            DrainRetiredBitmaps(false);
            if (!_retiredQueue.IsEmpty)
            {
                ScheduleRetiredCleanup();
            }
        }

        private static void DrainRetiredBitmaps(bool forceAll)
        {
            long now = Stopwatch.GetTimestamp();
            int maxIterations = _retiredQueue.Count + 4;
            int count = 0;

            while (count < maxIterations)
            {
                RetiredBitmap head;
                if (!_retiredQueue.TryPeek(out head)) break;

                if (!forceAll && (now - head.RetiredTimestamp) < _deferredDisposeTicks)
                {
                    break;
                }

                RetiredBitmap item;
                if (_retiredQueue.TryDequeue(out item) && item != null && item.Bitmap != null)
                {
                    try { item.Bitmap.Dispose(); }
                    catch { }
                }
                count++;
            }
        }

        // =====================================================================
        // RECYCLE BIN 4-SECOND ASYNC CACHED PROBE
        // =====================================================================

        private static void TriggerRecycleBinRefreshAsync()
        {
            if (Interlocked.CompareExchange(ref _recycleBinUpdating, 1, 0) != 0) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool isEmpty = QueryRecycleBinEmptyNative();
                    bool previous = _recycleBinEmpty;
                    bool hadInit = Interlocked.Exchange(ref _recycleBinInitialized, 1) != 0;
                    _recycleBinEmpty = isEmpty;
                    Interlocked.Exchange(ref _recycleBinLastCheckTicks, Stopwatch.GetTimestamp());

                    if (hadInit && previous != isEmpty)
                    {
                        Action handlers = RecycleBinStateChanged;
                        if (handlers != null)
                        {
                            try { handlers(); }
                            catch { }
                        }
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _recycleBinUpdating, 0);
                }
            });
        }

        private static bool QueryRecycleBinEmptyNative()
        {
            try
            {
                if (IntPtr.Size == 8)
                {
                    SHQUERYRBINFO64 info64 = new SHQUERYRBINFO64();
                    info64.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO64));
                    if (SHQueryRecycleBin64(null, ref info64) == 0)
                    {
                        return info64.i64NumItems == 0L;
                    }
                }
                else
                {
                    SHQUERYRBINFO32 info32 = new SHQUERYRBINFO32();
                    info32.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO32));
                    if (SHQueryRecycleBin32(null, ref info32) == 0)
                    {
                        return info32.i64NumItems == 0L;
                    }
                }
            }
            catch { }
            return true;
        }

        // =====================================================================
        // STUDIO-GRADE HD ICON EXTRACTION WATERFALL
        // =====================================================================

        private static Bitmap ExtractHighResMaster(
            string cleanTarget,
            string fastResolved,
            string ramKey,
            bool directExists,
            bool isDir,
            out Color dominantColor,
            out bool hasDominantColor,
            out bool usedMonogramFallback)
        {
            dominantColor = Color.Empty;
            hasDominantColor = false;
            usedMonogramFallback = false;

            Bitmap raw = null;
            bool allowBlankSheetReplace = false;
            bool applySquircleIfOpaque = false;

            try
            {
                // 1. Recycle Bin
                if (ramKey.StartsWith(RecycleBinTarget, StringComparison.Ordinal))
                {
                    bool isEmpty = ramKey.EndsWith("|empty", StringComparison.Ordinal);
                    raw = ExtractRecycleBinIcon(isEmpty);
                }
                // 2. UWP / Store App (uwp:<AUMID>)
                else if (cleanTarget.StartsWith("uwp:", StringComparison.OrdinalIgnoreCase))
                {
                    allowBlankSheetReplace = true;
                    string aumid = cleanTarget.Substring(4).Trim();
                    if (!string.IsNullOrEmpty(aumid))
                    {
                        raw = ExtractShellItemImage("shell:AppsFolder\\" + aumid, 256);
                    }
                }
                // 3. Other shell: namespace targets
                else if (cleanTarget.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
                {
                    raw = ExtractShellItemImage(cleanTarget, 256);
                }
                // 4. .url Internet / Steam Game Shortcut
                else if (directExists && !isDir && fastResolved.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
                {
                    allowBlankSheetReplace = true;
                    raw = ExtractUrlShortcutIcon(fastResolved, out applySquircleIfOpaque);
                }
                // 5. .lnk Windows Shortcut
                else if (directExists && !isDir && fastResolved.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    raw = ExtractLnkShortcutIcon(fastResolved, out allowBlankSheetReplace, out applySquircleIfOpaque);
                }
                // 6. Direct .ico file
                else if (directExists && !isDir && fastResolved.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                {
                    raw = LoadHighestResIcoFile(fastResolved);
                    if (raw == null) raw = ExtractShellFileIcon(fastResolved, false, true);
                }
                // 7. Direct raster image file (.png / .jpg / .bmp)
                else if (directExists && !isDir && IsRasterImageExtension(fastResolved))
                {
                    raw = LoadRasterImageFile(fastResolved);
                    applySquircleIfOpaque = true;
                }
                // 8. Existing folder
                else if (directExists && isDir)
                {
                    allowBlankSheetReplace = false;
                    raw = ExtractShellItemImage(fastResolved, 256);
                    if (raw == null) raw = ExtractShellFileIcon(fastResolved, true, true);
                }
                // 9. Existing .exe or general file
                else if (directExists && !isDir)
                {
                    allowBlankSheetReplace = IsAppTargetForBlankSheetCheck(cleanTarget, fastResolved);
                    raw = ExtractGeneralFileIcon(fastResolved);
                }
                // 10. Non-file URI/protocol or fallback target
                else
                {
                    allowBlankSheetReplace = IsAppTargetForBlankSheetCheck(cleanTarget, fastResolved);
                    if (fastResolved.IndexOf("://", StringComparison.Ordinal) > 0 || fastResolved.EndsWith(":", StringComparison.Ordinal))
                    {
                        raw = ExtractShellItemImage(fastResolved, 256);
                    }
                    else if (!string.IsNullOrEmpty(fastResolved))
                    {
                        raw = ExtractShellFileIcon(fastResolved, false, false);
                    }
                }

                if (raw == null)
                {
                    usedMonogramFallback = true;
                    hasDominantColor = true;
                    return CreateMonogramMaster(cleanTarget, out dominantColor);
                }

                // Single-pass LockBits optical analysis (bounds, blank-sheet check, dominant HSV color)
                AnalysisResult analysis = AnalyzeBitmapSinglePass(raw, allowBlankSheetReplace);

                if (!analysis.HasVisibleContent || (allowBlankSheetReplace && analysis.IsBlankWhiteSheet))
                {
                    usedMonogramFallback = true;
                    hasDominantColor = true;
                    return CreateMonogramMaster(cleanTarget, out dominantColor);
                }

                dominantColor = analysis.DominantColor;
                hasDominantColor = analysis.HasDominantColor;

                bool roundOpaqueCorners = applySquircleIfOpaque && analysis.HasOpaqueCorners;
                return NormalizeToMasterCanvas(raw, analysis, roundOpaqueCorners);
            }
            finally
            {
                if (raw != null)
                {
                    try { raw.Dispose(); }
                    catch { }
                }
            }
        }

        private static bool IsAppTargetForBlankSheetCheck(string originalTarget, string resolvedPath)
        {
            if (string.IsNullOrEmpty(originalTarget)) return false;

            if (originalTarget.StartsWith("uwp:", StringComparison.OrdinalIgnoreCase)) return true;

            string checkPath = !string.IsNullOrEmpty(resolvedPath) ? resolvedPath : originalTarget;
            string ext = "";
            try { ext = Path.GetExtension(checkPath) ?? ""; }
            catch { }

            if (!string.IsNullOrEmpty(ext))
            {
                if (_documentExtensions.Contains(ext)) return false;
                if (ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".url", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".appref-ms", StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".msc", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return false;
            }

            // Protocol or bare app command (e.g. spotify:)
            if (originalTarget.EndsWith(":", StringComparison.Ordinal) ||
                originalTarget.IndexOf("://", StringComparison.Ordinal) > 0)
            {
                return true;
            }

            return false;
        }

        private static bool IsRasterImageExtension(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
        }

        private static Bitmap ExtractRecycleBinIcon(bool isEmpty)
        {
            uint siid = isEmpty ? 31u : 32u; // SIID_RECYCLER : SIID_RECYCLERFULL
            SHSTOCKICONINFO sii = new SHSTOCKICONINFO();
            sii.cbSize = (uint)Marshal.SizeOf(typeof(SHSTOCKICONINFO));

            if (SHGetStockIconInfo(siid, 0x000004000u /* SHGSI_SYSICONINDEX */, ref sii) == 0)
            {
                Bitmap bmp = ExtractFromSystemImageList(sii.iSysImageIndex);
                if (bmp != null) return bmp;
            }

            sii = new SHSTOCKICONINFO();
            sii.cbSize = (uint)Marshal.SizeOf(typeof(SHSTOCKICONINFO));
            if (SHGetStockIconInfo(siid, 0x000000100u /* SHGSI_ICON | SHGSI_LARGEICON */, ref sii) == 0 && sii.hIcon != IntPtr.Zero)
            {
                try { return HIconToArgbBitmap(sii.hIcon); }
                finally { DestroyIcon(sii.hIcon); }
            }

            return ExtractShellItemImage("shell:RecycleBinFolder", 256);
        }

        private static Bitmap ExtractUrlShortcutIcon(string urlFilePath, out bool applySquircleIfOpaque)
        {
            applySquircleIfOpaque = false;
            UrlDetails info;
            if (TryReadUrlShortcut(urlFilePath, out info))
            {
                string iconPath = ResolveUrlIconPath(info);
                if (!string.IsNullOrEmpty(iconPath) && FastFileExists(iconPath))
                {
                    if (iconPath.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        Bitmap icoBmp = LoadHighestResIcoFile(iconPath);
                        if (icoBmp != null) return icoBmp;
                    }
                    else if (IsRasterImageExtension(iconPath))
                    {
                        Bitmap imgBmp = LoadRasterImageFile(iconPath);
                        if (imgBmp != null)
                        {
                            applySquircleIfOpaque = true;
                            return imgBmp;
                        }
                    }
                    else if (iconPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                             iconPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    {
                        Bitmap exeBmp = ExtractIconByIndex(iconPath, info.IconIndex);
                        if (exeBmp != null) return exeBmp;
                        exeBmp = ExtractGeneralFileIcon(iconPath);
                        if (exeBmp != null) return exeBmp;
                    }
                    else
                    {
                        Bitmap anyBmp = ExtractGeneralFileIcon(iconPath);
                        if (anyBmp != null) return anyBmp;
                    }
                }
            }

            // Fallback to Windows shell extraction for the .url file itself
            Bitmap shellBmp = ExtractShellItemImage(urlFilePath, 256);
            if (shellBmp != null) return shellBmp;
            return ExtractShellFileIcon(urlFilePath, false, true);
        }

        private static Bitmap ExtractLnkShortcutIcon(string lnkPath, out bool allowBlankSheetReplace, out bool applySquircleIfOpaque)
        {
            allowBlankSheetReplace = true;
            applySquircleIfOpaque = false;

            ShortcutDetails lnk;
            if (TryReadShortcut(lnkPath, out lnk))
            {
                // 1. Explicit custom IconLocation defined on the .lnk (Discord, Electron apps, games, etc.)
                if (!string.IsNullOrEmpty(lnk.IconLocation) && FastFileExists(lnk.IconLocation))
                {
                    Bitmap fromLoc = ExtractFromIconSource(lnk.IconLocation, lnk.IconIndex, out applySquircleIfOpaque);
                    if (fromLoc != null) return fromLoc;
                }

                // 2. Target path of the .lnk (avoids Windows shortcut arrow overlay!)
                if (!string.IsNullOrEmpty(lnk.TargetPath))
                {
                    bool targetIsDir;
                    long dummyTicks;
                    if (TryStatPath(lnk.TargetPath, out targetIsDir, out dummyTicks))
                    {
                        if (targetIsDir)
                        {
                            allowBlankSheetReplace = false;
                            Bitmap dirBmp = ExtractShellItemImage(lnk.TargetPath, 256);
                            if (dirBmp == null) dirBmp = ExtractShellFileIcon(lnk.TargetPath, true, true);
                            if (dirBmp != null) return dirBmp;
                        }
                        else if (lnk.TargetPath.EndsWith(".url", StringComparison.OrdinalIgnoreCase))
                        {
                            Bitmap urlBmp = ExtractUrlShortcutIcon(lnk.TargetPath, out applySquircleIfOpaque);
                            if (urlBmp != null) return urlBmp;
                        }
                        else
                        {
                            allowBlankSheetReplace = IsAppTargetForBlankSheetCheck(lnk.TargetPath, lnk.TargetPath);
                            Bitmap tgtBmp = ExtractGeneralFileIcon(lnk.TargetPath);
                            if (tgtBmp != null) return tgtBmp;
                        }
                    }
                }
            }

            // 3. Fallback directly to IShellItemImageFactory / SHIL on the .lnk (handles MSI/UWP shortcuts)
            Bitmap bmp = ExtractShellItemImage(lnkPath, 256);
            if (bmp != null) return bmp;
            return ExtractShellFileIcon(lnkPath, false, true);
        }

        private static Bitmap ExtractFromIconSource(string path, int iconIndex, out bool applySquircleIfOpaque)
        {
            applySquircleIfOpaque = false;
            if (string.IsNullOrEmpty(path) || !FastFileExists(path)) return null;

            if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
            {
                return LoadHighestResIcoFile(path);
            }
            if (IsRasterImageExtension(path))
            {
                applySquircleIfOpaque = true;
                return LoadRasterImageFile(path);
            }
            if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".mun", StringComparison.OrdinalIgnoreCase))
            {
                Bitmap indexed = ExtractIconByIndex(path, iconIndex);
                if (indexed != null) return indexed;
                if (iconIndex == 0) return ExtractGeneralFileIcon(path);
            }
            return ExtractShellFileIcon(path, false, true);
        }

        private static Bitmap ExtractGeneralFileIcon(string path)
        {
            // 0. WindowsApps 0-byte App Execution Alias (e.g. wt.exe, Store Spotify, Store Python):
            // Read IO_REPARSE_TAG_APPEXECLINK to obtain its real AUMID and fetch the crisp native MSIX icon!
            if (path.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string aumid = TryReadAppExecLinkAumid(path);
                if (!string.IsNullOrEmpty(aumid))
                {
                    Bitmap uwpBmp = ExtractShellItemImage("shell:AppsFolder\\" + aumid, 256);
                    if (uwpBmp != null) return uwpBmp;
                }
            }

            // 1. IShellItemImageFactory (256x256, handles high-DPI EXEs, docs, shell extensions)
            Bitmap best = ExtractShellItemImage(path, 256);
            int bestSize = MeasureVisibleSpan(best);
            if (best != null && bestSize >= 96)
            {
                return best;
            }

            // 2. For .exe/.dll, try PrivateExtractIconsW at 256 -> 128 to see if embedded resource is sharper
            if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                Bitmap resBmp = ExtractIconByIndex(path, 0);
                int resSpan = MeasureVisibleSpan(resBmp);
                if (resBmp != null && resSpan > bestSize)
                {
                    if (best != null) best.Dispose();
                    best = resBmp;
                    bestSize = resSpan;
                    if (bestSize >= 96) return best;
                }
                else if (resBmp != null)
                {
                    resBmp.Dispose();
                }
            }

            // 3. System Image List (SHIL_JUMBO 256 -> SHIL_EXTRALARGE 48)
            Bitmap shilBmp = ExtractShellFileIcon(path, false, true);
            int shilSpan = MeasureVisibleSpan(shilBmp);
            if (shilBmp != null && shilSpan > bestSize)
            {
                if (best != null) best.Dispose();
                best = shilBmp;
            }
            else if (shilBmp != null)
            {
                shilBmp.Dispose();
            }

            return best;
        }

        private static int MeasureVisibleSpan(Bitmap bmp)
        {
            if (bmp == null) return 0;
            AnalysisResult res = AnalyzeBitmapSinglePass(bmp, false);
            if (!res.HasVisibleContent) return 0;
            return Math.Max(res.MaxX - res.MinX + 1, res.MaxY - res.MinY + 1);
        }

        // =====================================================================
        // .LNK & .URL / STEAM GAME ICON RESOLVERS
        // =====================================================================

        private static bool TryReadShortcut(string lnkPath, out ShortcutDetails details)
        {
            details = new ShortcutDetails();
            IShellLinkW link = null;
            bool comInit = false;
            try
            {
                int coHr = CoInitializeEx(IntPtr.Zero, COINIT_MULTITHREADED);
                comInit = (coHr == 0 || coHr == 1);

                Type shellLinkType = Type.GetTypeFromCLSID(CLSID_ShellLink);
                if (shellLinkType == null) return false;
                link = (IShellLinkW)Activator.CreateInstance(shellLinkType);
                if (link == null) return false;

                IPersistFile pf = (IPersistFile)link;
                pf.Load(lnkPath, 0); // STGM_READ

                StringBuilder pathBuf = new StringBuilder(1024);
                int hrPath = link.GetPath(pathBuf, pathBuf.Capacity, IntPtr.Zero, 4u /* SLGP_RAWPATH */);
                string targetPath = pathBuf.ToString().Trim().Trim('"');
                if (hrPath != 0 || string.IsNullOrEmpty(targetPath))
                {
                    pathBuf.Length = 0;
                    link.GetPath(pathBuf, pathBuf.Capacity, IntPtr.Zero, 0u);
                    targetPath = pathBuf.ToString().Trim().Trim('"');
                }
                if (!string.IsNullOrEmpty(targetPath) && targetPath.IndexOf('%') >= 0)
                {
                    try { targetPath = Environment.ExpandEnvironmentVariables(targetPath).Trim().Trim('"'); }
                    catch { }
                }

                StringBuilder iconBuf = new StringBuilder(1024);
                int iconIndex;
                link.GetIconLocation(iconBuf, iconBuf.Capacity, out iconIndex);
                string iconLoc = iconBuf.ToString().Trim().Trim('"');
                if (!string.IsNullOrEmpty(iconLoc) && iconLoc.IndexOf('%') >= 0)
                {
                    try { iconLoc = Environment.ExpandEnvironmentVariables(iconLoc).Trim().Trim('"'); }
                    catch { }
                }

                details.TargetPath = targetPath;
                details.IconLocation = iconLoc;
                details.IconIndex = iconIndex;
                return !string.IsNullOrEmpty(targetPath) || !string.IsNullOrEmpty(iconLoc);
            }
            catch
            {
                return false;
            }
            finally
            {
                if (link != null)
                {
                    try { Marshal.ReleaseComObject(link); }
                    catch { }
                }
                if (comInit)
                {
                    try { CoUninitialize(); }
                    catch { }
                }
            }
        }

        private static bool TryReadUrlShortcut(string urlPath, out UrlDetails details)
        {
            details = new UrlDetails();
            try
            {
                string[] lines = File.ReadAllLines(urlPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string trimmed = line.Trim();

                    if (trimmed.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                    {
                        details.Url = trimmed.Substring(4).Trim().Trim('"');
                        details.SteamAppId = ExtractSteamAppId(details.Url);
                    }
                    else if (trimmed.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase))
                    {
                        string rawIcon = trimmed.Substring(9).Trim().Trim('"');
                        if (rawIcon.IndexOf('%') >= 0)
                        {
                            try { rawIcon = Environment.ExpandEnvironmentVariables(rawIcon).Trim().Trim('"'); }
                            catch { }
                        }
                        details.IconFile = rawIcon;
                    }
                    else if (trimmed.StartsWith("IconIndex=", StringComparison.OrdinalIgnoreCase))
                    {
                        int idx;
                        if (int.TryParse(trimmed.Substring(10).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx))
                        {
                            details.IconIndex = idx;
                        }
                    }
                }
                return !string.IsNullOrEmpty(details.Url) || !string.IsNullOrEmpty(details.IconFile);
            }
            catch
            {
                return false;
            }
        }

        private static string ExtractSteamAppId(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            string lower = url.Trim().ToLowerInvariant();
            string[] prefixes = new string[]
            {
                "steam://rungameid/",
                "steam://run/",
                "steam://launch/"
            };

            for (int i = 0; i < prefixes.Length; i++)
            {
                if (lower.StartsWith(prefixes[i], StringComparison.Ordinal))
                {
                    string rest = lower.Substring(prefixes[i].Length);
                    StringBuilder digits = new StringBuilder(16);
                    for (int j = 0; j < rest.Length; j++)
                    {
                        char ch = rest[j];
                        if (ch >= '0' && ch <= '9') digits.Append(ch);
                        else break;
                    }
                    if (digits.Length > 0) return digits.ToString();
                }
            }
            return "";
        }

        private static string GetSteamInstallPath()
        {
            if (Thread.VolatileRead(ref _steamPathChecked) != 0) return _cachedSteamPath;

            string found = "";
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null)
                    {
                        string p = Convert.ToString(k.GetValue("SteamPath") ?? "").Trim().Trim('"').Replace('/', '\\');
                        if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) found = p;
                    }
                }
            }
            catch { }

            if (string.IsNullOrEmpty(found))
            {
                string[] regKeys = new string[]
                {
                    @"SOFTWARE\WOW6432Node\Valve\Steam",
                    @"SOFTWARE\Valve\Steam"
                };
                for (int i = 0; i < regKeys.Length; i++)
                {
                    try
                    {
                        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(regKeys[i]))
                        {
                            if (k == null) continue;
                            string p = Convert.ToString(k.GetValue("InstallPath") ?? "").Trim().Trim('"').Replace('/', '\\');
                            if (!string.IsNullOrEmpty(p) && Directory.Exists(p))
                            {
                                found = p;
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }

            if (string.IsNullOrEmpty(found))
            {
                string[] fallbacks = new string[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"),
                    @"C:\Steam"
                };
                for (int i = 0; i < fallbacks.Length; i++)
                {
                    if (!string.IsNullOrEmpty(fallbacks[i]) && Directory.Exists(fallbacks[i]))
                    {
                        found = fallbacks[i];
                        break;
                    }
                }
            }

            _cachedSteamPath = found;
            Interlocked.Exchange(ref _steamPathChecked, 1);
            return found;
        }

        private static string ResolveUrlIconPath(UrlDetails info)
        {
            bool isGenericSteamExe = !string.IsNullOrEmpty(info.IconFile) &&
                Path.GetFileName(info.IconFile).Equals("steam.exe", StringComparison.OrdinalIgnoreCase);

            // 1. Direct IconFile from the .url (when present and not a generic steam.exe fallback)
            if (!string.IsNullOrEmpty(info.IconFile) && !isGenericSteamExe && FastFileExists(info.IconFile))
            {
                return info.IconFile;
            }

            // 2. Steam game HD icon lookup (appcache\librarycache & steam\games)
            if (!string.IsNullOrEmpty(info.SteamAppId))
            {
                string steamRoot = GetSteamInstallPath();
                if (!string.IsNullOrEmpty(steamRoot))
                {
                    // 2a. If IconFile pointed to a moved Steam install's steam\games\<sha>.ico, check current Steam install
                    if (!string.IsNullOrEmpty(info.IconFile) && info.IconFile.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        string fname = Path.GetFileName(info.IconFile);
                        if (!string.IsNullOrEmpty(fname))
                        {
                            string relocated = Path.Combine(Path.Combine(Path.Combine(steamRoot, "steam"), "games"), fname);
                            if (FastFileExists(relocated)) return relocated;
                        }
                    }

                    // 2b. Classic Steam librarycache\<appId>_icon.jpg / .png / .ico
                    string libCache = Path.Combine(Path.Combine(steamRoot, "appcache"), "librarycache");
                    string[] directCandidates = new string[]
                    {
                        Path.Combine(libCache, info.SteamAppId + "_icon.png"),
                        Path.Combine(libCache, info.SteamAppId + "_icon.jpg"),
                        Path.Combine(libCache, info.SteamAppId + "_icon.ico"),
                        Path.Combine(Path.Combine(Path.Combine(steamRoot, "steam"), "games"), info.SteamAppId + ".ico")
                    };
                    for (int i = 0; i < directCandidates.Length; i++)
                    {
                        if (FastFileExists(directCandidates[i])) return directCandidates[i];
                    }

                    // 2c. Modern Steam 2024/2025 per-appId subdirectory: appcache\librarycache\<appId>\
                    string appSubDir = Path.Combine(libCache, info.SteamAppId);
                    if (Directory.Exists(appSubDir))
                    {
                        string subBest = FindSteamSubdirGameIcon(appSubDir);
                        if (!string.IsNullOrEmpty(subBest)) return subBest;
                    }
                }
            }

            // 3. Fallback to IconFile even if it was steam.exe
            if (!string.IsNullOrEmpty(info.IconFile) && FastFileExists(info.IconFile))
            {
                return info.IconFile;
            }

            return "";
        }

        private static string FindSteamSubdirGameIcon(string appSubDir)
        {
            try
            {
                string[] files = Directory.GetFiles(appSubDir);
                string fallbackSquare = "";

                for (int i = 0; i < files.Length; i++)
                {
                    string f = files[i];
                    string name = Path.GetFileName(f).ToLowerInvariant();

                    if (name.EndsWith(".ico", StringComparison.Ordinal)) return f;
                    if ((name.IndexOf("icon", StringComparison.Ordinal) >= 0) &&
                        (name.EndsWith(".png", StringComparison.Ordinal) || name.EndsWith(".jpg", StringComparison.Ordinal)))
                    {
                        return f;
                    }

                    // Skip wide banners / tall posters / text logos; Steam stores square icon as <sha1>.jpg
                    if (name.IndexOf("header", StringComparison.Ordinal) >= 0 ||
                        name.IndexOf("hero", StringComparison.Ordinal) >= 0 ||
                        name.IndexOf("capsule", StringComparison.Ordinal) >= 0 ||
                        name.IndexOf("library_", StringComparison.Ordinal) >= 0 ||
                        name.IndexOf("logo", StringComparison.Ordinal) >= 0)
                    {
                        continue;
                    }

                    if (string.IsNullOrEmpty(fallbackSquare) &&
                        (name.EndsWith(".jpg", StringComparison.Ordinal) || name.EndsWith(".png", StringComparison.Ordinal)))
                    {
                        if (IsSquareImageQuick(f))
                        {
                            fallbackSquare = f;
                        }
                    }
                }

                return fallbackSquare;
            }
            catch
            {
                return "";
            }
        }

        private static bool IsSquareImageQuick(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes == null || bytes.Length < 24) return false;
                using (MemoryStream ms = new MemoryStream(bytes, false))
                using (Image img = Image.FromStream(ms, false, false))
                {
                    if (img == null || img.Width < 16 || img.Height < 16) return false;
                    double ratio = (double)img.Width / (double)img.Height;
                    return ratio >= 0.85 && ratio <= 1.18;
                }
            }
            catch
            {
                return false;
            }
        }

        // =====================================================================
        // DIRECT HIGH-RES .ICO & RASTER IMAGE LOADERS (ZERO FILE LOCKS)
        // =====================================================================

        private static Bitmap LoadRasterImageFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes == null || bytes.Length < 16) return null;
                using (MemoryStream ms = new MemoryStream(bytes, false))
                using (Image img = Image.FromStream(ms, false, false))
                {
                    if (img == null || img.Width <= 0 || img.Height <= 0) return null;
                    int maxDim = Math.Max(img.Width, img.Height);
                    int dstW = img.Width;
                    int dstH = img.Height;
                    if (maxDim > 256)
                    {
                        double scale = 256.0 / (double)maxDim;
                        dstW = Math.Max(1, (int)Math.Round(img.Width * scale));
                        dstH = Math.Max(1, (int)Math.Round(img.Height * scale));
                    }

                    Bitmap argb = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(argb))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(img, 0, 0, dstW, dstH);
                    }
                    return argb;
                }
            }
            catch
            {
                return null;
            }
        }

        private static Bitmap LoadHighestResIcoFile(string path)
        {
            try
            {
                byte[] data = File.ReadAllBytes(path);
                if (data == null || data.Length < 22) return null;

                ushort reserved = BitConverter.ToUInt16(data, 0);
                ushort type = BitConverter.ToUInt16(data, 2);
                ushort count = BitConverter.ToUInt16(data, 4);
                if (reserved != 0 || type != 1 || count == 0 || count > 64) return null;

                int bestIdx = -1;
                int bestArea = -1;
                int bestBpp = -1;
                int bestOffset = 0;
                int bestLength = 0;
                int bestW = 0;
                int bestH = 0;

                for (int i = 0; i < count; i++)
                {
                    int entryOff = 6 + i * 16;
                    if (entryOff + 16 > data.Length) break;

                    int w = data[entryOff] == 0 ? 256 : data[entryOff];
                    int h = data[entryOff + 1] == 0 ? 256 : data[entryOff + 1];
                    int bpp = BitConverter.ToUInt16(data, entryOff + 6);
                    int bytesInRes = BitConverter.ToInt32(data, entryOff + 8);
                    int imgOffset = BitConverter.ToInt32(data, entryOff + 12);

                    if (bytesInRes <= 0 || imgOffset < 0 || imgOffset + bytesInRes > data.Length) continue;

                    int area = w * h;
                    if (area > bestArea || (area == bestArea && bpp > bestBpp))
                    {
                        bestIdx = i;
                        bestArea = area;
                        bestBpp = bpp;
                        bestOffset = imgOffset;
                        bestLength = bytesInRes;
                        bestW = w;
                        bestH = h;
                    }
                }

                if (bestIdx < 0) return null;

                // Check for embedded PNG-in-ICO (256x256 studio quality Vista+ icons)
                if (bestLength >= 8 &&
                    data[bestOffset] == 0x89 &&
                    data[bestOffset + 1] == 0x50 &&
                    data[bestOffset + 2] == 0x4E &&
                    data[bestOffset + 3] == 0x47 &&
                    data[bestOffset + 4] == 0x0D &&
                    data[bestOffset + 5] == 0x0A &&
                    data[bestOffset + 6] == 0x1A &&
                    data[bestOffset + 7] == 0x0A)
                {
                    using (MemoryStream ms = new MemoryStream(data, bestOffset, bestLength, false))
                    using (Image pngImg = Image.FromStream(ms, false, false))
                    {
                        if (pngImg != null && pngImg.Width > 0 && pngImg.Height > 0)
                        {
                            return CloneToArgbBitmap(pngImg);
                        }
                    }
                }

                // Standard DIB-in-ICO frame -> CreateIconFromResourceEx for exact 32bpp alpha fidelity
                byte[] frameBytes = new byte[bestLength];
                Buffer.BlockCopy(data, bestOffset, frameBytes, 0, bestLength);
                IntPtr hIcon = CreateIconFromResourceEx(frameBytes, (uint)bestLength, true, 0x00030000u, bestW, bestH, 0u);
                if (hIcon != IntPtr.Zero)
                {
                    try { return HIconToArgbBitmap(hIcon); }
                    finally { DestroyIcon(hIcon); }
                }

                // Fallback to managed Icon decoder
                using (MemoryStream ms = new MemoryStream(data, false))
                using (Icon ic = new Icon(ms, bestW, bestH))
                using (Bitmap raw = ic.ToBitmap())
                {
                    return CloneToArgbBitmap(raw);
                }
            }
            catch
            {
                return null;
            }
        }

        // =====================================================================
        // WIN32 SHELL & COM EXTRACTION (ZERO HANDLE / COM LEAKS)
        // =====================================================================

        /// <summary>
        /// Extracts a true Windows Shell thumbnail (video frame or photo) via IShellItemImageFactory
        /// using SIIGBF_THUMBNAILONLY (never falls back to a generic file icon) and saves as JPEG.
        /// </summary>
        public static bool TryExtractFileThumbnailJpeg(string filePath, string outJpgPath, int width, int height)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath) || string.IsNullOrEmpty(outJpgPath))
                return false;

            IShellItemImageFactory factory = null;
            IntPtr hBmp = IntPtr.Zero;
            bool comInit = false;
            try
            {
                Guid iid = IID_IShellItemImageFactory;
                int hrCreate = SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out factory);
                if (hrCreate == unchecked((int)0x800401F0))
                {
                    int coHr = CoInitializeEx(IntPtr.Zero, COINIT_MULTITHREADED);
                    comInit = (coHr == 0 || coHr == 1);
                    hrCreate = SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out factory);
                }
                if (hrCreate != 0 || factory == null) return false;

                int reqW = Math.Max(160, Math.Min(640, width));
                int reqH = Math.Max(90, Math.Min(360, height));
                NATIVE_SIZE sz = new NATIVE_SIZE { cx = reqW, cy = reqH };
                // SIIGBF_THUMBNAILONLY (0x08) | SIIGBF_BIGGERSIZEOK (0x01) = 0x09
                int hr = factory.GetImage(sz, 0x09, out hBmp);
                if (hr != 0 || hBmp == IntPtr.Zero) return false;

                // Use GDI Image.FromHbitmap for opaque video/photo thumbnails so top-down vs bottom-up
                // DIB orientation from Windows thumbnail providers is ALWAYS preserved upright!
                using (Bitmap raw = Image.FromHbitmap(hBmp))
                {
                    if (raw == null || raw.Width < 32 || raw.Height < 32) return false;
                    string dir = Path.GetDirectoryName(outJpgPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    string tmp = outJpgPath + ".tmp";
                    using (Bitmap dst = new Bitmap(reqW, reqH, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g = Graphics.FromImage(dst))
                        {
                            g.Clear(Color.FromArgb(8, 10, 20));
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            float scale = Math.Max((float)reqW / raw.Width, (float)reqH / raw.Height);
                            float dw = raw.Width * scale;
                            float dh = raw.Height * scale;
                            g.DrawImage(raw, (reqW - dw) * 0.5f, (reqH - dh) * 0.5f, dw, dh);
                        }
                        ImageCodecInfo jpgCodec = GetJpegCodec();
                        if (jpgCodec != null)
                        {
                            using (EncoderParameters ep = new EncoderParameters(1))
                            {
                                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                                dst.Save(tmp, jpgCodec, ep);
                            }
                        }
                        else
                        {
                            dst.Save(tmp, ImageFormat.Jpeg);
                        }
                    }
                    if (File.Exists(outJpgPath)) { try { File.Delete(outJpgPath); } catch { } }
                    File.Move(tmp, outJpgPath);
                    return true;
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hBmp != IntPtr.Zero) { try { DeleteObject(hBmp); } catch { } }
                if (factory != null) { try { Marshal.ReleaseComObject(factory); } catch { } }
                if (comInit) { try { CoUninitialize(); } catch { } }
            }
        }

        private static ImageCodecInfo GetJpegCodec()
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < codecs.Length; i++)
            {
                if (codecs[i].FormatID == ImageFormat.Jpeg.Guid) return codecs[i];
            }
            return null;
        }

        private static Bitmap ExtractShellItemImage(string parsingName, int targetSize)
        {
            IShellItemImageFactory factory = null;
            IntPtr hBmp = IntPtr.Zero;
            bool comInit = false;
            try
            {
                Guid iid = IID_IShellItemImageFactory;
                int hrCreate = SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out factory);
                if (hrCreate == unchecked((int)0x800401F0)) // CO_E_NOTINITIALIZED
                {
                    int coHr = CoInitializeEx(IntPtr.Zero, COINIT_MULTITHREADED);
                    comInit = (coHr == 0 || coHr == 1);
                    hrCreate = SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out factory);
                }

                if (hrCreate != 0 || factory == null) return null;

                NATIVE_SIZE sz = new NATIVE_SIZE { cx = targetSize, cy = targetSize };
                // SIIGBF_BIGGERSIZEOK (0x01) | SIIGBF_ICONONLY (0x04)
                int hr = factory.GetImage(sz, 0x05, out hBmp);
                if (hr != 0 || hBmp == IntPtr.Zero)
                {
                    hr = factory.GetImage(sz, 0x01, out hBmp);
                }
                if (hr != 0 || hBmp == IntPtr.Zero) return null;

                return HBitmapToArgbBitmap(hBmp);
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hBmp != IntPtr.Zero)
                {
                    try { DeleteObject(hBmp); }
                    catch { }
                }
                if (factory != null)
                {
                    try { Marshal.ReleaseComObject(factory); }
                    catch { }
                }
                if (comInit)
                {
                    try { CoUninitialize(); }
                    catch { }
                }
            }
        }

        private static Bitmap HBitmapToArgbBitmap(IntPtr hBmp)
        {
            // 1. Inspect DIBSECTION to detect true top-down vs bottom-up orientation & 32bpp direct memory
            DIBSECTION ds = new DIBSECTION();
            int dsSize = Marshal.SizeOf(typeof(DIBSECTION));
            if (GetObjectDibSection(hBmp, dsSize, ref ds) == dsSize &&
                ds.dsBm.bmWidth > 0 && ds.dsBm.bmHeight > 0 &&
                ds.dsBm.bmBits != IntPtr.Zero && ds.dsBm.bmBitsPixel == 32)
            {
                int w = ds.dsBm.bmWidth;
                int h = ds.dsBm.bmHeight;
                // IShellItemImageFactory returns a bottom-up 32bpp DIB (biHeight > 0 -> invert Y with h - 1 - y!)
                bool bottomUp = (ds.dsBmih.biHeight >= 0);
                return CopyRaw32bppDib(ds.dsBm.bmBits, w, h, ds.dsBm.bmWidthBytes, bottomUp);
            }

            // 2. Fallback to BITMAP header (assume bottom-up for 32bpp DIBs)
            BITMAP_HEADER bm = new BITMAP_HEADER();
            int bmSize = Marshal.SizeOf(typeof(BITMAP_HEADER));
            if (GetObjectBitmap(hBmp, bmSize, ref bm) != 0 &&
                bm.bmWidth > 0 && bm.bmHeight > 0 &&
                bm.bmBits != IntPtr.Zero && bm.bmBitsPixel == 32)
            {
                return CopyRaw32bppDib(bm.bmBits, bm.bmWidth, bm.bmHeight, bm.bmWidthBytes, true);
            }

            // 3. Non-32bpp or DDB fallback via Image.FromHbitmap
            using (Bitmap raw = Image.FromHbitmap(hBmp))
            {
                return CloneToArgbBitmap(raw);
            }
        }

        private static Bitmap CopyRaw32bppDib(IntPtr bitsPtr, int w, int h, int srcStride, bool bottomUp)
        {
            Bitmap argb = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData dst = argb.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int rowBytes = w * 4;
                byte[] row = new byte[rowBytes];
                bool anyAlpha = false;
                bool anyRgb = false;

                for (int y = 0; y < h; y++)
                {
                    int srcY = bottomUp ? (h - 1 - y) : y;
                    IntPtr srcPtr = new IntPtr(bitsPtr.ToInt64() + (long)srcY * srcStride);
                    Marshal.Copy(srcPtr, row, 0, rowBytes);

                    if (!anyAlpha)
                    {
                        for (int i = 0; i < rowBytes; i += 4)
                        {
                            if (row[i + 3] != 0)
                            {
                                anyAlpha = true;
                                break;
                            }
                            if (!anyRgb && (row[i] != 0 || row[i + 1] != 0 || row[i + 2] != 0))
                            {
                                anyRgb = true;
                            }
                        }
                    }

                    IntPtr dstPtr = new IntPtr(dst.Scan0.ToInt64() + (long)y * dst.Stride);
                    Marshal.Copy(row, 0, dstPtr, rowBytes);
                }

                // Guard against GDI 32bpp RGB bitmaps where alpha channel is uniformly 0.
                if (!anyAlpha && anyRgb)
                {
                    for (int y = 0; y < h; y++)
                    {
                        IntPtr dstPtr = new IntPtr(dst.Scan0.ToInt64() + (long)y * dst.Stride);
                        Marshal.Copy(dstPtr, row, 0, rowBytes);
                        for (int i = 3; i < rowBytes; i += 4)
                        {
                            row[i] = 255;
                        }
                        Marshal.Copy(row, 0, dstPtr, rowBytes);
                    }
                }
            }
            finally
            {
                argb.UnlockBits(dst);
            }
            return argb;
        }

        private static Bitmap ExtractShellFileIcon(string path, bool isDir, bool existsOnDisk)
        {
            try
            {
                SHFILEINFO shinfo = new SHFILEINFO();
                uint flags = 0x000004000u; // SHGFI_SYSICONINDEX
                if (!existsOnDisk)
                {
                    flags |= 0x000000010u; // SHGFI_USEFILEATTRIBUTES only when path is virtual/non-existent
                }

                IntPtr res = SHGetFileInfo(path, isDir ? 0x10u : 0x80u, ref shinfo, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);
                if (res != IntPtr.Zero)
                {
                    Bitmap fromList = ExtractFromSystemImageList(shinfo.iIcon);
                    if (fromList != null) return fromList;
                }

                // Fallback: SHGFI_ICON | SHGFI_LARGEICON
                SHFILEINFO iconInfo = new SHFILEINFO();
                uint iconFlags = 0x000000100u; // SHGFI_ICON | SHGFI_LARGEICON
                if (!existsOnDisk) iconFlags |= 0x000000010u;
                IntPtr res2 = SHGetFileInfo(path, isDir ? 0x10u : 0x80u, ref iconInfo, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), iconFlags);
                if (res2 != IntPtr.Zero && iconInfo.hIcon != IntPtr.Zero)
                {
                    try { return HIconToArgbBitmap(iconInfo.hIcon); }
                    finally { DestroyIcon(iconInfo.hIcon); }
                }
            }
            catch { }
            return null;
        }

        private static Bitmap ExtractFromSystemImageList(int sysIconIndex)
        {
            int[] sizesToTry = new int[] { 4, 2 }; // SHIL_JUMBO (256), SHIL_EXTRALARGE (48)
            Bitmap best = null;
            int bestSpan = 0;

            for (int i = 0; i < sizesToTry.Length; i++)
            {
                IImageList iml = null;
                IntPtr hIcon = IntPtr.Zero;
                try
                {
                    Guid iid = IID_IImageList;
                    if (SHGetImageList(sizesToTry[i], ref iid, out iml) == 0 && iml != null)
                    {
                        if (iml.GetIcon(sysIconIndex, 1 /* ILD_TRANSPARENT */, out hIcon) == 0 && hIcon != IntPtr.Zero)
                        {
                            Bitmap candidate = HIconToArgbBitmap(hIcon);
                            if (candidate != null)
                            {
                                int span = MeasureVisibleSpan(candidate);
                                if (span > bestSpan)
                                {
                                    if (best != null) best.Dispose();
                                    best = candidate;
                                    bestSpan = span;
                                    if (bestSpan >= 96) return best;
                                }
                                else
                                {
                                    candidate.Dispose();
                                }
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    if (hIcon != IntPtr.Zero)
                    {
                        try { DestroyIcon(hIcon); }
                        catch { }
                    }
                    if (iml != null)
                    {
                        try { Marshal.ReleaseComObject(iml); }
                        catch { }
                    }
                }
            }

            return best;
        }

        private static Bitmap ExtractIconByIndex(string filePath, int iconIndex)
        {
            int[] requestedSizes = new int[] { 256, 128, 48 };
            for (int i = 0; i < requestedSizes.Length; i++)
            {
                IntPtr[] icons = new IntPtr[1];
                uint[] ids = new uint[1];
                try
                {
                    uint extracted = PrivateExtractIcons(filePath, iconIndex, requestedSizes[i], requestedSizes[i], icons, ids, 1u, 0u);
                    if (extracted > 0u && icons[0] != IntPtr.Zero)
                    {
                        Bitmap bmp = HIconToArgbBitmap(icons[0]);
                        if (bmp != null) return bmp;
                    }
                }
                catch { }
                finally
                {
                    if (icons[0] != IntPtr.Zero)
                    {
                        try { DestroyIcon(icons[0]); }
                        catch { }
                    }
                }
            }

            // Fallback to ExtractIconEx
            IntPtr[] large = new IntPtr[1];
            try
            {
                uint got = ExtractIconEx(filePath, iconIndex, large, null, 1u);
                if (got > 0u && large[0] != IntPtr.Zero)
                {
                    return HIconToArgbBitmap(large[0]);
                }
            }
            catch { }
            finally
            {
                if (large[0] != IntPtr.Zero)
                {
                    try { DestroyIcon(large[0]); }
                    catch { }
                }
            }

            return null;
        }

        private static Bitmap HIconToArgbBitmap(IntPtr hIcon)
        {
            if (hIcon == IntPtr.Zero) return null;

            ICONINFO ii = new ICONINFO();
            if (GetIconInfo(hIcon, out ii))
            {
                try
                {
                    if (ii.hbmColor != IntPtr.Zero)
                    {
                        BITMAP_HEADER bm = new BITMAP_HEADER();
                        if (GetObjectBitmap(ii.hbmColor, Marshal.SizeOf(typeof(BITMAP_HEADER)), ref bm) != 0 &&
                            bm.bmWidth > 0 && bm.bmHeight > 0 && bm.bmBitsPixel == 32)
                        {
                            Bitmap extracted = Extract32bppViaGetDIBits(ii.hbmColor, bm.bmWidth, bm.bmHeight);
                            if (extracted != null) return extracted;
                        }
                    }
                }
                catch { }
                finally
                {
                    if (ii.hbmColor != IntPtr.Zero)
                    {
                        try { DeleteObject(ii.hbmColor); }
                        catch { }
                    }
                    if (ii.hbmMask != IntPtr.Zero)
                    {
                        try { DeleteObject(ii.hbmMask); }
                        catch { }
                    }
                }
            }

            // Fallback for non-32bpp or masked legacy XP icons
            try
            {
                using (Icon ic = Icon.FromHandle(hIcon))
                using (Bitmap raw = ic.ToBitmap())
                {
                    return CloneToArgbBitmap(raw);
                }
            }
            catch
            {
                return null;
            }
        }

        private static Bitmap Extract32bppViaGetDIBits(IntPtr hbmColor, int w, int h)
        {
            IntPtr hdc = CreateCompatibleDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return null;

            try
            {
                BITMAPINFOHEADER bmi = new BITMAPINFOHEADER();
                bmi.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.biWidth = w;
                bmi.biHeight = -h; // Top-down 32bpp BGRA
                bmi.biPlanes = 1;
                bmi.biBitCount = 32;
                bmi.biCompression = 0u; // BI_RGB

                byte[] pixels = new byte[w * h * 4];
                int lines = GetDIBits(hdc, hbmColor, 0u, (uint)h, pixels, ref bmi, 0u /* DIB_RGB_COLORS */);
                if (lines <= 0) return null;

                // Verify the 32bpp color bitmap genuinely carries alpha; if alpha is all 0, fall back to masked Icon.ToBitmap()
                bool hasAlpha = false;
                for (int i = 3; i < pixels.Length; i += 4)
                {
                    if (pixels[i] != 0)
                    {
                        hasAlpha = true;
                        break;
                    }
                }
                if (!hasAlpha) return null;

                Bitmap argb = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                BitmapData dst = argb.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int rowBytes = w * 4;
                    if (dst.Stride == rowBytes)
                    {
                        Marshal.Copy(pixels, 0, dst.Scan0, pixels.Length);
                    }
                    else
                    {
                        for (int y = 0; y < h; y++)
                        {
                            IntPtr dstPtr = new IntPtr(dst.Scan0.ToInt64() + (long)y * dst.Stride);
                            Marshal.Copy(pixels, y * rowBytes, dstPtr, rowBytes);
                        }
                    }
                }
                finally
                {
                    argb.UnlockBits(dst);
                }
                return argb;
            }
            finally
            {
                DeleteDC(hdc);
            }
        }

        // =====================================================================
        // SINGLE-PASS FAST LOCKBITS ANALYZER & OPTICAL NORMALIZER
        // =====================================================================

        private static AnalysisResult AnalyzeBitmapSinglePass(Bitmap bmp, bool checkBlankWhiteSheet)
        {
            AnalysisResult res = new AnalysisResult();
            if (bmp == null || bmp.Width <= 0 || bmp.Height <= 0) return res;

            int w = bmp.Width;
            int h = bmp.Height;

            byte[] buf;
            int stride;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                stride = w * 4;
                buf = new byte[stride * h];
                if (data.Stride == stride)
                {
                    Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                }
                else
                {
                    for (int y = 0; y < h; y++)
                    {
                        IntPtr srcRow = new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride);
                        Marshal.Copy(srcRow, buf, y * stride, stride);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            int minX = w, minY = h, maxX = -1, maxY = -1;
            int minXAny = w, minYAny = h, maxXAny = -1, maxYAny = -1;

            int visibleCount = 0;
            int solidCount = 0;
            int nearWhiteCount = 0;
            int colorfulForBlankCount = 0;
            int darkInkCount = 0;

            // 24 hue bins (15 degrees each) for saturation-weighted dominant brand color
            const int HueBins = 24;
            double[] binWeight = new double[HueBins];
            double[] binR = new double[HueBins];
            double[] binG = new double[HueBins];
            double[] binB = new double[HueBins];
            int dominantColorPixels = 0;

            for (int y = 0; y < h; y++)
            {
                int rowOff = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int idx = rowOff + (x << 2);
                    byte b = buf[idx];
                    byte g = buf[idx + 1];
                    byte r = buf[idx + 2];
                    byte a = buf[idx + 3];

                    if (a == 0) continue;

                    if (x < minXAny) minXAny = x;
                    if (x > maxXAny) maxXAny = x;
                    if (y < minYAny) minYAny = y;
                    if (y > maxYAny) maxYAny = y;

                    if (a > 14)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                        if (a > 20) visibleCount++;
                    }

                    if (a <= 140) continue;

                    int maxC = r > g ? (r > b ? r : b) : (g > b ? g : b);
                    int minC = r < g ? (r < b ? r : b) : (g < b ? g : b);
                    int delta = maxC - minC;

                    if (checkBlankWhiteSheet && a > 160)
                    {
                        solidCount++;
                        if (r > 225 && g > 225 && b > 225)
                        {
                            nearWhiteCount++;
                        }
                        if (delta > 35 && maxC > 0 && ((double)delta / (double)maxC) > 0.22)
                        {
                            colorfulForBlankCount++;
                        }
                        // Luminance check for dark text/logo ink (prevents false positives on Notion, GitHub, etc.)
                        int lum = (r * 77 + g * 150 + b * 29) >> 8;
                        if (lum < 90)
                        {
                            darkInkCount++;
                        }
                    }

                    // HSV Dominant Brand Color accumulation
                    if (maxC > 45 && delta > 22)
                    {
                        double sat = (double)delta / (double)maxC;
                        double val = (double)maxC / 255.0;
                        if (sat >= 0.20 && val >= 0.18 && !(sat < 0.28 && val > 0.93))
                        {
                            double hue;
                            if (maxC == r)
                            {
                                hue = 60.0 * (((double)(g - b) / (double)delta) % 6.0);
                            }
                            else if (maxC == g)
                            {
                                hue = 60.0 * (((double)(b - r) / (double)delta) + 2.0);
                            }
                            else
                            {
                                hue = 60.0 * (((double)(r - g) / (double)delta) + 4.0);
                            }
                            if (hue < 0.0) hue += 360.0;

                            int bin = ((int)(hue / 15.0)) % HueBins;
                            if (bin < 0) bin = 0;

                            double vFactor = 0.35 + 0.65 * Math.Sin(val * Math.PI * 0.85);
                            double weight = ((double)a / 255.0) * (sat * sat) * vFactor;

                            binWeight[bin] += weight;
                            binR[bin] += r * weight;
                            binG[bin] += g * weight;
                            binB[bin] += b * weight;
                            dominantColorPixels++;
                        }
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                if (maxXAny < minXAny || maxYAny < minYAny)
                {
                    res.HasVisibleContent = false;
                    return res;
                }
                minX = minXAny;
                minY = minYAny;
                maxX = maxXAny;
                maxY = maxYAny;
            }

            res.HasVisibleContent = true;
            res.MinX = minX;
            res.MinY = minY;
            res.MaxX = maxX;
            res.MaxY = maxY;

            // Check if all 4 corners of the visible content bounds are opaque (e.g. Steam JPEG game icons)
            int cTopLeft = buf[minY * stride + (minX << 2) + 3];
            int cTopRight = buf[minY * stride + (maxX << 2) + 3];
            int cBotLeft = buf[maxY * stride + (minX << 2) + 3];
            int cBotRight = buf[maxY * stride + (maxX << 2) + 3];
            res.HasOpaqueCorners = (cTopLeft > 235 && cTopRight > 235 && cBotLeft > 235 && cBotRight > 235);

            // Blank White-Sheet Generic Document Detector
            if (checkBlankWhiteSheet && solidCount > 32)
            {
                int boxW = maxX - minX + 1;
                int boxH = maxY - minY + 1;
                double aspect = (double)boxW / (double)Math.Max(1, boxH);
                double fillRatio = (double)visibleCount / (double)Math.Max(1, boxW * boxH);
                double whiteRatio = (double)nearWhiteCount / (double)solidCount;
                double colorfulRatio = (double)colorfulForBlankCount / (double)solidCount;
                double darkInkRatio = (double)darkInkCount / (double)solidCount;

                if (whiteRatio > 0.58 &&
                    colorfulRatio < 0.02 &&
                    darkInkRatio < 0.08 &&
                    fillRatio > 0.68 &&
                    aspect >= 0.55 && aspect <= 1.18)
                {
                    res.IsBlankWhiteSheet = true;
                }
            }

            // Pick winning circular hue cluster for Dominant Brand Color
            if (dominantColorPixels >= 12)
            {
                Color picked;
                if (SelectDominantFromHistogram(binWeight, binR, binG, binB, out picked))
                {
                    res.DominantColor = picked;
                    res.HasDominantColor = true;
                }
            }

            return res;
        }

        private static bool ComputeDominantColorFast(Bitmap bmp, out Color dominantColor)
        {
            dominantColor = Color.Empty;
            if (bmp == null || bmp.Width <= 0 || bmp.Height <= 0) return false;

            int w = bmp.Width;
            int h = bmp.Height;
            int stride = w * 4;
            byte[] buf = new byte[stride * h];

            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                if (data.Stride == stride)
                {
                    Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                }
                else
                {
                    for (int y = 0; y < h; y++)
                    {
                        IntPtr srcRow = new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride);
                        Marshal.Copy(srcRow, buf, y * stride, stride);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            return ComputeDominantColorFromArgbBuffer(buf, w, h, stride, out dominantColor);
        }

        private static bool ComputeDominantColorFromArgbBuffer(byte[] buf, int w, int h, int stride, out Color dominantColor)
        {
            dominantColor = Color.Empty;
            const int HueBins = 24;
            double[] binWeight = new double[HueBins];
            double[] binR = new double[HueBins];
            double[] binG = new double[HueBins];
            double[] binB = new double[HueBins];
            int colorPixels = 0;
            int step = (w >= 64 && h >= 64) ? 2 : 1;

            for (int y = 0; y < h; y += step)
            {
                int rowOff = y * stride;
                for (int x = 0; x < w; x += step)
                {
                    int idx = rowOff + (x << 2);
                    byte a = buf[idx + 3];
                    if (a <= 140) continue;

                    byte b = buf[idx];
                    byte g = buf[idx + 1];
                    byte r = buf[idx + 2];

                    int maxC = r > g ? (r > b ? r : b) : (g > b ? g : b);
                    if (maxC <= 45) continue;
                    int minC = r < g ? (r < b ? r : b) : (g < b ? g : b);
                    int delta = maxC - minC;
                    if (delta <= 22) continue;

                    double sat = (double)delta / (double)maxC;
                    double val = (double)maxC / 255.0;
                    if (sat < 0.20 || val < 0.18 || (sat < 0.28 && val > 0.93)) continue;

                    double hue;
                    if (maxC == r)
                        hue = 60.0 * (((double)(g - b) / (double)delta) % 6.0);
                    else if (maxC == g)
                        hue = 60.0 * (((double)(b - r) / (double)delta) + 2.0);
                    else
                        hue = 60.0 * (((double)(r - g) / (double)delta) + 4.0);
                    if (hue < 0.0) hue += 360.0;

                    int bin = ((int)(hue / 15.0)) % HueBins;
                    if (bin < 0) bin = 0;

                    double vFactor = 0.35 + 0.65 * (4.0 * val * (1.0 - val * 0.85));
                    if (vFactor < 0.2) vFactor = 0.2;
                    double weight = ((double)a / 255.0) * (sat * sat) * vFactor;

                    binWeight[bin] += weight;
                    binR[bin] += r * weight;
                    binG[bin] += g * weight;
                    binB[bin] += b * weight;
                    colorPixels++;
                }
            }

            if (colorPixels < 4) return false;
            return SelectDominantFromHistogram(binWeight, binR, binG, binB, out dominantColor);
        }

        private static bool SelectDominantFromHistogram(double[] binWeight, double[] binR, double[] binG, double[] binB, out Color color)
        {
            color = Color.Empty;
            int hueBins = binWeight.Length;
            int bestBin = -1;
            double bestClusterWeight = 0.0;
            for (int i = 0; i < hueBins; i++)
            {
                int prev = (i + hueBins - 1) % hueBins;
                int next = (i + 1) % hueBins;
                double clusterW = binWeight[i] + 0.5 * binWeight[prev] + 0.5 * binWeight[next];
                if (clusterW > bestClusterWeight)
                {
                    bestClusterWeight = clusterW;
                    bestBin = i;
                }
            }

            if (bestBin < 0 || bestClusterWeight <= 0.35) return false;

            int p = (bestBin + hueBins - 1) % hueBins;
            int n = (bestBin + 1) % hueBins;
            double wSum = binWeight[bestBin] + 0.5 * binWeight[p] + 0.5 * binWeight[n];
            if (wSum <= 0.0001) return false;

            double avgR = (binR[bestBin] + 0.5 * binR[p] + 0.5 * binR[n]) / wSum;
            double avgG = (binG[bestBin] + 0.5 * binG[p] + 0.5 * binG[n]) / wSum;
            double avgB = (binB[bestBin] + 0.5 * binB[p] + 0.5 * binB[n]) / wSum;

            double maxCh = Math.Max(avgR, Math.Max(avgG, avgB));
            if (maxCh > 1.0 && maxCh < 115.0)
            {
                double boost = 115.0 / maxCh;
                avgR = Math.Min(255.0, avgR * boost);
                avgG = Math.Min(255.0, avgG * boost);
                avgB = Math.Min(255.0, avgB * boost);
            }

            color = Color.FromArgb(
                255,
                ClampByte((int)Math.Round(avgR)),
                ClampByte((int)Math.Round(avgG)),
                ClampByte((int)Math.Round(avgB)));
            return true;
        }

        private static Bitmap NormalizeToMasterCanvas(Bitmap raw, AnalysisResult analysis, bool clipOpaqueSquircle)
        {
            // Expand crop box by 1px safety bleed clamped to image edges so anti-aliased fringe is preserved.
            int srcX = Math.Max(0, analysis.MinX - 1);
            int srcY = Math.Max(0, analysis.MinY - 1);
            int srcRight = Math.Min(raw.Width - 1, analysis.MaxX + 1);
            int srcBottom = Math.Min(raw.Height - 1, analysis.MaxY + 1);
            int srcW = Math.Max(1, srcRight - srcX + 1);
            int srcH = Math.Max(1, srcBottom - srcY + 1);

            float safeZone = MasterSize * OpticalSafeZoneRatio; // 110.08px inside 128x128
            float scale = Math.Min(safeZone / (float)srcW, safeZone / (float)srcH);
            float dstW = srcW * scale;
            float dstH = srcH * scale;
            float dstX = (MasterSize - dstW) * 0.5f;
            float dstY = (MasterSize - dstH) * 0.5f;

            Bitmap master = new Bitmap(MasterSize, MasterSize, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(master))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                RectangleF dstRect = new RectangleF(dstX, dstY, dstW, dstH);

                if (clipOpaqueSquircle)
                {
                    float radius = Math.Min(dstW, dstH) * 0.24f;
                    using (GraphicsPath clipPath = CreateRoundedRectPath(dstRect, radius))
                    {
                        g.SetClip(clipPath, CombineMode.Replace);
                        DrawCroppedHighQuality(g, raw, dstRect, srcX, srcY, srcW, srcH);
                        g.ResetClip();

                        // Subtle 1.25px luminous inner glass edge for rounded Steam/image icons
                        using (Pen rimPen = new Pen(Color.FromArgb(62, 255, 255, 255), 1.25f))
                        {
                            g.DrawPath(rimPen, clipPath);
                        }
                    }
                }
                else
                {
                    DrawCroppedHighQuality(g, raw, dstRect, srcX, srcY, srcW, srcH);
                }
            }
            return master;
        }

        private static void DrawCroppedHighQuality(Graphics g, Bitmap raw, RectangleF dstRect, int srcX, int srcY, int srcW, int srcH)
        {
            // When cropping a sub-region, copy into an exact-sized temp bitmap with TileFlipXY wrap mode
            // so GDI+ bicubic interpolation never bleeds adjacent transparent/neighbor pixels into edges.
            if (srcX == 0 && srcY == 0 && srcW == raw.Width && srcH == raw.Height)
            {
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    PointF[] destPts = new PointF[]
                    {
                        new PointF(dstRect.Left, dstRect.Top),
                        new PointF(dstRect.Right, dstRect.Top),
                        new PointF(dstRect.Left, dstRect.Bottom)
                    };
                    g.DrawImage(raw, destPts, new RectangleF(0, 0, raw.Width, raw.Height), GraphicsUnit.Pixel, ia);
                }
                return;
            }

            using (Bitmap cropped = new Bitmap(srcW, srcH, PixelFormat.Format32bppArgb))
            {
                using (Graphics cg = Graphics.FromImage(cropped))
                {
                    cg.CompositingMode = CompositingMode.SourceCopy;
                    cg.DrawImage(raw, new Rectangle(0, 0, srcW, srcH), srcX, srcY, srcW, srcH, GraphicsUnit.Pixel);
                }
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    PointF[] destPts = new PointF[]
                    {
                        new PointF(dstRect.Left, dstRect.Top),
                        new PointF(dstRect.Right, dstRect.Top),
                        new PointF(dstRect.Left, dstRect.Bottom)
                    };
                    g.DrawImage(cropped, destPts, new RectangleF(0, 0, srcW, srcH), GraphicsUnit.Pixel, ia);
                }
            }
        }

        private static Bitmap CloneToArgbBitmap(Image src)
        {
            Bitmap dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(src, 0, 0, src.Width, src.Height);
            }
            return dst;
        }

        private static byte ClampByte(int value)
        {
            if (value < 0) return 0;
            if (value > 255) return 255;
            return (byte)value;
        }

        // =====================================================================
        // STUDIO-GRADE PROCEDURAL ICONS (AURA:START & GLASS SQUIRCLE MONOGRAM)
        // =====================================================================

        private static Bitmap RenderAuraStartIcon()
        {
            Bitmap bmp = new Bitmap(MasterSize, MasterSize, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                // 86% optical safe zone (110x110 centered inside 128x128)
                RectangleF sq = new RectangleF(9f, 9f, 110f, 110f);
                float radius = 28f;

                using (GraphicsPath sqPath = CreateRoundedRectPath(sq, radius))
                {
                    // Rich AuraWall Violet (#8B5CF6) -> Indigo -> Cyan (#38BDF8) diagonal studio gradient
                    using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                        new PointF(sq.Left, sq.Top),
                        new PointF(sq.Right, sq.Bottom),
                        Color.FromArgb(139, 92, 246),
                        Color.FromArgb(56, 189, 248)))
                    {
                        ColorBlend cb = new ColorBlend(3);
                        cb.Colors = new Color[]
                        {
                            Color.FromArgb(139, 92, 246),  // #8B5CF6 Violet
                            Color.FromArgb(99, 102, 241),  // #6366F1 Luminous Indigo
                            Color.FromArgb(56, 189, 248)   // #38BDF8 Cyan
                        };
                        cb.Positions = new float[] { 0f, 0.48f, 1f };
                        bgBrush.InterpolationColors = cb;
                        g.FillPath(bgBrush, sqPath);
                    }

                    // Soft top glass specular sheen clipped inside squircle
                    g.SetClip(sqPath, CombineMode.Replace);
                    RectangleF sheenRect = new RectangleF(sq.Left - 8f, sq.Top - 10f, sq.Width + 16f, sq.Height * 0.56f);
                    using (LinearGradientBrush sheenBrush = new LinearGradientBrush(
                        new PointF(0f, sq.Top),
                        new PointF(0f, sq.Top + sq.Height * 0.52f),
                        Color.FromArgb(88, 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255)))
                    {
                        g.FillEllipse(sheenBrush, sheenRect);
                    }

                    // Subtle bottom-right inner luminance glow
                    using (GraphicsPath glowPath = new GraphicsPath())
                    {
                        glowPath.AddEllipse(sq.Left + 34f, sq.Top + 42f, 92f, 92f);
                        using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                        {
                            pgb.CenterColor = Color.FromArgb(60, 186, 230, 253);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, 56, 189, 248) };
                            g.FillPath(pgb, glowPath);
                        }
                    }
                    g.ResetClip();

                    // Luminous top rim & subtle glass edge
                    RectangleF rimRect = new RectangleF(sq.X + 0.75f, sq.Y + 0.75f, sq.Width - 1.5f, sq.Height - 1.5f);
                    using (GraphicsPath rimPath = CreateRoundedRectPath(rimRect, radius - 0.75f))
                    using (LinearGradientBrush rimBrush = new LinearGradientBrush(
                        new PointF(0f, rimRect.Top),
                        new PointF(0f, rimRect.Bottom),
                        Color.FromArgb(190, 255, 255, 255),
                        Color.FromArgb(38, 255, 255, 255)))
                    {
                        ColorBlend rcb = new ColorBlend(3);
                        rcb.Colors = new Color[]
                        {
                            Color.FromArgb(200, 255, 255, 255),
                            Color.FromArgb(65, 255, 255, 255),
                            Color.FromArgb(35, 255, 255, 255)
                        };
                        rcb.Positions = new float[] { 0f, 0.35f, 1f };
                        rimBrush.InterpolationColors = rcb;
                        using (Pen rimPen = new Pen(rimBrush, 1.75f))
                        {
                            g.DrawPath(rimPen, rimPath);
                        }
                    }
                }

                // Crisp 4-rounded-tile geometric launchpad mark
                float tile = 24f;
                float gap = 8f;
                float total = tile * 2f + gap;
                float ox = (MasterSize - total) * 0.5f;
                float oy = (MasterSize - total) * 0.5f;
                float tileRadius = 7f;

                RectangleF[] tiles = new RectangleF[]
                {
                    new RectangleF(ox, oy, tile, tile),
                    new RectangleF(ox + tile + gap, oy, tile, tile),
                    new RectangleF(ox, oy + tile + gap, tile, tile),
                    new RectangleF(ox + tile + gap, oy + tile + gap, tile, tile)
                };

                // Soft grounded shadow under the 4 tiles
                for (int i = 0; i < tiles.Length; i++)
                {
                    RectangleF sh = new RectangleF(tiles[i].X, tiles[i].Y + 2.5f, tiles[i].Width, tiles[i].Height);
                    using (GraphicsPath sp = CreateRoundedRectPath(sh, tileRadius))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(52, 15, 23, 42)))
                    {
                        g.FillPath(sb, sp);
                    }
                }

                // Foreground crisp white geometric tiles (bottom-right tile subtly frosted accent)
                for (int i = 0; i < tiles.Length; i++)
                {
                    using (GraphicsPath tp = CreateRoundedRectPath(tiles[i], tileRadius))
                    {
                        Color topCol = (i == 3) ? Color.FromArgb(228, 255, 255, 255) : Color.FromArgb(252, 255, 255, 255);
                        Color botCol = (i == 3) ? Color.FromArgb(182, 224, 242, 254) : Color.FromArgb(228, 241, 245, 249);
                        using (LinearGradientBrush tb = new LinearGradientBrush(tiles[i], topCol, botCol, 90f))
                        {
                            g.FillPath(tb, tp);
                        }
                    }
                }
            }
            return bmp;
        }

        private static Bitmap CreateMonogramMaster(string target, out Color dominantColor)
        {
            string letters = ExtractMonogramLetters(target);
            int accentIdx = (int)(ComputeFnv1a64((target ?? "").Trim().ToLowerInvariant()) % (ulong)_monogramAccents.Length);
            dominantColor = _monogramAccents[accentIdx];
            return RenderGlassSquircleMonogram(letters, dominantColor);
        }

        private static Bitmap RenderGlassSquircleMonogram(string letters, Color accent)
        {
            Bitmap bmp = new Bitmap(MasterSize, MasterSize, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                RectangleF sq = new RectangleF(9f, 9f, 110f, 110f);
                float radius = 28f;

                using (GraphicsPath sqPath = CreateRoundedRectPath(sq, radius))
                {
                    // Deep Midnight Violet-Obsidian squircle base
                    using (LinearGradientBrush baseBrush = new LinearGradientBrush(
                        new PointF(sq.Left, sq.Top),
                        new PointF(sq.Right, sq.Bottom),
                        Color.FromArgb(255, 31, 22, 54),
                        Color.FromArgb(255, 12, 13, 24)))
                    {
                        g.FillPath(baseBrush, sqPath);
                    }

                    // Subtle brand gradient tint + glass sheen clipped to squircle
                    g.SetClip(sqPath, CombineMode.Replace);

                    using (LinearGradientBrush accentBrush = new LinearGradientBrush(
                        new PointF(sq.Left, sq.Top),
                        new PointF(sq.Right, sq.Bottom),
                        Color.FromArgb(62, accent.R, accent.G, accent.B),
                        Color.FromArgb(6, accent.R, accent.G, accent.B)))
                    {
                        g.FillRectangle(accentBrush, sq);
                    }

                    // Soft radial brand luminescence near top-left
                    using (GraphicsPath glowPath = new GraphicsPath())
                    {
                        glowPath.AddEllipse(sq.Left - 14f, sq.Top - 18f, 102f, 88f);
                        using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                        {
                            pgb.CenterColor = Color.FromArgb(58, accent.R, accent.G, accent.B);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, accent.R, accent.G, accent.B) };
                            g.FillPath(pgb, glowPath);
                        }
                    }

                    // Subtle top specular white glass gleam (curved ellipse sheen with TileFlipXY to avoid GDI+ wrap seam)
                    RectangleF topSheenRect = new RectangleF(sq.Left - 10f, sq.Top - 12f, sq.Width + 20f, sq.Height * 0.54f);
                    using (LinearGradientBrush topSheen = new LinearGradientBrush(
                        new PointF(0f, sq.Top),
                        new PointF(0f, sq.Top + sq.Height * 0.48f),
                        Color.FromArgb(36, 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255)))
                    {
                        topSheen.WrapMode = WrapMode.TileFlipXY;
                        g.FillEllipse(topSheen, topSheenRect);
                    }

                    g.ResetClip();

                    // Crisp 1.25px luminous glass rim
                    RectangleF rimRect = new RectangleF(sq.X + 0.75f, sq.Y + 0.75f, sq.Width - 1.5f, sq.Height - 1.5f);
                    using (GraphicsPath rimPath = CreateRoundedRectPath(rimRect, radius - 0.75f))
                    using (LinearGradientBrush rimBrush = new LinearGradientBrush(
                        new PointF(0f, rimRect.Top),
                        new PointF(0f, rimRect.Bottom),
                        Color.FromArgb(165, 255, 255, 255),
                        Color.FromArgb(58, accent.R, accent.G, accent.B)))
                    using (Pen rimPen = new Pen(rimBrush, 1.25f))
                    {
                        g.DrawPath(rimPen, rimPath);
                    }
                }

                // Bold crisp 2-letter monogram
                string text = string.IsNullOrEmpty(letters) ? "AW" : letters;
                float fontSize = text.Length <= 1 ? 44f : 38f;
                using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap;

                    RectangleF shadowRect = new RectangleF(sq.X, sq.Y + 2.5f, sq.Width, sq.Height);
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                    {
                        g.DrawString(text, font, shadowBrush, shadowRect, sf);
                    }

                    RectangleF textRect = new RectangleF(sq.X, sq.Y + 0.5f, sq.Width, sq.Height);
                    using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(248, 250, 252)))
                    {
                        g.DrawString(text, font, textBrush, textRect, sf);
                    }
                }
            }
            return bmp;
        }

        private static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) * 0.5f);
            if (r <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static string ExtractMonogramLetters(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return "AW";

            string name = target.Trim().Trim('"');

            if (name.StartsWith("uwp:", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(4);
                int bang = name.IndexOf('!');
                if (bang > 0) name = name.Substring(0, bang);
                int us = name.IndexOf('_');
                if (us > 0) name = name.Substring(0, us);
                int dot = name.LastIndexOf('.');
                if (dot >= 0 && dot + 1 < name.Length) name = name.Substring(dot + 1);
            }
            else if (name.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(6);
            }
            else if (name.EndsWith(":", StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - 1);
            }
            else
            {
                try
                {
                    string stripped = name.TrimEnd('\\', '/');
                    string fn = Path.GetFileNameWithoutExtension(stripped);
                    if (!string.IsNullOrEmpty(fn)) name = fn;
                }
                catch { }
            }

            // Collect word tokens splitting on separators and CamelCase boundaries
            List<string> words = new List<string>();
            StringBuilder cur = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char ch = name[i];
                if (char.IsLetterOrDigit(ch))
                {
                    if (cur.Length > 0 && char.IsUpper(ch) && char.IsLower(cur[cur.Length - 1]))
                    {
                        words.Add(cur.ToString());
                        cur.Length = 0;
                    }
                    cur.Append(ch);
                }
                else
                {
                    if (cur.Length > 0)
                    {
                        words.Add(cur.ToString());
                        cur.Length = 0;
                    }
                }
            }
            if (cur.Length > 0) words.Add(cur.ToString());

            // Skip generic vendor prefix if there are more descriptive tokens
            if (words.Count >= 2 &&
                (words[0].Equals("Microsoft", StringComparison.OrdinalIgnoreCase) ||
                 words[0].Equals("Windows", StringComparison.OrdinalIgnoreCase)))
            {
                words.RemoveAt(0);
            }

            if (words.Count >= 2)
            {
                char c1 = char.ToUpperInvariant(words[0][0]);
                char c2 = char.ToUpperInvariant(words[1][0]);
                return new string(new char[] { c1, c2 });
            }

            if (words.Count == 1)
            {
                string w = words[0];
                if (w.Length >= 2) return w.Substring(0, 2).ToUpperInvariant();
                if (w.Length == 1) return w.ToUpperInvariant();
            }

            return "AW";
        }

        // =====================================================================
        // FAST WIN32 FILE STAT (1 KERNEL CALL FOR EXISTS + ISDIR + LASTWRITE)
        // =====================================================================

        private static bool TryStatPath(string path, out bool isDirectory, out long lastWriteFileTime)
        {
            isDirectory = false;
            lastWriteFileTime = 0L;
            if (string.IsNullOrEmpty(path)) return false;

            WIN32_FILE_ATTRIBUTE_DATA data;
            if (!GetFileAttributesEx(path, 0 /* GetFileExInfoStandard */, out data))
            {
                return false;
            }

            isDirectory = (data.dwFileAttributes & 0x10u) != 0u;
            lastWriteFileTime = ((long)data.ftLastWriteTime.dwHighDateTime << 32) | data.ftLastWriteTime.dwLowDateTime;
            return true;
        }

        private static bool FastFileExists(string path)
        {
            bool isDir;
            long ticks;
            return TryStatPath(path, out isDir, out ticks) && !isDir;
        }

        private static bool FastPathExists(string path)
        {
            bool isDir;
            long ticks;
            return TryStatPath(path, out isDir, out ticks);
        }

        /// <summary>
        /// Reads the NTFS IO_REPARSE_TAG_APPEXECLINK reparse point from WindowsApps execution aliases
        /// (such as wt.exe, Store Spotify, Store Python) to extract their real AppUserModelId (AUMID).
        /// </summary>
        private static string TryReadAppExecLinkAumid(string path)
        {
            IntPtr hFile = IntPtr.Zero;
            try
            {
                hFile = CreateFile(
                    path,
                    0u, // No read/write access required for FSCTL_GET_REPARSE_POINT on reparse points
                    0x00000007u, // FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE
                    IntPtr.Zero,
                    3u, // OPEN_EXISTING
                    0x02200000u, // FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT
                    IntPtr.Zero);

                if (hFile == IntPtr.Zero || hFile.ToInt64() == -1L) return "";

                byte[] buf = new byte[4096];
                uint bytesReturned;
                if (!DeviceIoControl(hFile, 0x000900A8u /* FSCTL_GET_REPARSE_POINT */, IntPtr.Zero, 0u, buf, (uint)buf.Length, out bytesReturned, IntPtr.Zero))
                {
                    return "";
                }

                if (bytesReturned < 16u) return "";
                uint tag = BitConverter.ToUInt32(buf, 0);
                if (tag != 0x8000001Bu) return ""; // IO_REPARSE_TAG_APPEXECLINK

                // Layout: [0..3] Tag, [4..5] DataLen, [6..7] Reserved, [8..11] Version, [12..] multi-SZ UTF-16LE strings:
                // String 0 = PackageFamilyName, String 1 = AppUserModelId (AUMID), String 2 = TargetExe
                int offset = 12;
                int limit = (int)Math.Min(bytesReturned, (uint)buf.Length);
                int strIndex = 0;

                while (offset + 1 < limit && strIndex <= 1)
                {
                    int start = offset;
                    while (offset + 1 < limit && !(buf[offset] == 0 && buf[offset + 1] == 0))
                    {
                        offset += 2;
                    }
                    int byteLen = offset - start;
                    if (strIndex == 1 && byteLen > 2)
                    {
                        return Encoding.Unicode.GetString(buf, start, byteLen).Trim();
                    }
                    offset += 2; // skip null terminator
                    strIndex++;
                }
            }
            catch { }
            finally
            {
                if (hFile != IntPtr.Zero && hFile.ToInt64() != -1L)
                {
                    try { CloseHandle(hFile); }
                    catch { }
                }
            }
            return "";
        }

        // =====================================================================
        // PRIVATE NATIVE INTEROP DECLARATIONS (SELF-CONTAINED, ZERO LEAKS)
        // =====================================================================

        private const uint COINIT_MULTITHREADED = 0x0u;

        private static readonly Guid IID_IShellItemImageFactory = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
        private static readonly Guid IID_IImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
        private static readonly Guid CLSID_ShellLink = new Guid("00021401-0000-0000-C000-000000000046");

        [StructLayout(LayoutKind.Sequential)]
        private struct NATIVE_SIZE
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WIN32_FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WIN32_FILE_ATTRIBUTE_DATA
        {
            public uint dwFileAttributes;
            public WIN32_FILETIME ftCreationTime;
            public WIN32_FILETIME ftLastAccessTime;
            public WIN32_FILETIME ftLastWriteTime;
            public uint nFileSizeHigh;
            public uint nFileSizeLow;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAP_HEADER
        {
            public int bmType;
            public int bmWidth;
            public int bmHeight;
            public int bmWidthBytes;
            public ushort bmPlanes;
            public ushort bmBitsPixel;
            public IntPtr bmBits;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DIBSECTION
        {
            public BITMAP_HEADER dsBm;
            public BITMAPINFOHEADER dsBmih;
            public uint dsBitfield0;
            public uint dsBitfield1;
            public uint dsBitfield2;
            public IntPtr dshSection;
            public uint dsOffset;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ICONINFO
        {
            [MarshalAs(UnmanagedType.Bool)]
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHSTOCKICONINFO
        {
            public uint cbSize;
            public IntPtr hIcon;
            public int iSysImageIndex;
            public int iIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szPath;
        }

        // x64 SHQUERYRBINFO has default 8-byte packing (24 bytes); x86 uses 1-byte packing (20 bytes).
        [StructLayout(LayoutKind.Sequential)]
        private struct SHQUERYRBINFO64
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct SHQUERYRBINFO32
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig]
            int GetImage(NATIVE_SIZE size, int flags, out IntPtr phbm);
        }

        [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IImageList
        {
            [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
            [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            [PreserveSig] int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            [PreserveSig] int Draw(IntPtr pimldp);
            [PreserveSig] int Remove(int i);
            [PreserveSig] int GetIcon(int i, int flags, out IntPtr picon);
        }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
            [PreserveSig] int GetIDList(out IntPtr ppidl);
            [PreserveSig] int SetIDList(IntPtr pidl);
            [PreserveSig] int GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            [PreserveSig] int SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            [PreserveSig] int SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            [PreserveSig] int SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            [PreserveSig] int GetHotkey(out ushort pwHotkey);
            [PreserveSig] int SetHotkey(ushort wHotkey);
            [PreserveSig] int GetShowCmd(out int piShowCmd);
            [PreserveSig] int SetShowCmd(int iShowCmd);
            [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            [PreserveSig] int SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            [PreserveSig] int SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            [PreserveSig] int Resolve(IntPtr hwnd, uint fFlags);
            [PreserveSig] int SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileAttributesEx(string lpFileName, int fInfoLevelId, out WIN32_FILE_ATTRIBUTE_DATA lpFileInformation);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeviceIoControl(
            IntPtr hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            uint nInBufferSize,
            [Out] byte[] lpOutBuffer,
            uint nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr pvReserved, uint dwCoInit);

        [DllImport("ole32.dll")]
        private static extern void CoUninitialize();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            string pszPath,
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHGetStockIconInfo(uint siid, uint uFlags, ref SHSTOCKICONINFO psii);

        [DllImport("shell32.dll", EntryPoint = "SHQueryRecycleBinW", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin64(string pszRootPath, ref SHQUERYRBINFO64 pSHQueryRBInfo);

        [DllImport("shell32.dll", EntryPoint = "SHQueryRecycleBinW", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin32(string pszRootPath, ref SHQUERYRBINFO32 pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, [Out] IntPtr[] phiconLarge, [Out] IntPtr[] phiconSmall, uint nIcons);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint PrivateExtractIcons(
            string lpszFile,
            int nIconIndex,
            int cxIcon,
            int cyIcon,
            [Out] IntPtr[] phicon,
            [Out] uint[] piconid,
            uint nIcons,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CreateIconFromResourceEx(
            byte[] pbIconBits,
            uint cbIconBits,
            [MarshalAs(UnmanagedType.Bool)] bool fIcon,
            uint dwVersion,
            int cxDesired,
            int cyDesired,
            uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
        private static extern int GetObjectBitmap(IntPtr hObject, int nCount, ref BITMAP_HEADER lpObject);

        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
        private static extern int GetObjectDibSection(IntPtr hObject, int nCount, ref DIBSECTION lpObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(
            IntPtr hdc,
            IntPtr hbmp,
            uint uStartScan,
            uint cScanLines,
            [Out] byte[] lpvBits,
            ref BITMAPINFOHEADER lpbi,
            uint uUsage);
    }
}
