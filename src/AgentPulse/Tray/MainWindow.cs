using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AgentPulse.Tray;

/// <summary>
/// Standalone native Windows desktop window hosting the embedded AgentPulse WebView2 UI.
/// Uses DWM dark obsidian title bar, high-DPI compact mode docking, and minimizes cleanly to tray on close.
/// </summary>
public sealed class MainWindow : Form
{
    private readonly string _targetUrl;
    private readonly Uri? _targetOriginUri;
    private readonly string _userDataFolder;
    private readonly WebView2 _webView;
    private readonly SynchronizationContext? _uiContext;
    private bool _allowClose;
    private bool _initialized;
    private bool _isCompact;
    private Rectangle _savedFullBounds;
    private FormWindowState _savedFullState = FormWindowState.Normal;

    public bool IsCompact => _isCompact;

    public MainWindow(string targetUrl, string dataDir, Icon? appIcon)
    {
        _targetUrl = targetUrl;
        Uri.TryCreate(targetUrl, UriKind.Absolute, out _targetOriginUri);
        _userDataFolder = Path.Combine(dataDir, "webview2");
        _uiContext = SynchronizationContext.Current;

        Text = $"{AppInfo.Title} v{AppInfo.Version}";
        Width = 1440;
        Height = 900;
        MinimumSize = new Size(1024, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(10, 10, 10);
        ForeColor = Color.FromArgb(237, 237, 237);
        if (appIcon is not null) Icon = appIcon;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(10, 10, 10)
        };
        Controls.Add(_webView);

        HandleCreated += (_, _) => ApplyDarkDwmTitleBar();
        Shown += async (_, _) => await EnsureInitializedAsync();
        FormClosing += OnFormClosing;
        // Ensure Win32 handle exists even if launched --minimized so InvokeRequired works safely from IPC threads
        _ = Handle;
    }

    private float DpiScale => DeviceDpi > 0 ? DeviceDpi / 96f : 1f;
    private int Scaled(int px) => Math.Max(1, (int)Math.Round(px * DpiScale));

    private void RunOnUi(Action action)
    {
        if (IsDisposed || Disposing) return;
        if (!InvokeRequired)
        {
            action();
            return;
        }
        if (_uiContext is not null)
        {
            _uiContext.Post(_ => { if (!IsDisposed && !Disposing) action(); }, null);
            return;
        }
        try
        {
            if (IsHandleCreated)
                BeginInvoke(() => { if (!IsDisposed && !Disposing) action(); });
        }
        catch { }
    }

    public void BringToFrontFromTray() => RunOnUi(() =>
    {
        _webView.Visible = true;
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
        PostHostState(_isCompact, TopMost);
    });

    public void ForceClose() => RunOnUi(() =>
    {
        _allowClose = true;
        Close();
    });

    public void SetCompactMode(bool compact, bool notifyWebView = false) => RunOnUi(() =>
    {
        if (_isCompact == compact)
        {
            if (notifyWebView) PostHostState(compact, TopMost);
            return;
        }

        if (compact)
        {
            _savedFullState = WindowState;
            if (WindowState == FormWindowState.Maximized)
                WindowState = FormWindowState.Normal;
            if (Bounds.Width >= Scaled(900) && Bounds.Height >= Scaled(600))
                _savedFullBounds = Bounds;

            _isCompact = true;
            var work = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(work.Width, Scaled(340)), Math.Min(work.Height, Scaled(440)));
            int w = Math.Min(Scaled(420), Math.Max(Scaled(360), work.Width - 24));
            int h = Math.Min(Scaled(680), Math.Max(420, work.Height - 24));
            w = Math.Min(w, work.Width);
            h = Math.Min(h, work.Height);
            int x = Math.Max(work.Left, work.Right - w - 16);
            int y = work.Top + 16;
            Bounds = new Rectangle(x, y, w, h);
        }
        else
        {
            _isCompact = false;
            TopMost = false;
            var work = Screen.FromControl(this).WorkingArea;
            var minFull = new Size(Math.Min(work.Width, Scaled(1024)), Math.Min(work.Height, Scaled(680)));

            bool savedValid = _savedFullBounds.Width >= Scaled(900) && _savedFullBounds.Height >= Scaled(600)
                && Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(_savedFullBounds));

            MinimumSize = new Size(320, 320);
            if (savedValid)
            {
                Bounds = _savedFullBounds;
            }
            else
            {
                int w = Math.Min(Scaled(1440), work.Width - 32);
                int h = Math.Min(Scaled(900), work.Height - 32);
                Bounds = new Rectangle(
                    work.Left + Math.Max(0, (work.Width - w) / 2),
                    work.Top + Math.Max(0, (work.Height - h) / 2),
                    w, h);
            }
            MinimumSize = minFull;
            if (_savedFullState == FormWindowState.Maximized)
                WindowState = FormWindowState.Maximized;
        }

