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

        [STAThread]
        static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
            EnsureNativeLoader();

            RunApp(args);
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
                    // If launched silently (e.g. fallback Run key after fast-logon task), exit quietly without popping up UI
                    if (!args.Contains("--minimized"))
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
