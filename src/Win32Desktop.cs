using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AuraWall
{
    public static class Win32Desktop
    {
        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        private static readonly uint _currentPid = GetCurrentProcessId();

        [ThreadStatic]
        private static StringBuilder _tlsSb;

        private static StringBuilder GetTlsSb(int minCapacity)
        {
            StringBuilder sb = _tlsSb;
            if (sb == null)
            {
                sb = new StringBuilder(minCapacity);
                _tlsSb = sb;
            }
            else
            {
                sb.Clear();
                if (sb.Capacity < minCapacity) sb.Capacity = minCapacity;
            }
            return sb;
        }

        private static bool SbEquals(StringBuilder sb, int len, string target)
        {
            if (len != target.Length || sb.Length < len) return false;
            for (int i = 0; i < len; i++)
            {
                if (sb[i] != target[i]) return false;
            }
            return true;
        }

        public static bool IsDesktopAttachmentHealthy(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
            try
            {
                IntPtr parent = GetParent(hwnd);
                if (parent == IntPtr.Zero || !IsWindow(parent)) return false;
                StringBuilder sb = GetTlsSb(64);
                int len = GetClassName(parent, sb, sb.Capacity);
                if (!SbEquals(sb, len, "Progman") && !SbEquals(sb, len, "WorkerW")) return false;
                IntPtr progman = FindWindow("Progman", null);
                if (progman == IntPtr.Zero) return false;
                return true;
            }
            catch { return true; }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static double GetIdleSeconds()
        {
            try
            {
                LASTINPUTINFO lii = new LASTINPUTINFO();
                lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (GetLastInputInfo(ref lii))
                {
                    uint elapsed = unchecked((uint)Environment.TickCount - lii.dwTime);
                    return elapsed / 1000.0;
                }
            }
            catch { }
            return 0;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<uint, Tuple<string, int>> _pidNameCache =
            new System.Collections.Concurrent.ConcurrentDictionary<uint, Tuple<string, int>>();

        private static readonly string[] _browserMusicTags = new string[]
        {
            " - YouTube Music",
            " - YouTube",
            " | SoundCloud",
            " - SoundCloud",
            " — Яндекс Музыка",
            " - Яндекс Музыка",
            " | Spotify",
            " - Spotify",
            " - Twitch",
            " - Apple Music",
            " | Apple Music",
            " - Deezer",
            " - VK Музыка",
            " | VK Музыка"
        };

        private static bool IsSupportedBrowserProcess(string proc)
        {
            return proc == "chrome" || proc == "msedge" || proc == "brave" || proc == "opera" ||
                   proc == "opera_gx" || proc == "firefox" || proc == "vivaldi" || proc == "zen" ||
                   proc == "arc" || proc == "floorp" || proc == "waterfox" || proc == "librewolf" ||
                   proc == "thorium" || proc == "chromium" || proc == "browser";
        }

        /// <summary>
        /// Zero-stutter PID -> lowercase process name lookup (direct Win32 QueryFullProcessImageName + 15s cache, zero Process handle leaks).
        /// </summary>
        public static string GetProcessNameFast(uint pid)
        {
            if (pid == 0) return "";
            int now = Environment.TickCount;
            Tuple<string, int> cached;
            if (_pidNameCache.TryGetValue(pid, out cached) && unchecked((uint)(now - cached.Item2)) < 15000u)
                return cached.Item1;

            string name = "";
            int lastErr = 0;
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
                if (hProc != IntPtr.Zero)
                {
                    StringBuilder sb = GetTlsSb(512);
                    int len = sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref len) && len > 0)
                    {
                        string full = sb.ToString(0, len);
                        int slash = full.LastIndexOf('\\');
                        string file = (slash >= 0 && slash + 1 < full.Length) ? full.Substring(slash + 1) : full;
                        if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            file = file.Substring(0, file.Length - 4);
                        name = file.ToLowerInvariant();
                    }
                }
                else
                {
                    lastErr = Marshal.GetLastWin32Error();
                }
            }
            catch { }
            finally
            {
                if (hProc != IntPtr.Zero) { try { CloseHandle(hProc); } catch { } }
            }

            // Only fall back to Process.GetProcessById on ERROR_ACCESS_DENIED (5); skip dead PIDs to avoid full process table dumps + exceptions
            if (string.IsNullOrEmpty(name) && lastErr == 5)
            {
                try
                {
                    using (Process p = Process.GetProcessById((int)pid))
                    {
                        name = (p.ProcessName ?? "").ToLowerInvariant();
                    }
                }
                catch { name = ""; }
            }

            if (_pidNameCache.Count > 256) _pidNameCache.Clear();
            _pidNameCache[pid] = Tuple.Create(name, now);
            return name;
        }

        public static string GetForegroundProcessName()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return "";
                uint pid;
                GetWindowThreadProcessId(fg, out pid);
                return GetProcessNameFast(pid);
            }
            catch { return ""; }
        }

        public static bool GetNowPlayingTrack(out string track, out string source)
        {
            track = ""; source = "";
            try
            {
                string foundTrack = "";
                string foundSource = "";
                StringBuilder titleSb = new StringBuilder(256);
                EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
                {
                    if (!IsWindowVisible(hWnd)) return true;
                    int len = GetWindowTextLength(hWnd);
                    if (len < 3 || len > 240) return true;

                    // Fast title pre-filter BEFORE expensive kernel OpenProcess syscall (reuses single StringBuilder)
                    titleSb.Clear();
                    if (GetWindowText(hWnd, titleSb, titleSb.Capacity) <= 0) return true;
                    string title = titleSb.ToString().Trim();
                    if (string.IsNullOrEmpty(title)) return true;
                    bool hasDash = title.IndexOf(" - ", StringComparison.Ordinal) >= 0;
                    if (!hasDash &&
                        title.IndexOf(" | ", StringComparison.Ordinal) < 0 &&
                        title.IndexOf(" — ", StringComparison.Ordinal) < 0)
                        return true;

                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;
                    string proc = GetProcessNameFast(pid);
                    if (string.IsNullOrEmpty(proc)) return true;

                    if (proc == "spotify")
                    {
                        if (hasDash && !title.Equals("Spotify", StringComparison.OrdinalIgnoreCase) && !title.StartsWith("Spotify ", StringComparison.OrdinalIgnoreCase))
                        {
                            foundTrack = title; foundSource = "SPOTIFY"; return false;
                        }
                    }
                    else if (proc == "yandexmusic")
                    {
                        if (hasDash) { foundTrack = title; foundSource = "YANDEXMUSIC"; return false; }
                    }
                    else if (proc == "applemusic")
                    {
                        if (hasDash) { foundTrack = title; foundSource = "APPLEMUSIC"; return false; }
                    }
                    else if (proc == "aimp")
                    {
                        if (hasDash) { foundTrack = title; foundSource = "AIMP"; return false; }
                    }
                    else if (proc == "foobar2000" || proc == "musicbee" || proc == "tidal" || proc == "deezer" || proc == "ytmdesktop" || proc == "pear-desktop")
                    {
                        if (hasDash) { foundTrack = title; foundSource = proc.ToUpperInvariant(); return false; }
                    }
                    else if (proc == "vlc" || proc == "potplayermini64" || proc == "potplayermini" || proc == "mpv" || proc == "mpc-hc64" || proc == "mpc-be64")
                    {
                        int vlcIdx = title.LastIndexOf(" - VLC", StringComparison.OrdinalIgnoreCase);
                        foundTrack = vlcIdx > 2 ? title.Substring(0, vlcIdx).Trim() : title;
                        foundSource = proc == "vlc" ? "VLC" : proc.ToUpperInvariant();
                        return false;
                    }
                    else if (IsSupportedBrowserProcess(proc))
                    {
                        for (int ti = 0; ti < _browserMusicTags.Length; ti++)
                        {
                            string tag = _browserMusicTags[ti];
                            int idx = title.IndexOf(tag, StringComparison.OrdinalIgnoreCase);
                            if (idx > 2)
                            {
                                foundTrack = title.Substring(0, idx).Trim();
                                foundSource = ti == 0 ? "YT MUSIC" : (ti == 1 ? "YOUTUBE" : (ti == 2 || ti == 3 ? "SOUNDCLOUD" : (ti == 6 || ti == 7 ? "SPOTIFY WEB" : (ti == 8 ? "TWITCH" : (ti == 9 || ti == 10 ? "APPLE MUSIC" : (ti == 11 ? "DEEZER" : (ti == 12 || ti == 13 ? "VK MUSIC" : "YANDEX MUSIC")))))));
                                return false;
                            }
                        }
                    }
                    return true;
                }, IntPtr.Zero);

                if (!string.IsNullOrEmpty(foundTrack))
                {
                    // Strip YouTube/browser unread notification count prefix like "(219) "
                    if (foundTrack.StartsWith("("))
                    {
                        int closeIdx = foundTrack.IndexOf(") ", StringComparison.Ordinal);
                        if (closeIdx > 1 && closeIdx <= 6)
                        {
                            bool allDigits = true;
                            for (int ci = 1; ci < closeIdx; ci++)
                                if (foundTrack[ci] < '0' || foundTrack[ci] > '9') { allDigits = false; break; }
                            if (allDigits) foundTrack = foundTrack.Substring(closeIdx + 2).Trim();
                        }
                    }
                    track = foundTrack;
                    source = foundSource;
                    return true;
                }
            }
            catch { }
            return false;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(POINT point);

        public static bool IsPointOnDesktop(POINT pt)
        {
            try
            {
                IntPtr h = WindowFromPoint(pt);
                if (h == IntPtr.Zero) return false;
                StringBuilder sb = GetTlsSb(128);
                IntPtr cur = h;
                for (int i = 0; i < 5 && cur != IntPtr.Zero; i++)
                {
                    sb.Clear();
                    int len = GetClassName(cur, sb, sb.Capacity);
                    if (SbEquals(sb, len, "Progman") ||
                        SbEquals(sb, len, "WorkerW") ||
                        SbEquals(sb, len, "SHELLDLL_DefView") ||
                        SbEquals(sb, len, "SysListView32"))
                        return true;
                    cur = GetParent(cur);
                }
            }
            catch { }
            return false;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        private const int MEDIA_MASK_SPOTIFY = 1 << 0;
        private const int MEDIA_MASK_YANDEX = 1 << 1;
        private const int MEDIA_MASK_APPLE = 1 << 2;
        private const int MEDIA_MASK_AIMP = 1 << 3;
        private const int MEDIA_MASK_FOOBAR = 1 << 4;
        private const int MEDIA_MASK_BROWSER = 1 << 5;
        private const int MEDIA_MASK_ALL = 0x3F;

        private static readonly object _mediaSnapLock = new object();
        private static int _mediaSnapTick = 0;
        private static bool _mediaSnapValid = false;
        private static int _mediaSnapMask = 0;

        private static int GetRunningMediaMaskCached()
        {
            int now = Environment.TickCount;
            lock (_mediaSnapLock)
            {
                if (_mediaSnapValid && unchecked((uint)(now - _mediaSnapTick)) < 3000u)
                {
                    return _mediaSnapMask;
                }

                int mask = 0;
                bool ok = false;
                IntPtr hSnap = IntPtr.Zero;
                try
                {
                    hSnap = CreateToolhelp32Snapshot(0x00000002 /* TH32CS_SNAPPROCESS */, 0);
                    if (hSnap != IntPtr.Zero && hSnap != new IntPtr(-1))
                    {
                        PROCESSENTRY32 pe = new PROCESSENTRY32();
                        pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
                        if (Process32First(hSnap, ref pe))
                        {
                            ok = true;
                            do
                            {
                                string exe = pe.szExeFile;
                                if (!string.IsNullOrEmpty(exe))
                                {
                                    if ((mask & MEDIA_MASK_SPOTIFY) == 0 && string.Equals(exe, "spotify.exe", StringComparison.OrdinalIgnoreCase))
                                        mask |= MEDIA_MASK_SPOTIFY;
                                    else if ((mask & MEDIA_MASK_YANDEX) == 0 && string.Equals(exe, "yandexmusic.exe", StringComparison.OrdinalIgnoreCase))
                                        mask |= MEDIA_MASK_YANDEX;
                                    else if ((mask & MEDIA_MASK_APPLE) == 0 && string.Equals(exe, "applemusic.exe", StringComparison.OrdinalIgnoreCase))
                                        mask |= MEDIA_MASK_APPLE;
                                    else if ((mask & MEDIA_MASK_AIMP) == 0 && string.Equals(exe, "aimp.exe", StringComparison.OrdinalIgnoreCase))
                                        mask |= MEDIA_MASK_AIMP;
                                    else if ((mask & MEDIA_MASK_FOOBAR) == 0 && string.Equals(exe, "foobar2000.exe", StringComparison.OrdinalIgnoreCase))
                                        mask |= MEDIA_MASK_FOOBAR;
                                    else if ((mask & MEDIA_MASK_BROWSER) == 0 &&
                                        (string.Equals(exe, "chrome.exe", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(exe, "msedge.exe", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(exe, "brave.exe", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(exe, "opera.exe", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(exe, "firefox.exe", StringComparison.OrdinalIgnoreCase)))
                                        mask |= MEDIA_MASK_BROWSER;

                                    if (mask == MEDIA_MASK_ALL) break;
                                }
                            } while (Process32Next(hSnap, ref pe));
                        }
                    }
                }
                catch { }
                finally
                {
                    if (hSnap != IntPtr.Zero && hSnap != new IntPtr(-1))
                    {
                        try { CloseHandle(hSnap); } catch { }
                    }
                }

                if (!ok)
                {
                    if (HasRunningProcess("Spotify")) mask |= MEDIA_MASK_SPOTIFY;
                    if (HasRunningProcess("YandexMusic")) mask |= MEDIA_MASK_YANDEX;
                    if (HasRunningProcess("AppleMusic")) mask |= MEDIA_MASK_APPLE;
                    if (HasRunningProcess("AIMP")) mask |= MEDIA_MASK_AIMP;
                    if (HasRunningProcess("foobar2000")) mask |= MEDIA_MASK_FOOBAR;
                    if (HasRunningProcess("chrome") || HasRunningProcess("msedge") || HasRunningProcess("brave") || HasRunningProcess("opera") || HasRunningProcess("firefox"))
                        mask |= MEDIA_MASK_BROWSER;
                }

                _mediaSnapMask = mask;
                _mediaSnapTick = now;
                _mediaSnapValid = true;
                return mask;
            }
        }

        private static bool HasRunningProcess(string name)
        {
            Process[] list = null;
            try
            {
                list = Process.GetProcessesByName(name);
                return list != null && list.Length > 0;
            }
            catch { return false; }
            finally
            {
                if (list != null)
                {
                    for (int i = 0; i < list.Length; i++)
                    {
                        try { list[i].Dispose(); } catch { }
                    }
                }
            }
        }

        public static bool IsMediaPlayerRunning(string source)
        {
            try
            {
                if (string.IsNullOrEmpty(source)) return false;
                string src = source.ToUpperInvariant();
                int reqBit = 0;
                if (src == "SPOTIFY") reqBit = MEDIA_MASK_SPOTIFY;
                else if (src == "YANDEXMUSIC") reqBit = MEDIA_MASK_YANDEX;
                else if (src == "APPLEMUSIC") reqBit = MEDIA_MASK_APPLE;
                else if (src == "AIMP") reqBit = MEDIA_MASK_AIMP;
                else if (src == "FOOBAR2000") reqBit = MEDIA_MASK_FOOBAR;
                else if (src == "YT MUSIC" || src == "YOUTUBE" || src == "SOUNDCLOUD" || src == "SPOTIFY WEB" || src == "YANDEX MUSIC")
                    reqBit = MEDIA_MASK_BROWSER;
                else
                    return false;

                return (GetRunningMediaMaskCached() & reqBit) != 0;
            }
            catch { }
            return false;
        }

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        public const byte VK_MEDIA_PREV_TRACK = 0xB1;
        public const byte VK_MEDIA_PLAY_PAUSE = 0xB3;

        public const uint WM_APPCOMMAND = 0x0319;
        public const int APPCOMMAND_MEDIA_NEXTTRACK = 11;
        public const int APPCOMMAND_MEDIA_PREVIOUSTRACK = 12;
        public const int APPCOMMAND_MEDIA_PLAY_PAUSE = 14;

        public static IntPtr FindMediaPlayerWindow(string preferredSource)
        {
            IntPtr visibleMatch = IntPtr.Zero;
            IntPtr anyMatch = IntPtr.Zero;
            try
            {
                string pref = (preferredSource ?? "").ToUpperInvariant();
                string targetProc = "";
                if (pref == "SPOTIFY") targetProc = "spotify";
                else if (pref == "YANDEXMUSIC") targetProc = "yandexmusic";
                else if (pref == "APPLEMUSIC") targetProc = "applemusic";
                else if (pref == "AIMP") targetProc = "aimp";
                else if (pref == "FOOBAR2000") targetProc = "foobar2000";

                EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
                {
                    // Skip untitled helper windows BEFORE OpenProcess lookup
                    int len = GetWindowTextLength(hWnd);
                    if (len <= 0) return true;

                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;
                    string proc = GetProcessNameFast(pid);
                    if (string.IsNullOrEmpty(proc)) return true;

                    bool isMatch = !string.IsNullOrEmpty(targetProc)
                        ? (proc == targetProc)
                        : (proc == "spotify" || proc == "yandexmusic" || proc == "applemusic" || proc == "aimp" || proc == "foobar2000");

                    if (!isMatch) return true;

                    if (IsWindowVisible(hWnd))
                    {
                        visibleMatch = hWnd;
                        return false;
                    }
                    if (anyMatch == IntPtr.Zero)
                    {
                        anyMatch = hWnd;
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return visibleMatch != IntPtr.Zero ? visibleMatch : anyMatch;
        }

        public static void SendMediaCommand(string preferredSource, int appCommand, byte fallbackVk)
        {
            try
            {
                // For browsers or auto-detect, hardware media key via Windows SMTC is instantaneous (0ms lag).
                bool isDesktopPlayer = !string.IsNullOrEmpty(preferredSource) &&
                    (preferredSource.IndexOf("Spotify", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     preferredSource.IndexOf("AIMP", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     preferredSource.IndexOf("VLC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     preferredSource.IndexOf("foobar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     preferredSource.IndexOf("MusicBee", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     preferredSource.IndexOf("iTunes", StringComparison.OrdinalIgnoreCase) >= 0);
                if (isDesktopPlayer)
                {
                    IntPtr playerHwnd = FindMediaPlayerWindow(preferredSource);
                    if (playerHwnd != IntPtr.Zero)
                    {
                        PostMessage(playerHwnd, WM_APPCOMMAND, IntPtr.Zero, new IntPtr(appCommand << 16));
                        return;
                    }
                }
            }
            catch { }
            SendMediaKey(fallbackVk);
        }

        public static void SendMediaKey(byte vk)
        {
            try
            {
                byte scan = (byte)MapVirtualKey(vk, 0);
                keybd_event(vk, scan, 0x0001 /* KEYEVENTF_EXTENDEDKEY */, UIntPtr.Zero);
                keybd_event(vk, scan, 0x0001 | 0x0002 /* EXTENDEDKEY | KEYUP */, UIntPtr.Zero);
            }
            catch { }
        }

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        public static void EnablePerMonitorDpiV2()
        {
            try
            {
                // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = (IntPtr)(-4)
                // Ensures 1:1 physical pixel accuracy on mixed-DPI 2, 3, 4+ monitor setups (4K + 1080p + Portrait)
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch { }
            try { SetProcessDPIAware(); } catch { }
        }

        public static Screen[] GetOrderedScreens()
        {
            Screen[] raw = Screen.AllScreens;
            if (raw == null || raw.Length <= 1) return raw ?? new Screen[0];
            Array.Sort(raw, delegate(Screen a, Screen b)
            {
                if (a.Primary && !b.Primary) return -1;
                if (!a.Primary && b.Primary) return 1;
                int cmpX = a.Bounds.X.CompareTo(b.Bounds.X);
                if (cmpX != 0) return cmpX;
                return a.Bounds.Y.CompareTo(b.Bounds.Y);
            });
            return raw;
        }

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private static readonly object _telemetryLock = new object();
        private static ulong _prevIdle, _prevKernel, _prevUser;
        private static int _telemetryTick;
        private static bool _telemetryValid;
        private static int _cachedCpuPct, _cachedRamPct;
        private static double _cachedRamUsedGb, _cachedRamTotalGb;
        private static ulong ToU64(FILETIME ft) { return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime; }

        public static void GetSystemTelemetry(out int cpuPct, out int ramPct, out double ramUsedGb, out double ramTotalGb)
        {
            cpuPct = 0; ramPct = 0; ramUsedGb = 0; ramTotalGb = 0;
            try
            {
                lock (_telemetryLock)
                {
                    int now = Environment.TickCount;
                    if (_telemetryValid && unchecked((uint)(now - _telemetryTick)) < 250u)
                    {
                        cpuPct = _cachedCpuPct;
                        ramPct = _cachedRamPct;
                        ramUsedGb = _cachedRamUsedGb;
                        ramTotalGb = _cachedRamTotalGb;
                        return;
                    }

                    FILETIME idle, kernel, user;
                    if (GetSystemTimes(out idle, out kernel, out user))
                    {
                        ulong i = ToU64(idle), k = ToU64(kernel), u = ToU64(user);
                        if (_prevKernel != 0 && i >= _prevIdle && k >= _prevKernel && u >= _prevUser)
                        {
                            ulong di = i - _prevIdle;
                            ulong dk = k - _prevKernel;
                            ulong du = u - _prevUser;
                            ulong total = dk + du;
                            if (total > 0 && total >= di)
                            {
                                double busy = (double)(total - di) / (double)total * 100.0;
                                _cachedCpuPct = Math.Max(0, Math.Min(100, (int)Math.Round(busy)));
                            }
                        }
                        _prevIdle = i; _prevKernel = k; _prevUser = u;
                    }
                    MEMORYSTATUSEX ms = new MEMORYSTATUSEX();
                    ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                    if (GlobalMemoryStatusEx(ref ms))
                    {
                        _cachedRamPct = (int)ms.dwMemoryLoad;
                        _cachedRamTotalGb = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                        _cachedRamUsedGb = (ms.ullTotalPhys - ms.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                    }
                    _telemetryTick = now;
                    _telemetryValid = true;

                    cpuPct = _cachedCpuPct;
                    ramPct = _cachedRamPct;
                    ramUsedGb = _cachedRamUsedGb;
                    ramTotalGb = _cachedRamTotalGb;
                }
            }
            catch { }
        }

        public static void ForceForegroundWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            uint curTid = 0;
            uint fgTid = 0;
            bool attached = false;
            try
            {
                IntPtr fg = GetForegroundWindow();
                curTid = GetCurrentThreadId();
                uint fgPid;
                fgTid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out fgPid) : 0;
                if (fgTid != 0 && fgTid != curTid)
                {
                    attached = AttachThreadInput(curTid, fgTid, true);
                }
                if (IsIconic(hwnd)) ShowWindow(hwnd, 9 /* SW_RESTORE */);
                else ShowWindow(hwnd, 5 /* SW_SHOW */);
                BringWindowToTop(hwnd);
                bool ok = SetForegroundWindow(hwnd);
                if (!ok)
                {
                    // Unlock Windows foreground lock via harmless VK_MENU (Alt) tap
                    keybd_event(0x12, 0, 0, UIntPtr.Zero);
                    keybd_event(0x12, 0, 2 /* KEYEVENTF_KEYUP */, UIntPtr.Zero);
                    BringWindowToTop(hwnd);
                    SetForegroundWindow(hwnd);
                }
            }
            catch { }
            finally
            {
                if (attached)
                {
                    try { AttachThreadInput(curTid, fgTid, false); } catch { }
                }
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void EnableDarkTitleBar(IntPtr hwnd)
        {
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref useDark, 4) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref useDark, 4);
                }
            }
            catch { }
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);

        private static int _trimInProgress = 0;

        public static void TrimMemory()
        {
            if (System.Threading.Interlocked.CompareExchange(ref _trimInProgress, 1, 0) != 0)
                return;
            try
            {
                // Non-blocking optimized GC avoids stalling UI / 120Hz animations (zero synchronous GC.WaitForPendingFinalizers)
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false);
                // Direct Win32 pseudo-handle avoids Process.GetCurrentProcess() managed/native handle allocation leak
                SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
            finally
            {
                System.Threading.Interlocked.Exchange(ref _trimInProgress, 0);
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [StructLayout(LayoutKind.Sequential)]
        public struct NCCALCSIZE_PARAMS
        {
            public RECT rgrc0;
            public RECT rgrc1;
            public RECT rgrc2;
            public IntPtr lppos;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        public static void StartWindowHitAction(IntPtr hwnd, int htCode)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                ReleaseCapture();
                SendMessage(hwnd, 0x00A1 /* WM_NCLBUTTONDOWN */, new IntPtr(htCode), IntPtr.Zero);
            }
            catch { }
        }

        public static void StartWindowDrag(IntPtr hwnd)
        {
            StartWindowHitAction(hwnd, 2 /* HTCAPTION */);
        }

        public static void EnableRoundedCorners(IntPtr hwnd)
        {
            try
            {
                int pref = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref pref, 4);
            }
            catch { }
        }

        [DllImport("user32.dll")]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll")]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_CHILD = 0x40000000;
        public const int WS_VISIBLE = 0x10000000;
        public const int WS_CLIPSIBLINGS = 0x04000000;
        public const int WS_CLIPCHILDREN = 0x02000000;

        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TRANSPARENT = 0x00000020;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        /// <summary>
        /// Spawns and locates the WorkerW window behind desktop icons (SHELLDLL_DefView).
        /// Supports both Windows 10/11 classic WorkerW and Windows 11 24H2+ Progman-hosted WorkerW.
        /// </summary>
        public static IntPtr GetDesktopWorkerW()
        {
            IntPtr progman = FindWindow("Progman", null);
            if (progman == IntPtr.Zero) return IntPtr.Zero;

            IntPtr result = IntPtr.Zero;
            // Send 0x052C to Progman to spawn the WorkerW behind desktop icons
            SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(0x1), 0x0, 1000, out result);
            SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0x0, 1000, out result);

            IntPtr workerw = IntPtr.Zero;

            // Classic Windows 10/11: top-level WorkerW sibling after the window holding SHELLDLL_DefView
            EnumWindows(delegate(IntPtr topHandle, IntPtr topParamHandle)
            {
                IntPtr shellView = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellView != IntPtr.Zero)
                {
                    workerw = FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
                    if (workerw != IntPtr.Zero) return false;
                }
                return true;
            }, IntPtr.Zero);

            if (workerw != IntPtr.Zero)
            {
                return workerw;
            }

            // Windows 11 24H2+ fallback: WorkerW may be a direct child of Progman
            IntPtr childWorker = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
            if (childWorker != IntPtr.Zero)
            {
                return childWorker;
            }

            // Ultimate fallback: Progman itself
            return progman;
        }

        public const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
        public const uint SPI_SETCLIENTAREAANIMATION = 0x1043;

        private static IntPtr FindClassicWorkerW(IntPtr progman)
        {
            IntPtr classicWorkerW = IntPtr.Zero;
            EnumWindows(delegate(IntPtr topHandle, IntPtr topParamHandle)
            {
                IntPtr shellView = FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellView != IntPtr.Zero && topHandle != progman)
                {
                    classicWorkerW = FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
                    if (classicWorkerW != IntPtr.Zero) return false;
                }
                return true;
            }, IntPtr.Zero);
            return classicWorkerW;
        }

        public static string AttachToDesktop(IntPtr formHandle, Rectangle monitorBounds)
        {
            IntPtr progman = FindWindow("Progman", null);
            IntPtr result = IntPtr.Zero;
            if (progman != IntPtr.Zero)
            {
                // Enable Windows client area animations ONLY if disabled, so Progman spawns WorkerW without redundant broadcasts
                try
                {
                    int animEnabled = 1;
                    SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, ref animEnabled, 0);
                    if (animEnabled == 0)
                    {
                        SystemParametersInfo(SPI_SETCLIENTAREAANIMATION, 0, new IntPtr(1), 0);
                    }
                }
                catch { }

                // Send both Win11 24H2+ (0xD, 0x1) and Classic Win10 (0, 0) spawn messages
                SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(0x1), 0x0, 1000, out result);
                SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0x0, 1000, out result);
            }

            Rectangle vs = SystemInformation.VirtualScreen;
            int relX = monitorBounds.X - vs.X;
            int relY = monitorBounds.Y - vs.Y;

            // Convert top-level WS_POPUP form to a proper WS_CHILD window for DWM composition
            int style = GetWindowLong(formHandle, GWL_STYLE);
            style = (style & ~WS_POPUP) | WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS | WS_CLIPCHILDREN;
            SetWindowLong(formHandle, GWL_STYLE, style);

            int exStyle = GetWindowLong(formHandle, GWL_EXSTYLE);
            SetWindowLong(formHandle, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);

            // 1. Check Classic Windows 10 / Windows 11 22H2-23H2 layout: top-level WorkerW sibling after SHELLDLL_DefView
            IntPtr classicWorkerW = FindClassicWorkerW(progman);
            if (classicWorkerW == IntPtr.Zero && progman != IntPtr.Zero)
            {
                // Brief wait for Explorer to finish spawning WorkerW on slower / first-run PCs
                System.Threading.Thread.Sleep(60);
                classicWorkerW = FindClassicWorkerW(progman);
            }

            if (classicWorkerW != IntPtr.Zero)
            {
                ShowWindow(classicWorkerW, 5 /* SW_SHOW */);
                SetParent(formHandle, classicWorkerW);
                RECT pRect;
                if (GetWindowRect(classicWorkerW, out pRect))
                {
                    relX = monitorBounds.X - pRect.Left;
                    relY = monitorBounds.Y - pRect.Top;
                }
                SetWindowPos(
                    formHandle,
                    IntPtr.Zero,
                    relX,
                    relY,
                    monitorBounds.Width,
                    monitorBounds.Height,
                    SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                return "ClassicWorkerW:" + classicWorkerW + " rel=" + relX + "," + relY;
            }

            // 2. Check Windows 11 24H2+ layout: SHELLDLL_DefView is a direct child of Progman
            IntPtr shellInProgman = progman != IntPtr.Zero ? FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null) : IntPtr.Zero;
            if (shellInProgman != IntPtr.Zero)
            {
                IntPtr childWorker = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
                SetParent(formHandle, progman);
                RECT pRect;
                if (GetWindowRect(progman, out pRect))
                {
                    relX = monitorBounds.X - pRect.Left;
                    relY = monitorBounds.Y - pRect.Top;
                }
                // Place strictly after SHELLDLL_DefView (behind icons, in front of static wallpaper WorkerW)
                SetWindowPos(
                    formHandle,
                    shellInProgman,
                    relX,
                    relY,
                    monitorBounds.Width,
                    monitorBounds.Height,
                    SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);

                if (childWorker != IntPtr.Zero)
                {
                    // Push static wallpaper WorkerW to HWND_BOTTOM so attaching Monitor 2 NEVER covers Monitor 1!
                    SetWindowPos(childWorker, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
                return "Win11_24H2_Progman:" + progman + " rel=" + relX + "," + relY + " Shell:" + shellInProgman + " ChildWorker:" + childWorker;
            }

            // 3. Fallback: attach to Progman directly (top of Progman children, NOT hidden under static wall)
            if (progman != IntPtr.Zero)
            {
                SetParent(formHandle, progman);
                RECT pRect;
                if (GetWindowRect(progman, out pRect))
                {
                    relX = monitorBounds.X - pRect.Left;
                    relY = monitorBounds.Y - pRect.Top;
                }
            }
            SetWindowPos(
                formHandle,
                IntPtr.Zero,
                relX,
                relY,
                monitorBounds.Width,
                monitorBounds.Height,
                SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            return "FallbackProgman:" + progman + " rel=" + relX + "," + relY;
        }

        public static void RefreshDesktopWallpaper()
        {
            // Ask Explorer to repaint desktop background when we detach
            SystemParametersInfo(0x0014 /* SPI_SETDESKWALLPAPER */, 0, IntPtr.Zero, 0x0002 /* SPIF_SENDCHANGE */);
        }

        public static bool IsDesktopFocused()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            StringBuilder sb = GetTlsSb(128);
            int len = GetClassName(fg, sb, sb.Capacity);
            return SbEquals(sb, len, "Progman") || SbEquals(sb, len, "WorkerW");
        }

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int pquns);

        /// <summary>
        /// True when a fullscreen Direct3D/OpenGL/Vulkan game, fullscreen video, or presentation mode is active.
        /// Used to ensure notifications and update prompts never interrupt gaming or video playback.
        /// </summary>
        public static bool IsUserInFullscreenMediaOrGame()
        {
            try
            {
                int state;
                if (SHQueryUserNotificationState(out state) == 0)
                {
                    // 2 = QUNS_BUSY, 3 = QUNS_RUNNING_D3D_FULL_SCREEN, 4 = QUNS_PRESENTATION_MODE
                    if (state == 2 || state == 3 || state == 4) return true;
                }
            }
            catch { }
            try
            {
                return IsFullscreenAppRunning(Screen.PrimaryScreen, false);
            }
            catch { return false; }
        }

        public static bool IsFullscreenAppRunning(Screen targetScreen, bool includeMaximized)
        {
            if (targetScreen == null) return false;
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || !IsWindowVisible(fg) || IsIconic(fg))
                return false;

            StringBuilder sb = GetTlsSb(256);
            int len = GetClassName(fg, sb, sb.Capacity);

            // Ignore desktop shell windows, overlays, toolwindows, and our own process
            if (SbEquals(sb, len, "Progman") ||
                SbEquals(sb, len, "WorkerW") ||
                SbEquals(sb, len, "Shell_TrayWnd") ||
                SbEquals(sb, len, "Shell_SecondaryTrayWnd") ||
                SbEquals(sb, len, "Windows.UI.Core.CoreWindow"))
                return false;

            int exStyle = GetWindowLong(fg, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0)
                return false;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0 || pid == _currentPid)
                return false;

            string procName = GetProcessNameFast(pid);
            if (procName == "explorer" || procName == "seelen-ui" || procName.Contains("nvidia") || procName == "glassfolders" || procName == "glassclockwidget")
                return false;

            RECT rect;
            if (!GetWindowRect(fg, out rect))
                return false;

            Rectangle winRect = new Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            if (winRect.Width <= 0 || winRect.Height <= 0)
                return false;

            Rectangle scrBounds = targetScreen.Bounds;
            Rectangle workArea = targetScreen.WorkingArea;

            bool coversFull = winRect.Left <= scrBounds.Left + 2 &&
                              winRect.Top <= scrBounds.Top + 2 &&
                              winRect.Right >= scrBounds.Right - 2 &&
                              winRect.Bottom >= scrBounds.Bottom - 2;

            if (coversFull) return true;

            if (includeMaximized)
            {
                bool coversWork = winRect.Left <= workArea.Left + 4 &&
                                  winRect.Top <= workArea.Top + 4 &&
                                  winRect.Right >= workArea.Right - 4 &&
                                  winRect.Bottom >= workArea.Bottom - 4;
                if (coversWork) return true;
            }

            return false;
        }
    }
}
