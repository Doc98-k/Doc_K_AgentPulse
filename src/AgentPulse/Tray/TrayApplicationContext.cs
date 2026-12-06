using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AgentPulse.Services;
using AgentPulse.Web;

namespace AgentPulse.Tray;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly DashboardServer _server;
    private readonly string _dataDir;
    private readonly Icon _appIcon;
    private readonly MainWindow _mainWindow;
    private readonly SynchronizationContext? _uiContext;

    public TrayApplicationContext(DashboardServer server, string dataDir, bool openWindowOnStart)
    {
        _server = server;
        _dataDir = dataDir;
        _uiContext = SynchronizationContext.Current;
        _appIcon = CreatePulseIcon();
        _mainWindow = new MainWindow(_server.LaunchUrl, _dataDir, _appIcon);

        var menu = new ContextMenuStrip();
        menu.Items.Add($"Open {AppInfo.Title}", null, (_, _) => ShowMainWindow());
        menu.Items.Add("Toggle Compact Window", null, (_, _) =>
        {
            ShowMainWindow();
            _mainWindow.SetCompactMode(!_mainWindow.IsCompact, notifyWebView: true);
        });
        menu.Items.Add("Open in External Browser", null, (_, _) => OpenExternalBrowser());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Toggle Privacy Mask", null, async (_, _) =>
        {
            try { await _server.TogglePrivacyMaskAsync(); } catch { }
        });
        menu.Items.Add("Toggle Local LLM Tap Proxy", null, async (_, _) =>
        {
            try { await _server.ToggleTapProxyAsync(); } catch { }
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Open Data Folder", null, (_, _) => OpenDataDir());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _trayIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = $"{AppInfo.Title} v{AppInfo.Version} (127.0.0.1:{_server.BoundPort})",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => ShowMainWindow();

        _server.OnAlertToast += HandleAlertToast;

        if (openWindowOnStart)
            ShowMainWindow();
    }

    private void HandleAlertToast(string title, string body)
    {
        void ShowBalloon()
        {
            try
            {
                var safeTitle = _server.CurrentSettings.PrivacyMask ? SecretRedactor.Redact(title, true, true) : title;
                var safeBody = _server.CurrentSettings.PrivacyMask ? SecretRedactor.Redact(body, true, true) : body;
                _trayIcon.ShowBalloonTip(5000, safeTitle, safeBody, ToolTipIcon.Warning);
            }
            catch { }
        }

        if (_uiContext is not null)
            _uiContext.Post(_ => ShowBalloon(), null);
        else
            ShowBalloon();
    }

    public void ShowMainWindow()
    {
        _mainWindow.BringToFrontFromTray();
    }

    private void OpenExternalBrowser()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _server.LaunchUrl,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void OpenDataDir()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _dataDir,
                UseShellExecute = true
            });
        }
        catch { }
    }

    protected override void ExitThreadCore()
    {
        _server.OnAlertToast -= HandleAlertToast;
        _mainWindow.ForceClose();
        _mainWindow.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _appIcon.Dispose();
        base.ExitThreadCore();
    }

    private static Icon CreatePulseIcon()
    {
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            var res = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Assets.app.ico", StringComparison.OrdinalIgnoreCase));
            if (res is not null)
            {
                using var stream = asm.GetManifestResourceStream(res);
                if (stream is not null)
                    return new Icon(stream, new Size(32, 32));
            }
        }
        catch { }

        using var bmp = new Bitmap(64, 64);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var path = new GraphicsPath();
        int r = 15;
        path.AddArc(3, 3, r, r, 180, 90);
        path.AddArc(61 - r, 3, r, r, 270, 90);
        path.AddArc(61 - r, 61 - r, r, r, 0, 90);
        path.AddArc(3, 61 - r, r, r, 90, 90);
        path.CloseFigure();

        using var bgBrush = new SolidBrush(Color.FromArgb(11, 16, 21));
        g.FillPath(bgBrush, path);

        using var borderPen = new Pen(Color.FromArgb(63, 212, 122), 2.4f);
        g.DrawPath(borderPen, path);

        using var pulsePen = new Pen(Color.White, 4.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pulsePen, new[]
        {
            new PointF(9, 36),
            new PointF(17, 36),
            new PointF(20.5f, 43),
            new PointF(28.5f, 14),
            new PointF(36.5f, 49),
            new PointF(43.5f, 27.5f),
            new PointF(47.5f, 36),
            new PointF(53.5f, 36)
        });

        using var dotBrush = new SolidBrush(Color.FromArgb(100, 210, 255));
        g.FillEllipse(dotBrush, 50, 32.5f, 7, 7);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
