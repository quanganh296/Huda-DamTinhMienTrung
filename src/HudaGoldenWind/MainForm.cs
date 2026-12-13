using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace HudaGoldenWind;

internal sealed class MainForm : Form
{
    private const string DefaultWindowTitle = "HUDA × JOJO: GOLDEN WIND — 24H Đậm Tình Miền Trung";
    private const string AllowedYoutubeHost = "www.youtube.com";
    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly string _runtimeRoot;
    private readonly string _settingsPath;
    private readonly bool _autoPlayOnLaunch;
    private readonly int? _overrideDurationSeconds;
    private readonly LocalAssetServer _assetServer;
    private readonly WebView2 _webView;
    private AppSettings _settings;

    private bool _isFullscreen;
    private FormWindowState _prevWindowState;
    private FormBorderStyle _prevBorderStyle;
    private Rectangle _prevBounds;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public MainForm(string runtimeRoot, bool autoPlayOnLaunch = false, int? overrideDurationSeconds = null)
    {
        _runtimeRoot = runtimeRoot;
        _autoPlayOnLaunch = autoPlayOnLaunch;
        _overrideDurationSeconds = overrideDurationSeconds;
        _settingsPath = Path.Combine(_runtimeRoot, "settings.json");
        _settings = AppSettings.Load(_settingsPath);
        if (_overrideDurationSeconds.HasValue)
        {
            _settings.DurationSeconds = _overrideDurationSeconds.Value;
            _settings.Clamp();
        }
        _assetServer = new LocalAssetServer();

        Text = DefaultWindowTitle;
        StartPosition = FormStartPosition.CenterScreen;
        Rectangle workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 760);
        int initW = Math.Min(1320, Math.Max(980, workArea.Width - 60));
        int initH = Math.Min(820, Math.Max(660, workArea.Height - 50));
        Size = new Size(initW, initH);
        MinimumSize = new Size(920, 620);
        BackColor = Color.FromArgb(4, 24, 16);
        KeyPreview = true;

