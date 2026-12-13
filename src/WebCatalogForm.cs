using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AuraWall
{
    public class WebCatalogForm : Form
    {
        private readonly WallpaperEngine _engine;
        private WebView2 _webView;
        private TextBox _urlBox;
        private Label _statusLabel;
        private bool _ready;
        private string _initialUrl;

        public WebCatalogForm(WallpaperEngine engine, string initialUrl)
        {
            _engine = engine;
            _initialUrl = string.IsNullOrWhiteSpace(initialUrl) ? "https://moewalls.com/" : initialUrl;

            Text = "AuraWall — Каталог сайтов живых обоев";
            Size = new Size(1280, 820);
            MinimumSize = new Size(920, 600);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(8, 13, 25);
            ForeColor = Color.FromArgb(241, 245, 249);
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildLayout();

            this.HandleCreated += delegate { Win32Desktop.EnableDarkTitleBar(this.Handle); };
            this.Shown += WebCatalogForm_Shown;
        }

        private void BuildLayout()
        {
            // Top bar 1: Navigation + URL + Install buttons
            Panel navBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(12, 18, 34),
                Padding = new Padding(8, 7, 8, 7)
            };

            Button btnBack = MakeBtn("◀", 34);
            btnBack.Click += delegate { if (_ready && _webView.CoreWebView2.CanGoBack) _webView.CoreWebView2.GoBack(); };

            Button btnFwd = MakeBtn("▶", 34);
            btnFwd.Click += delegate { if (_ready && _webView.CoreWebView2.CanGoForward) _webView.CoreWebView2.GoForward(); };

            Button btnReload = MakeBtn("⟳", 34);
            btnReload.Click += delegate { if (_ready) _webView.CoreWebView2.Reload(); };

            _urlBox = new TextBox
            {
                BackColor = Color.FromArgb(6, 10, 20),
                ForeColor = Color.FromArgb(241, 245, 249),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f),
                Width = 420,
                Height = 28
            };
            _urlBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    NavigateTo(_urlBox.Text);
                }
            };

            Button btnGo = MakeBtn("Перейти", 76);
            btnGo.Click += delegate { NavigateTo(_urlBox.Text); };

            Button btnSniff = MakeBtn("⚡ Поставить видео со страницы", 215, true);
            btnSniff.Click += delegate { SniffAndInstallVideoAsync(); };

            Button btnAsWeb = MakeBtn("🌐 Страницу как обои", 160);
            btnAsWeb.Click += delegate
            {
                if (!_ready) return;
                string url = _webView.CoreWebView2.Source;
                string title = _webView.CoreWebView2.DocumentTitle;
                WallpaperItem item = _engine.ImportUrl(title, url);
                if (item != null)
                {
                    _engine.ApplyWallpaper(item.Id, -1);
                    SetStatus("Установлено как Web-обои: " + item.Title);
                }
            };

            FlowLayoutPanel navFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            navFlow.Controls.AddRange(new Control[] { btnBack, btnFwd, btnReload, _urlBox, btnGo, btnSniff, btnAsWeb });
            navBar.Controls.Add(navFlow);

            // Top bar 2: Quick live-wallpaper sites
            Panel sitesBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Color.FromArgb(9, 14, 28),
                Padding = new Padding(8, 4, 8, 4)
            };
            FlowLayoutPanel siteFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            Label lblSites = new Label
            {
                Text = "Сайты:",
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Padding = new Padding(2, 6, 6, 0)
            };
            siteFlow.Controls.Add(lblSites);

            AddSiteButton(siteFlow, "MoeWalls", "https://moewalls.com/");
            AddSiteButton(siteFlow, "MotionBGs", "https://motionbgs.com/");
            AddSiteButton(siteFlow, "MyLiveWallpapers", "https://mylivewallpapers.com/");
            AddSiteButton(siteFlow, "DesktopHut", "https://www.desktophut.com/");
            AddSiteButton(siteFlow, "Pexels Video", "https://www.pexels.com/videos/");
            AddSiteButton(siteFlow, "Pixabay Video", "https://pixabay.com/videos/");

            sitesBar.Controls.Add(siteFlow);

            // Bottom status bar
            Panel statusBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = Color.FromArgb(10, 16, 30),
                Padding = new Padding(10, 5, 10, 4)
            };
            _statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Consolas", 9f),
                Text = "Совет: нажмите Download на любом сайте — AuraWall автоматически перехватит файл и поставит его на рабочий стол!"
            };
            statusBar.Controls.Add(_statusLabel);

            // Embedded WebView2
            _webView = new WebView2();
            ((ISupportInitialize)_webView).BeginInit();
            _webView.Dock = DockStyle.Fill;
            _webView.DefaultBackgroundColor = Color.FromArgb(8, 13, 25);
            Controls.Add(_webView);
            ((ISupportInitialize)_webView).EndInit();

            Controls.Add(sitesBar);
            Controls.Add(navBar);
            Controls.Add(statusBar);
        }

        private void AddSiteButton(FlowLayoutPanel parent, string label, string url)
        {
            Button b = MakeBtn(label, 0);
            b.AutoSize = true;
            b.Padding = new Padding(8, 2, 8, 2);
            b.Height = 26;
            b.Click += delegate { NavigateTo(url); };
            parent.Controls.Add(b);
        }

        private Button MakeBtn(string text, int width, bool primary = false)
        {
            Button b = new Button
            {
                Text = text,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, primary ? FontStyle.Bold : FontStyle.Regular),
                BackColor = primary ? Color.FromArgb(0, 200, 225) : Color.FromArgb(22, 33, 58),
                ForeColor = primary ? Color.FromArgb(5, 8, 17) : Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 1, 3, 1)
            };
            if (width > 0) b.Width = width;
            b.FlatAppearance.BorderColor = primary ? Color.FromArgb(0, 240, 255) : Color.FromArgb(45, 65, 105);
            b.FlatAppearance.BorderSize = 1;
            return b;
        }

        private async void WebCatalogForm_Shown(object sender, EventArgs e)
        {
            Win32Desktop.EnableDarkTitleBar(this.Handle);
            if (_ready) return;

            try
            {
                string udf = Path.Combine(ConfigStore.DataDir, "WebView2_Catalog");
                if (!Directory.Exists(udf)) Directory.CreateDirectory(udf);
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, udf);
                await _webView.EnsureCoreWebView2Async(env);

                _webView.CoreWebView2.SourceChanged += delegate
                {
                    if (!IsDisposed) _urlBox.Text = _webView.CoreWebView2.Source;
                };

                // Block annoying ad pop-unders; keep same-site navigation inside this browser
                _webView.CoreWebView2.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs args)
                {
                    args.Handled = true;
                    try
                    {
                        Uri curUri = new Uri(_webView.CoreWebView2.Source);
                        Uri targetUri = new Uri(args.Uri);
                        if (string.Equals(curUri.Host, targetUri.Host, StringComparison.OrdinalIgnoreCase))
                        {
                            _webView.CoreWebView2.Navigate(args.Uri);
                        }
                        else
                        {
                            SetStatus("Заблокировано рекламное всплывающее окно: " + targetUri.Host);
                        }
                    }
                    catch { }
                };

                _webView.CoreWebView2.DownloadStarting += CoreWebView2_DownloadStarting;
                _ready = true;
                NavigateTo(_initialUrl);
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка браузера: " + ex.Message);
            }
        }

        public void NavigateTo(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            url = url.Trim();
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }
            _urlBox.Text = url;
            if (_ready && _webView.CoreWebView2 != null)
            {
                _webView.CoreWebView2.Navigate(url);
            }
        }

        private void CoreWebView2_DownloadStarting(object sender, CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                string fileName = Path.GetFileName(e.ResultFilePath);
                if (string.IsNullOrWhiteSpace(fileName)) fileName = "wallpaper_" + DateTime.UtcNow.Ticks + ".mp4";

                string ext = Path.GetExtension(fileName).ToLowerInvariant();
                bool isMedia = ext == ".mp4" || ext == ".webm" || ext == ".mkv" || ext == ".mov" ||
                               ext == ".gif" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp";

                if (!isMedia) return; // Let non-media downloads proceed normally

                string destPath = Path.Combine(ConfigStore.DownloadsDir, fileName);
                e.ResultFilePath = destPath;
                e.Handled = true; // Hide default browser download popup; AuraWall handles it natively!

                CoreWebView2DownloadOperation op = e.DownloadOperation;
                SetStatus("Скачивание обоев: " + fileName + "...");

                op.BytesReceivedChanged += delegate
                {
                    long total = op.TotalBytesToReceive.HasValue ? (long)op.TotalBytesToReceive.Value : 0L;
                    long recv = (long)op.BytesReceived;
                    if (total > 0)
                    {
                        int pct = (int)((recv * 100L) / total);
                        SetStatus(string.Format("Скачивание {0}: {1}% ({2:F1} MB)", fileName, pct, recv / 1048576.0));
                    }
                    else
                    {
                        SetStatus(string.Format("Скачивание {0}: {1:F1} MB...", fileName, recv / 1048576.0));
                    }
                };

                op.StateChanged += delegate
                {
                    if (op.State == CoreWebView2DownloadState.Completed)
                    {
                        WallpaperItem item = _engine.ImportLocalFile(destPath);
                        if (item != null)
                        {
                            _engine.ApplyWallpaper(item.Id, -1);
                            SetStatus("Готово! Обои «" + item.Title + "» добавлены в библиотеку и установлены на рабочий стол.");
                        }
                    }
                    else if (op.State == CoreWebView2DownloadState.Interrupted)
                    {
                        SetStatus("Скачивание прервано: " + op.InterruptReason);
                    }
                };
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка перехвата загрузки: " + ex.Message);
            }
        }

        private async void SniffAndInstallVideoAsync()
        {
            if (!_ready || _webView.CoreWebView2 == null) return;
            try
            {
                SetStatus("Поиск видео на странице...");
                string script = @"(function(){
                    var urls = [];
                    document.querySelectorAll('video').forEach(function(v){
                        if (v.currentSrc && v.currentSrc.indexOf('http') === 0) urls.push(v.currentSrc);
                        if (v.src && v.src.indexOf('http') === 0) urls.push(v.src);
                        v.querySelectorAll('source').forEach(function(s){
                            if (s.src && s.src.indexOf('http') === 0) urls.push(s.src);
                        });
                    });
                    return urls.length > 0 ? urls[0] : '';
                })()";

                string raw = await _webView.CoreWebView2.ExecuteScriptAsync(script);
                string videoUrl = raw != null ? raw.Trim('"') : "";
                if (string.IsNullOrWhiteSpace(videoUrl) || !videoUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    SetStatus("Прямое видео не найдено на этой странице — нажмите кнопку Download на самом сайте (AuraWall перехватит файл).");
                    return;
                }

                string title = _webView.CoreWebView2.DocumentTitle ?? "web_wallpaper";
                string safeName = SanitizeFileName(title);
                string ext = videoUrl.IndexOf(".webm", StringComparison.OrdinalIgnoreCase) >= 0 ? ".webm" : ".mp4";
                string destPath = Path.Combine(ConfigStore.DownloadsDir, safeName + "_" + (DateTime.UtcNow.Ticks % 10000) + ext);
                string referer = _webView.CoreWebView2.Source;

                SetStatus("Скачивание видео: " + safeName + ext + "...");
                await Task.Run(delegate
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                        if (!string.IsNullOrEmpty(referer)) wc.Headers.Add("Referer", referer);
                        wc.DownloadFile(videoUrl, destPath);
                    }
                });

                if (File.Exists(destPath) && new FileInfo(destPath).Length > 10000)
                {
                    WallpaperItem item = _engine.ImportLocalFile(destPath);
                    if (item != null)
                    {
                        _engine.ApplyWallpaper(item.Id, -1);
                        SetStatus("Установлено! «" + item.Title + "» добавлено в библиотеку и применено на рабочий стол.");
                    }
                }
                else
                {
                    SetStatus("Не удалось скачать видео напрямую — воспользуйтесь кнопкой Download на сайте.");
                }
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка захвата видео: " + ex.Message);
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "wallpaper";
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            if (name.Length > 48) name = name.Substring(0, 48).Trim();
            return string.IsNullOrWhiteSpace(name) ? "wallpaper" : name;
        }

        private void SetStatus(string msg)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(delegate { SetStatus(msg); })); } catch { }
                return;
            }
            _statusLabel.Text = msg;
        }
    }
}
