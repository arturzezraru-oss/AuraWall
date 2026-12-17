using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AuraWall
{
    /// <summary>
    /// Phase 4B: 100% Local AI Tools for Offline File Converter:
    /// - Offline Whisper (.srt subtitle generation from video/audio via local whisper.cpp or whisper CLI + FFmpeg)
    /// - Local Ollama / OpenAI-compatible Translator (translates .srt, .txt, .md preserving subtitle timestamps)
    /// - Preset JSON validator for converter preset.json import/export
    /// </summary>
    public class LocalAiToolsService
    {
        private readonly EngineManager _engines;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };

        public event Action<string, int, string> OnProgress; // (statusKey, pct 0..100, detail)

        public LocalAiToolsService(EngineManager engines)
        {
            _engines = engines;
        }

        public string FindWhisperExecutable()
        {
            string[] candidates = new string[]
            {
                Path.Combine(EngineManager.EnginesDir, "whisper", "whisper-cli.exe"),
                Path.Combine(EngineManager.EnginesDir, "whisper", "main.exe"),
                Path.Combine(EngineManager.EnginesDir, "whisper", "whisper.exe")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i])) return candidates[i];
            }
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            string[] dirs = pathEnv.Split(';');
            string[] names = new string[] { "whisper-cli.exe", "whisper.exe" };
            for (int i = 0; i < dirs.Length; i++)
            {
                string d = dirs[i].Trim();
                if (string.IsNullOrEmpty(d)) continue;
                for (int n = 0; n < names.Length; n++)
                {
                    string full = Path.Combine(d, names[n]);
                    if (File.Exists(full)) return full;
                }
            }
            return "";
        }

        public Task<string> GenerateSubtitlesWhisperAsync(string mediaPath, string langCode)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrEmpty(mediaPath) || !File.Exists(mediaPath))
                    throw new Exception("Media file not found.");

                string whisperExe = FindWhisperExecutable();
                if (string.IsNullOrEmpty(whisperExe))
                    throw new Exception("Local Whisper CLI not found. Place whisper-cli.exe + ggml model in %LOCALAPPDATA%\\AuraWall\\engines\\whisper\\ or install whisper in PATH.");

                string ffmpeg = _engines != null ? _engines.GetExecutable("ffmpeg") : "";
                if (string.IsNullOrEmpty(ffmpeg))
                    throw new Exception("FFmpeg is required to extract 16kHz audio for Whisper.");

                Report("whisper", 15, "Extracting 16kHz mono WAV...");
                string tmpWav = Path.Combine(Path.GetTempPath(), "aw_whisp_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".wav");
                string dir = Path.GetDirectoryName(mediaPath) ?? "";
                string baseName = Path.GetFileNameWithoutExtension(mediaPath);
                string outBase = Path.Combine(dir, baseName);
                string outSrt = outBase + ".srt";

                try
                {
                    RunCli(ffmpeg, "-y -i \"" + mediaPath + "\" -ar 16000 -ac 1 -c:a pcm_s16le \"" + tmpWav + "\"", 180000);
                    Report("whisper", 45, "Transcribing locally with Whisper...");

                    string langFlag = string.IsNullOrEmpty(langCode) || langCode == "auto" ? "auto" : langCode;
                    string exeName = Path.GetFileName(whisperExe).ToLowerInvariant();
                    if (exeName.Contains("whisper-cli") || exeName == "main.exe")
                    {
                        string modelPath = FindWhisperModel(Path.GetDirectoryName(whisperExe));
                        if (string.IsNullOrEmpty(modelPath))
                            throw new Exception("Whisper ggml-*.bin model not found in " + Path.GetDirectoryName(whisperExe));
                        RunCli(whisperExe, "-m \"" + modelPath + "\" -l " + langFlag + " -osrt -of \"" + outBase + "\" -f \"" + tmpWav + "\"", 600000);
                    }
                    else
                    {
                        RunCli(whisperExe, "\"" + tmpWav + "\" --output_format srt --output_dir \"" + dir + "\"" + (langFlag != "auto" ? (" --language " + langFlag) : ""), 600000);
                        string produced = Path.Combine(dir, Path.GetFileNameWithoutExtension(tmpWav) + ".srt");
                        if (File.Exists(produced))
                        {
                            if (File.Exists(outSrt)) File.Delete(outSrt);
                            File.Move(produced, outSrt);
                        }
                    }

                    if (!File.Exists(outSrt)) throw new Exception("Whisper did not produce an .srt file.");
                    Report("whisper", 100, "Saved " + Path.GetFileName(outSrt));
                    return outSrt;
                }
                finally
                {
                    try { if (File.Exists(tmpWav)) File.Delete(tmpWav); } catch { }
                }
            });
        }

        private static string FindWhisperModel(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return "";
            string[] bins = Directory.GetFiles(dir, "*.bin");
            return bins.Length > 0 ? bins[0] : "";
        }

        public Task<string> TranslateDocumentLocalAsync(string filePath, string targetLang, string endpointUrl, string modelName)
        {
            return Task.Run(delegate
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                    throw new Exception("Source file not found.");

                string ep = string.IsNullOrWhiteSpace(endpointUrl) ? "http://127.0.0.1:11434/api/generate" : endpointUrl.Trim();
                // Strict local-only guard: never send user files to remote cloud servers
                Uri uri;
                if (!Uri.TryCreate(ep, UriKind.Absolute, out uri) || (!uri.IsLoopback && uri.Host != "localhost" && uri.Host != "127.0.0.1"))
                    throw new Exception("Local AI Translator only allows localhost / 127.0.0.1 endpoints.");

                string model = string.IsNullOrWhiteSpace(modelName) ? "llama3.2" : modelName.Trim();
                string lang = string.IsNullOrWhiteSpace(targetLang) ? "Ukrainian" : targetLang.Trim();

                string content = File.ReadAllText(filePath, Encoding.UTF8);
                string ext = (Path.GetExtension(filePath) ?? ".txt").ToLowerInvariant();
                bool isSrt = (ext == ".srt");

                // Split into safe ~2800 char chunks on double-newline boundaries
                List<string> chunks = SplitIntoChunks(content, 2800);
                StringBuilder result = new StringBuilder();

                for (int i = 0; i < chunks.Count; i++)
                {
                    int pct = 10 + (int)((i / (double)Math.Max(1, chunks.Count)) * 85.0);
                    Report("translate", pct, "Translating chunk " + (i + 1) + "/" + chunks.Count + " via " + model + "...");

                    string sysPrompt = isSrt
                        ? "Translate the following SRT subtitle block into " + lang + ". Keep ALL subtitle index numbers and timestamps (00:00:00,000 --> 00:00:00,000) EXACTLY unchanged. Output ONLY the translated SRT block, no commentary:\n\n"
                        : "Translate the following text accurately into " + lang + ". Preserve formatting and line breaks. Output ONLY the translation, no commentary:\n\n";

                    string translated = CallLocalLlm(ep, model, sysPrompt + chunks[i]);
                    if (result.Length > 0) result.Append("\r\n\r\n");
                    result.Append(translated.Trim());
                }

                string dir = Path.GetDirectoryName(filePath) ?? "";
                string name = Path.GetFileNameWithoutExtension(filePath);
                string langSlug = lang.Length >= 2 ? lang.Substring(0, 2).ToLowerInvariant() : "tr";
                string outPath = Path.Combine(dir, name + "_" + langSlug + ext);
                File.WriteAllText(outPath, result.ToString(), new UTF8Encoding(false));
                Report("translate", 100, "Saved " + Path.GetFileName(outPath));
                return outPath;
            });
        }

        private string CallLocalLlm(string endpoint, string model, string prompt)
        {
            bool isOpenAi = endpoint.IndexOf("/v1/chat/completions", StringComparison.OrdinalIgnoreCase) >= 0;
            string payload;
            if (isOpenAi)
            {
                payload = _json.Serialize(new
                {
                    model = model,
                    temperature = 0.2,
                    messages = new object[] { new { role = "user", content = prompt } }
                });
            }
            else
            {
                payload = _json.Serialize(new
                {
                    model = model,
                    prompt = prompt,
                    stream = false
                });
            }

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(endpoint);
            req.Method = "POST";
            req.ContentType = "application/json; charset=utf-8";
            req.Timeout = 180000;
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            req.ContentLength = bytes.Length;
            using (Stream reqStream = req.GetRequestStream())
                reqStream.Write(bytes, 0, bytes.Length);

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string body = sr.ReadToEnd();
                var dict = _json.Deserialize<Dictionary<string, object>>(body);
                if (dict == null) return "";
                if (!isOpenAi && dict.ContainsKey("response"))
                    return Convert.ToString(dict["response"]);
                if (isOpenAi && dict.ContainsKey("choices"))
                {
                    object[] choices = dict["choices"] as object[];
                    if (choices != null && choices.Length > 0)
                    {
                        var c0 = choices[0] as Dictionary<string, object>;
                        if (c0 != null && c0.ContainsKey("message"))
                        {
                            var msg = c0["message"] as Dictionary<string, object>;
                            if (msg != null && msg.ContainsKey("content"))
                                return Convert.ToString(msg["content"]);
                        }
                    }
                }
                return "";
            }
        }

        public static string ValidatePresetJson(string rawJson, out ConverterSettings parsed)
        {
            parsed = null;
            if (string.IsNullOrWhiteSpace(rawJson)) return "Empty preset JSON.";
            try
            {
                var js = new JavaScriptSerializer();
                var cfg = js.Deserialize<ConverterSettings>(rawJson);
                if (cfg == null) return "Invalid JSON structure.";
                if (cfg.Quality < 10 || cfg.Quality > 100) return "Quality must be between 10 and 100.";
                if (cfg.MaxWidth < 0 || cfg.MaxWidth > 16384) return "MaxWidth must be between 0 and 16384.";
                if (cfg.DisabledDomains == null) cfg.DisabledDomains = new List<string>();
                parsed = cfg;
                return "";
            }
            catch (Exception ex)
            {
                return "JSON parse error: " + ex.Message;
            }
        }

        private static List<string> SplitIntoChunks(string text, int maxChars)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            string[] blocks = text.Replace("\r\n", "\n").Split(new string[] { "\n\n" }, StringSplitOptions.None);
            StringBuilder cur = new StringBuilder();
            for (int i = 0; i < blocks.Length; i++)
            {
                if (cur.Length > 0 && cur.Length + blocks[i].Length + 2 > maxChars)
                {
                    list.Add(cur.ToString());
                    cur.Length = 0;
                }
                if (cur.Length > 0) cur.Append("\n\n");
                cur.Append(blocks[i]);
            }
            if (cur.Length > 0) list.Add(cur.ToString());
            return list;
        }

        private static void RunCli(string exe, string args, int timeoutMs)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) throw new Exception("Failed to launch " + Path.GetFileName(exe));
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); } catch { }
                    throw new Exception("Timed out running " + Path.GetFileName(exe));
                }
                if (p.ExitCode != 0)
                    throw new Exception(Path.GetFileName(exe) + " exited with code " + p.ExitCode);
            }
        }

        private void Report(string key, int pct, string detail)
        {
            var cb = OnProgress;
            if (cb != null)
            {
                try { cb(key, pct, detail); } catch { }
            }
        }
    }
}
