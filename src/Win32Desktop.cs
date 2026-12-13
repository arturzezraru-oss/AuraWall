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

        public static bool IsDesktopAttachmentHealthy(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return false;
            try
            {
                IntPtr parent = GetParent(hwnd);
                if (parent == IntPtr.Zero || !IsWindow(parent)) return false;
                StringBuilder sb = new StringBuilder(64);
                GetClassName(parent, sb, sb.Capacity);
                string cls = sb.ToString();
                if (cls != "Progman" && cls != "WorkerW") return false;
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
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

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

        private static ulong _prevIdle, _prevKernel, _prevUser;
        private static ulong ToU64(FILETIME ft) { return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime; }

        public static void GetSystemTelemetry(out int cpuPct, out int ramPct, out double ramUsedGb, out double ramTotalGb)
        {
            cpuPct = 0; ramPct = 0; ramUsedGb = 0; ramTotalGb = 0;
            try
            {
                FILETIME idle, kernel, user;
                if (GetSystemTimes(out idle, out kernel, out user))
                {
                    ulong i = ToU64(idle), k = ToU64(kernel), u = ToU64(user);
                    if (_prevKernel != 0)
                    {
                        ulong di = i - _prevIdle;
                        ulong dk = k - _prevKernel;
                        ulong du = u - _prevUser;
                        ulong total = dk + du;
                        if (total > 0)
                        {
                            double busy = (double)(total - di) / (double)total * 100.0;
                            cpuPct = Math.Max(0, Math.Min(100, (int)Math.Round(busy)));
                        }
                    }
                    _prevIdle = i; _prevKernel = k; _prevUser = u;
                }
                MEMORYSTATUSEX ms = new MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref ms))
                {
                    ramPct = (int)ms.dwMemoryLoad;
                    ramTotalGb = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    ramUsedGb = (ms.ullTotalPhys - ms.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                }
            }
            catch { }
        }

        public static void ForceForegroundWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                IntPtr fg = GetForegroundWindow();
                uint curTid = GetCurrentThreadId();
                uint fgPid;
                uint fgTid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out fgPid) : 0;
                bool attached = false;
                if (fgTid != 0 && fgTid != curTid)
                {
                    attached = AttachThreadInput(curTid, fgTid, true);
                }
                ShowWindow(hwnd, 9 /* SW_RESTORE */);
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
                if (attached)
                {
                    AttachThreadInput(curTid, fgTid, false);
                }
            }
            catch { }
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

        public static void TrimMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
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
            StringBuilder sb = new StringBuilder(256);
            GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();
            return cls == "Progman" || cls == "WorkerW";
        }

        public static bool IsFullscreenAppRunning(Screen targetScreen, bool includeMaximized)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || !IsWindowVisible(fg) || IsIconic(fg))
                return false;

            StringBuilder sb = new StringBuilder(256);
            GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();

            // Ignore desktop shell windows, overlays, toolwindows, and our own process
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "Windows.UI.Core.CoreWindow")
                return false;

            int exStyle = GetWindowLong(fg, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0)
                return false;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == (uint)Process.GetCurrentProcess().Id)
                return false;

            try
            {
                string procName = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant();
                if (procName == "explorer" || procName == "seelen-ui" || procName.Contains("nvidia") || procName == "glassfolders" || procName == "glassclockwidget")
                    return false;
            }
            catch { }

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
