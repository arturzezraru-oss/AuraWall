using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AuraWall
{
    public class UpdateCheckResult
    {
        public bool HasUpdate { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string DownloadUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public bool CanLocalRebuild { get; set; }
        public bool HasNewerLocalBin { get; set; }
        public string Message { get; set; }
    }

    public static class AppUpdater
    {
        public const string CurrentVersion = "beta-0.2.1";
        public const string DefaultGitHubReleaseApi = "https://api.github.com/repos/arturzezraru-oss/AuraWall/releases/latest";

        public static Task<UpdateCheckResult> CheckAsync(string manifestUrl, string sourceDir)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrWhiteSpace(manifestUrl))
                {
                    manifestUrl = DefaultGitHubReleaseApi;
                }
                UpdateCheckResult res = new UpdateCheckResult
                {
                    CurrentVersion = CurrentVersion,
                    LatestVersion = CurrentVersion,
                    HasUpdate = false,
                    ReleaseNotes = ""
                };

                // 1. Check local workspace source / newer bin
                if (!string.IsNullOrWhiteSpace(sourceDir) && Directory.Exists(sourceDir))
                {
                    string buildScript = Path.Combine(sourceDir, "build.ps1");
                    res.CanLocalRebuild = File.Exists(buildScript);

                    string localBin = Path.Combine(sourceDir, "bin", "AuraWall.exe");
                    string runningExe = Application.ExecutablePath;
                    if (File.Exists(localBin) && !string.Equals(Path.GetFullPath(localBin), Path.GetFullPath(runningExe), StringComparison.OrdinalIgnoreCase))
                    {
                        DateTime binTime = File.GetLastWriteTimeUtc(localBin);
                        DateTime curTime = File.GetLastWriteTimeUtc(runningExe);
                        if (binTime > curTime.AddSeconds(2))
                        {
                            res.HasNewerLocalBin = true;
                            res.HasUpdate = true;
                            res.Message = "Найдена более новая локальная сборка в " + localBin;
                        }
                    }
                }

                // 2. Check remote manifest URL (custom JSON or GitHub Releases API)
                if (!string.IsNullOrWhiteSpace(manifestUrl))
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                        using (WebClient wc = new WebClient())
                        {
                            wc.Encoding = Encoding.UTF8;
                            wc.Headers.Add("User-Agent", "AuraWall-Updater/" + CurrentVersion);
                            string raw = wc.DownloadString(manifestUrl.Trim());
                            JavaScriptSerializer ser = new JavaScriptSerializer();
                            Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(raw);
                            if (obj != null)
                            {
                                string remoteVer = null;
                                string dlUrl = null;
                                string notes = "";

                                if (obj.ContainsKey("version"))
                                {
                                    remoteVer = Convert.ToString(obj["version"]);
                                    dlUrl = obj.ContainsKey("url") ? Convert.ToString(obj["url"]) : null;
                                    notes = obj.ContainsKey("notes") ? Convert.ToString(obj["notes"]) : "";
                                }
                                else if (obj.ContainsKey("tag_name"))
                                {
                                    // GitHub Releases API format
                                    remoteVer = Convert.ToString(obj["tag_name"]).TrimStart('v', 'V');
                                    notes = obj.ContainsKey("body") ? Convert.ToString(obj["body"]) : "";
                                    object[] assets = obj.ContainsKey("assets") ? obj["assets"] as object[] : null;
                                    if (assets != null)
                                    {
                                        foreach (object a in assets)
                                        {
                                            Dictionary<string, object> ad = a as Dictionary<string, object>;
                                            if (ad != null && ad.ContainsKey("browser_download_url"))
                                            {
                                                string u = Convert.ToString(ad["browser_download_url"]);
                                                if (u.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                                                {
                                                    dlUrl = u;
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }

                                if (!string.IsNullOrWhiteSpace(remoteVer))
                                {
                                    res.LatestVersion = remoteVer;
                                    res.DownloadUrl = dlUrl;
                                    res.ReleaseNotes = notes;
                                    if (IsNewerVersion(remoteVer, CurrentVersion) && !string.IsNullOrWhiteSpace(dlUrl))
                                    {
                                        res.HasUpdate = true;
                                        res.Message = "Доступна новая версия " + remoteVer;
                                    }
                                    else if (!res.HasUpdate)
                                    {
                                        res.Message = "У вас установлена последняя версия (" + CurrentVersion + ")";
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        res.Message = "Ошибка проверки URL: " + ex.Message;
                    }
                }
                else if (string.IsNullOrEmpty(res.Message))
                {
                    res.Message = res.CanLocalRebuild
                        ? "Локальный проект подключён — можно обновиться в 1 клик."
                        : "Укажите URL манифеста обновлений или папку проекта.";
                }

                return res;
            });
        }

        public static Task<string> StageFromUrlAsync(string downloadUrl)
        {
            return Task.Run(delegate
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                string stageExe = Path.Combine(Path.GetTempPath(), "AuraWall_update_" + DateTime.UtcNow.Ticks + ".exe");
                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "AuraWall-Updater/" + CurrentVersion);
                    wc.DownloadFile(downloadUrl, stageExe);
                }
                if (!File.Exists(stageExe) || new FileInfo(stageExe).Length < 50000)
                {
                    throw new Exception("Скачанный файл повреждён или слишком мал.");
                }
                return stageExe;
            });
        }

        public static Task<string> StageFromLocalAsync(string sourceDir, bool rebuild)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
                    throw new Exception("Папка исходников не найдена: " + sourceDir);

                string stageExe = Path.Combine(Path.GetTempPath(), "AuraWall_update_" + DateTime.UtcNow.Ticks + ".exe");
                string buildScript = Path.Combine(sourceDir, "build.ps1");

                if (rebuild && File.Exists(buildScript))
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\" -OutExe \"{1}\"", buildScript, stageExe),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    };
                    using (Process proc = Process.Start(psi))
                    {
                        string stdOut = proc.StandardOutput.ReadToEnd();
                        string stdErr = proc.StandardError.ReadToEnd();
                        proc.WaitForExit(60000);
                        if (proc.ExitCode != 0 || !File.Exists(stageExe))
                        {
                            throw new Exception("Ошибка сборки: " + (string.IsNullOrWhiteSpace(stdErr) ? stdOut : stdErr));
                        }
                    }
                }
                else
                {
                    string localBin = Path.Combine(sourceDir, "bin", "AuraWall.exe");
                    if (!File.Exists(localBin))
                        throw new Exception("Файл не найден: " + localBin);
                    File.Copy(localBin, stageExe, true);
                }

                return stageExe;
            });
        }

        /// <summary>
        /// Launches a lightweight detached batch script that waits for the current process to exit,
        /// replaces the running AuraWall.exe in place, refreshes cached UI, and restarts AuraWall.
        /// </summary>
        public static void LaunchSelfSwapAndRestart(string stagedExePath)
        {
            string targetExe = Application.ExecutablePath;
            string cachedUiDir = Path.Combine(ConfigStore.DataDir, "ui");
            string swapBat = Path.Combine(Path.GetTempPath(), "aurawall_swap_" + DateTime.UtcNow.Ticks + ".cmd");
            int pid = Process.GetCurrentProcess().Id;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 65001 >nul");
            sb.AppendLine("setlocal");
            sb.AppendLine(":waitloop");
            sb.AppendLine("tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul");
            sb.AppendLine("if not errorlevel 1 (");
            sb.AppendLine("  timeout /t 1 /nobreak >nul");
            sb.AppendLine("  goto waitloop");
            sb.AppendLine(")");
            sb.AppendLine("if exist \"" + cachedUiDir + "\" rmdir /s /q \"" + cachedUiDir + "\" >nul 2>&1");
            sb.AppendLine("set tries=0");
            sb.AppendLine(":copyloop");
            sb.AppendLine("copy /y \"" + stagedExePath + "\" \"" + targetExe + "\" >nul 2>&1");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  set /a tries+=1");
            sb.AppendLine("  if %tries% LSS 6 (");
            sb.AppendLine("    timeout /t 1 /nobreak >nul");
            sb.AppendLine("    goto copyloop");
            sb.AppendLine("  )");
            sb.AppendLine(")");
            sb.AppendLine("del /f /q \"" + stagedExePath + "\" >nul 2>&1");
            sb.AppendLine("start \"\" \"" + targetExe + "\"");
            sb.AppendLine("del /f /q \"%~f0\" >nul 2>&1");

            File.WriteAllText(swapBat, sb.ToString(), new UTF8Encoding(false));

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + swapBat + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi);
        }

        private static string ExtractNumericVersion(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "0.0.0";
            string t = s.Trim();
            if (t.StartsWith("beta-", StringComparison.OrdinalIgnoreCase)) t = t.Substring(5);
            else if (t.StartsWith("beta ", StringComparison.OrdinalIgnoreCase)) t = t.Substring(5);
            t = t.TrimStart('v', 'V', ' ');
            int dash = t.IndexOf('-');
            if (dash > 0) t = t.Substring(0, dash);
            return t;
        }

        private static bool IsNewerVersion(string remote, string current)
        {
            try
            {
                Version r = new Version(ExtractNumericVersion(remote));
                Version c = new Version(ExtractNumericVersion(current));
                return r > c;
            }
            catch
            {
                return !string.Equals(remote.Trim(), current.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
