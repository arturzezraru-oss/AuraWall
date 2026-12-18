using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace AuraWall
{
    static class Program
    {
        private static Mutex _mutex;

        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        [STAThread]
        static void Main(string[] args)
        {
            try { System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; } catch { }
            try { timeBeginPeriod(1); } catch { }
            try
            {
                AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
                EnsureNativeLoader();

                RunApp(args);
            }
            finally
            {
                try { ShellNative.SetWindowsTaskbarVisible(true); } catch { }
                try { timeEndPeriod(1); } catch { }
            }
        }

        private static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name + ".dll";
            Assembly self = Assembly.GetExecutingAssembly();
            using (Stream s = self.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                byte[] data = new byte[s.Length];
                s.Read(data, 0, data.Length);
                return Assembly.Load(data);
            }
        }

        private static void EnsureNativeLoader()
        {
            try
            {
                string loaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebView2Loader.dll");
                if (!File.Exists(loaderPath))
                {
                    Assembly self = Assembly.GetExecutingAssembly();
                    using (Stream s = self.GetManifestResourceStream("WebView2Loader.dll"))
                    {
                        if (s != null)
                        {
                            using (FileStream fs = File.Create(loaderPath))
                            {
                                s.CopyTo(fs);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        static void RunApp(string[] args)
        {
            // Phase 4A: Headless CLI batch conversion mode (AuraWall.exe --convert <files...> --to <ext> [options])
            if (args != null && args.Contains("--convert"))
            {
                Environment.ExitCode = RunHeadlessCliConvert(args);
                return;
            }

            // Phase 4A: Explorer context-menu / shell IPC (--radial <files...>)
            bool isRadialLaunch = args != null && args.Contains("--radial");
            if (isRadialLaunch)
            {
                try
                {
                    var rFiles = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (args[i] != "--radial" && File.Exists(args[i])) rFiles.Add(args[i]);
                    }
                    if (rFiles.Count > 0)
                    {
                        Directory.CreateDirectory(ConfigStore.DataDir);
                        File.WriteAllLines(Path.Combine(ConfigStore.DataDir, "radial_ipc.txt"), rFiles.ToArray(), System.Text.Encoding.UTF8);
                    }
                }
                catch { }
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                LogError("ThreadException: " + e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                LogError("UnhandledException: " + e.ExceptionObject);
            };

            try
            {
                bool createdNew;
                _mutex = new Mutex(true, "AuraWall_SingleInstance_Mutex_V1", out createdNew);
                if (!createdNew)
                {
                    if (isRadialLaunch)
                    {
                        uint radMsg = Win32Desktop.RegisterWindowMessage("AuraWall_OpenRadial_V1");
                        Win32Desktop.PostMessage(Win32Desktop.HWND_BROADCAST, radMsg, IntPtr.Zero, IntPtr.Zero);
                    }
                    else if (!args.Contains("--minimized"))
                    {
                        uint wakeMsg = Win32Desktop.RegisterWindowMessage("AuraWall_ShowMainWindow_V1");
                        Win32Desktop.PostMessage(Win32Desktop.HWND_BROADCAST, wakeMsg, IntPtr.Zero, IntPtr.Zero);
                    }
                    return;
                }

                // Briefly boost process priority during startup so live wallpapers initialize before heavy apps
                try
                {
                    Process cur = Process.GetCurrentProcess();
                    cur.PriorityClass = ProcessPriorityClass.AboveNormal;
                    System.Threading.Tasks.Task.Delay(6000).ContinueWith(delegate
                    {
                        try { cur.PriorityClass = ProcessPriorityClass.Normal; } catch { }
                    });
                }
                catch { }

                Win32Desktop.EnablePerMonitorDpiV2();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                if (!EnsureWebView2RuntimeInstalled())
                {
                    return;
                }

                WallpaperEngine engine = new WallpaperEngine();
                MainForm mainForm = new MainForm(engine);

                // Self-healing tray restore: if MainForm was ever disposed externally, recreate it seamlessly
                engine.OnShowMainWindow += delegate
                {
                    if (mainForm == null || mainForm.IsDisposed)
                    {
                        mainForm = new MainForm(engine);
                        mainForm.Show();
                    }
                    mainForm.ShowFromTray();
                };

                bool startMin = args.Contains("--minimized") || engine.State.Settings.StartMinimized;
                mainForm.StartMinimizedOnLaunch = startMin;

                if (!startMin)
                {
                    mainForm.Show();
                }
                else
                {
                    IntPtr h = mainForm.Handle;
                    mainForm.ShowInTaskbar = false;
                    mainForm.Hide();
                    // Form.Load does not fire when Hide() is called before Show(), so kick off engine + UI init explicitly!
                    mainForm.BeginBackgroundInit();
                }

                // Decouple message loop from MainForm so closing/hiding UI NEVER kills desktop wallpapers
                Application.Run();

                GC.KeepAlive(_mutex);
            }
            catch (Exception ex)
            {
                LogError("Main fatal: " + ex);
                MessageBox.Show("Ошибка запуска AuraWall:\n" + ex.Message, "AuraWall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static int RunHeadlessCliConvert(string[] args)
        {
            try
            {
                var files = new System.Collections.Generic.List<string>();
                var opts = new ConvertJobOptions();
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a == "--convert") continue;
                    if (a == "--to" && i + 1 < args.Length) { opts.TargetFormat = args[++i].TrimStart('.').ToLowerInvariant(); continue; }
                    if (a == "--quality" && i + 1 < args.Length) { int q; if (int.TryParse(args[++i], out q)) opts.Quality = q; continue; }
                    if (a == "--max-width" && i + 1 < args.Length) { int mw; if (int.TryParse(args[++i], out mw)) opts.MaxWidth = mw; continue; }
                    if (a == "--rotate" && i + 1 < args.Length) { int rot; if (int.TryParse(args[++i], out rot)) opts.RotateDeg = rot; continue; }
                    if (a == "--nup" && i + 1 < args.Length) { int nup; if (int.TryParse(args[++i], out nup)) opts.PdfNUp = nup; continue; }
                    if (a == "--out" && i + 1 < args.Length) { opts.OutputDir = args[++i]; continue; }
                    if (a == "--aggregate" && i + 1 < args.Length) { opts.AggregateMode = args[++i]; continue; }
                    if (a == "--gray") { opts.Grayscale = true; continue; }
                    if (a == "--flip") { opts.FlipH = true; continue; }
                    if (a == "--strip") { opts.StripMetadata = true; continue; }
                    if (a == "--trash") { opts.MoveOriginalToTrash = true; continue; }
                    if (File.Exists(a)) files.Add(a);
                }
                if (files.Count == 0 || (string.IsNullOrEmpty(opts.TargetFormat) && string.IsNullOrEmpty(opts.AggregateMode)))
                    return 2;

                var eng = new EngineManager();
                var svc = new ConverterService(eng);
                var doneEvt = new ManualResetEventSlim(false);
                int errCount = 0;
                svc.OnQueueChanged += delegate(System.Collections.Generic.List<ConvertJobItem> jobs)
                {
                    if (jobs == null || jobs.Count == 0) return;
                    bool allDone = true;
                    int errs = 0;
                    for (int j = 0; j < jobs.Count; j++)
                    {
                        if (jobs[j].Status == "queued" || jobs[j].Status == "running") allDone = false;
                        else if (jobs[j].Status == "error") errs++;
                    }
                    if (allDone) { errCount = errs; doneEvt.Set(); }
                };
                svc.EnqueueBatch(files, opts);
                doneEvt.Wait(TimeSpan.FromMinutes(10));
                return errCount == 0 ? 0 : 1;
            }
            catch (Exception ex)
            {
                LogError("CLI Convert error: " + ex);
                return 1;
            }
        }

        private static bool EnsureWebView2RuntimeInstalled()
        {
            try
            {
                string ver = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString();
                if (!string.IsNullOrWhiteSpace(ver)) return true;
            }
            catch { }

            DialogResult dr = MessageBox.Show(
                "На этом компьютере не установлен компонент Microsoft Edge WebView2 Runtime, необходимый для работы живых обоев AuraWall.\n\nОткрыть официальную страницу скачивания Microsoft (установка займёт 30 секунд)?",
                "AuraWall — Требуется WebView2 Runtime",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr == DialogResult.Yes)
            {
                try { System.Diagnostics.Process.Start("https://go.microsoft.com/fwlink/p/?LinkId=2124703"); } catch { }
            }
            return false;
        }

        public static void LogError(string msg)
        {
            try
            {
                string path = Path.Combine(ConfigStore.DataDir, "startup.log");
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg + Environment.NewLine);
            }
            catch { }
        }
    }
}