        if (notifyWebView) PostHostState(_isCompact, TopMost);
    });

    public void SetAlwaysOnTop(bool topMost) => RunOnUi(() =>
    {
        TopMost = topMost;
        PostHostState(_isCompact, TopMost);
    });

    private void PostHostState(bool compact, bool topMost)
    {
        try
        {
            if (IsDisposed || Disposing || _webView.CoreWebView2 is null) return;
            var payload = JsonSerializer.Serialize(new { type = "hostState", compact, topMost });
            _webView.CoreWebView2.PostWebMessageAsJson(payload);
        }
        catch { }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            _webView.Visible = false;
            Hide();
        }
    }

    private bool IsAllowedDashboardOrigin(string? rawUri)
    {
        if (_targetOriginUri is null || string.IsNullOrWhiteSpace(rawUri)) return false;
        if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var uri)) return false;
        return string.Equals(uri.Scheme, _targetOriginUri.Scheme, StringComparison.OrdinalIgnoreCase) &&
               string.Equals(uri.Host, _targetOriginUri.Host, StringComparison.OrdinalIgnoreCase) &&
               uri.Port == _targetOriginUri.Port;
    }

    private static void OpenSafeHttpExternal(string? rawUri)
    {
        if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var uri)) return;
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return;
        try { Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true }); } catch { }
    }

    private async Task EnsureInitializedAsync()
    {
        if (_initialized || IsDisposed || Disposing) return;
        _initialized = true;

        try
        {
            Directory.CreateDirectory(_userDataFolder);
            var env = await CoreWebView2Environment.CreateAsync(null, _userDataFolder);
            if (IsDisposed || Disposing) return;

            await _webView.EnsureCoreWebView2Async(env);
            if (IsDisposed || Disposing || _webView.CoreWebView2 is null) return;

#if DEBUG
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            _webView.CoreWebView2.Settings.AreDevToolsEnabled = true;
#else
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
#endif
            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;

            _webView.CoreWebView2.NavigationStarting += (_, args) =>
            {
                if (!IsAllowedDashboardOrigin(args.Uri))
                {
                    args.Cancel = true;
                    OpenSafeHttpExternal(args.Uri);
                }
            };

            _webView.CoreWebView2.NavigationCompleted += (_, args) =>
            {
                if (args.IsSuccess)
                    PostHostState(_isCompact, TopMost);
            };

            _webView.CoreWebView2.WebMessageReceived += (_, args) =>
            {
                try
                {
                    if (!IsAllowedDashboardOrigin(args.Source)) return;
                    var json = args.WebMessageAsJson;
                    if (string.IsNullOrWhiteSpace(json)) return;
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    if (root.ValueKind != JsonValueKind.Object) return;
                    var msgType = root.TryGetProperty("type", out var tEl) ? tEl.GetString() : null;
                    if (msgType == "setCompact" && root.TryGetProperty("compact", out var cEl))
                    {
                        SetCompactMode(cEl.GetBoolean(), notifyWebView: false);
                    }
                    else if (msgType == "setAlwaysOnTop" && root.TryGetProperty("topMost", out var tmEl))
                    {
                        SetAlwaysOnTop(tmEl.GetBoolean());
                    }
                }
                catch { }
            };

            _webView.CoreWebView2.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                OpenSafeHttpExternal(args.Uri);
            };

            _webView.Source = new Uri(_targetUrl);
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            ShowWebViewFallback(ex.Message);
        }
    }

    private void ShowWebViewFallback(string errorMessage)
    {
        if (IsDisposed || Disposing) return;
        Controls.Remove(_webView);
        _webView.Dispose();

        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(10, 10, 10),
            Padding = new Padding(36)
        };
        var lbl = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Top,
            Height = 160,
            Font = new Font("Segoe UI", 11f),
            ForeColor = Color.FromArgb(237, 237, 237),
            Text = $"WebView2 initialization failed.\n\nReason: {errorMessage}\n\nOpen in default browser below or install Microsoft Edge WebView2 Runtime."
        };
        var btnBrowser = new Button
        {
            Text = "Open in Default Browser",
            Width = 220,
            Height = 38,
            Top = 212,
            Left = 36,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(24, 24, 24),
            ForeColor = Color.FromArgb(63, 212, 122)
        };
        btnBrowser.Click += (_, _) => OpenSafeHttpExternal(_targetUrl);
        panel.Controls.Add(lbl);
        panel.Controls.Add(btnBrowser);
        Controls.Add(panel);
    }

    private void ApplyDarkDwmTitleBar()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            int dark = 1;
            _ = DwmSetWindowAttribute(Handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref dark, sizeof(int));
            int captionBgr = 0x000A0A0A; // #0A0A0A obsidian
            _ = DwmSetWindowAttribute(Handle, 35 /* DWMWA_CAPTION_COLOR */, ref captionBgr, sizeof(int));
            int borderBgr = 0x002A2A2A;
            _ = DwmSetWindowAttribute(Handle, 34 /* DWMWA_BORDER_COLOR */, ref borderBgr, sizeof(int));
            int textBgr = 0x00EDEDED;
            _ = DwmSetWindowAttribute(Handle, 36 /* DWMWA_TEXT_COLOR */, ref textBgr, sizeof(int));
        }
        catch { }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