        LoadEmbeddedIcon();

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(255, 4, 24, 16)
        };
        Controls.Add(_webView);

        HandleCreated += (_, _) => ApplyDarkTitleBar();
        Load += MainForm_Load;
        FormClosing += MainForm_FormClosing;
    }

    private void ApplyDarkTitleBar()
    {
        try
        {
            int useDark = 1;
            _ = DwmSetWindowAttribute(Handle, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
        }
        catch
        {
            // Safe to ignore on older Windows builds.
        }
    }

    private void LoadEmbeddedIcon()
    {
        try
        {
            using Stream? iconStream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("HudaGoldenWind.Assets.app.ico");
            if (iconStream is not null)
            {
                Icon = new Icon(iconStream);
            }
        }
        catch
        {
            // Continue with default icon if unavailable.
        }
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        try
        {
            string webViewDataDir = Path.Combine(_runtimeRoot, "WebView2");
            Directory.CreateDirectory(webViewDataDir);

            // Enable autoplay with sound and keep all browser cache strictly inside Drive D:
            var options = new CoreWebView2EnvironmentOptions(
                additionalBrowserArguments: "--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling --disable-renderer-backgrounding");

            CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: webViewDataDir,
                options: options);

            await _webView.EnsureCoreWebView2Async(env);

            CoreWebView2 core = _webView.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreDevToolsEnabled = true;

            core.WebMessageReceived += Core_WebMessageReceived;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.ContainsFullScreenElementChanged += Core_ContainsFullScreenElementChanged;

            core.Navigate(_assetServer.BaseUrl);
            _webView.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể khởi tạo Microsoft Edge WebView2 Runtime.\n\nChi tiết: {ex.Message}\n\nVui lòng đảm bảo WebView2 Runtime đã được cài đặt trên Windows.",
                "Huda × JoJo Golden Wind — Lỗi khởi tạo",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Close();
        }
    }

    private void Core_ContainsFullScreenElementChanged(object? sender, object e)
    {
        if (_webView.CoreWebView2.ContainsFullScreenElement != _isFullscreen)
        {
            ToggleFullscreen(_webView.CoreWebView2.ContainsFullScreenElement);
        }
    }

    private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        OpenSafeExternalUrl(e.Uri);
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(e.WebMessageAsJson);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("type", out JsonElement typeEl))
            {
                return;
            }

            string? msgType = typeEl.GetString();
            switch (msgType)
            {
                case "init":
                    SendInitPayload();
                    break;

                case "saveSettings":
                    HandleSaveSettings(root);
                    break;

                case "playbackState":
                    HandlePlaybackState(root);
                    break;

                case "toggleFullscreen":
                    bool? desired = root.TryGetProperty("fullscreen", out JsonElement fsEl)
                        ? fsEl.GetBoolean()
                        : null;
                    ToggleFullscreen(desired ?? !_isFullscreen);
                    break;

                case "openExternal":
                    if (root.TryGetProperty("url", out JsonElement urlEl))
                    {
                        OpenSafeExternalUrl(urlEl.GetString());
                    }
                    break;
            }
        }
        catch
        {
            // Ignore malformed bridge payloads.
        }
    }

    private void SendInitPayload()
    {
        var payload = new
        {
            type = "initData",
            settings = _settings,
            appDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar),
            maxDurationSeconds = AppSettings.MaxDurationSeconds,
            isFullscreen = _isFullscreen,
            autoPlay = _autoPlayOnLaunch
        };

        string json = JsonSerializer.Serialize(payload, JsonOptions);
        _webView.CoreWebView2.PostWebMessageAsJson(json);
    }

    private void HandleSaveSettings(JsonElement root)
    {
        if (!root.TryGetProperty("settings", out JsonElement settingsEl))
        {
            return;
        }

        var updated = JsonSerializer.Deserialize<AppSettings>(settingsEl.GetRawText(), JsonOptions);
        if (updated is null)
        {
            return;
        }

        updated.Clamp();
        _settings = updated;
        _settings.Save(_settingsPath);
    }

    private void HandlePlaybackState(JsonElement root)
    {
        bool isPlaying = root.TryGetProperty("isPlaying", out JsonElement playEl) && playEl.GetBoolean();
        bool keepAwake = !root.TryGetProperty("keepAwake", out JsonElement wakeEl) || wakeEl.GetBoolean();
        string? title = root.TryGetProperty("title", out JsonElement titleEl) ? titleEl.GetString() : null;

        if (isPlaying && keepAwake)
        {
            PowerManager.PreventSleep(keepDisplayOn: true);
        }
        else
        {
            PowerManager.AllowSleep();
        }

        Text = string.IsNullOrWhiteSpace(title) ? DefaultWindowTitle : title;
    }

    private void ToggleFullscreen(bool enable)
    {
        if (enable == _isFullscreen)
        {
            return;
        }

        if (enable)
        {
            _prevWindowState = WindowState;
            _prevBorderStyle = FormBorderStyle;
            _prevBounds = Bounds;

            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Normal;
            Bounds = Screen.FromControl(this).Bounds;
            _isFullscreen = true;
        }
        else
        {
            FormBorderStyle = _prevBorderStyle;
            WindowState = _prevWindowState;
            if (_prevWindowState == FormWindowState.Normal)
            {
                Bounds = _prevBounds;
            }
            _isFullscreen = false;
        }

        if (_webView.CoreWebView2 is not null)
        {
            string json = JsonSerializer.Serialize(new { type = "fullscreenChanged", isFullscreen = _isFullscreen }, JsonOptions);
            _webView.CoreWebView2.PostWebMessageAsJson(json);
        }
    }

    private static void OpenSafeExternalUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
            uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host.Equals(AllowedYoutubeHost, StringComparison.OrdinalIgnoreCase) ||
             uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) ||
             uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch
            {
                // Ignore shell launch errors.
            }
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        PowerManager.AllowSleep();
        _assetServer.Dispose();
    }
}
