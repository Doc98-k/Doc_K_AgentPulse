using System.IO.Pipes;
using System.Text;
using AgentPulse.Services;
using AgentPulse.Tray;
using AgentPulse.Web;

namespace AgentPulse;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Any(a => a.Equals("--statusline-forward", StringComparison.OrdinalIgnoreCase)))
        {
            RunStatusLineForwarder(args);
            return;
        }

        bool headless = args.Any(a => a.Equals("--headless", StringComparison.OrdinalIgnoreCase));
        bool noWindow = args.Any(a => a.Equals("--no-browser", StringComparison.OrdinalIgnoreCase) || a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        int preferredPort = 17420;
        string? dataDirOverride = null;

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i].Equals("--port", StringComparison.OrdinalIgnoreCase) && int.TryParse(args[i + 1], out var p))
                preferredPort = p;
            if (args[i].Equals("--data-dir", StringComparison.OrdinalIgnoreCase))
                dataDirOverride = args[i + 1];
        }

        bool createdNew = false;
        using var singleInstanceMutex = headless
            ? null
            : new Mutex(true, @"Local\AgentPulse_SingleInstance_v1", out createdNew);

        if (!headless && singleInstanceMutex is not null && !createdNew)
        {
            TrySignalExistingInstance();
            return;
        }

        var storage = new StoragePaths(dataDirOverride);
        if (!headless)
        {
            try { ClaudeHookInstaller.RepairStaleHookIfNeeded(Environment.ProcessPath); } catch { }
        }
        var warehouse = new WarehouseStore(storage.WarehousePath);
        var keyStore = new DpapiKeyStore(storage.DataDirectory);
        using var tailer = new LogTailerService(warehouse, quotaCachePath: storage.QuotaCachePath);
        var inventory = new InventoryScannerService();
        using var hardware = new WindowsHardwareMonitorService();
        var llmPoller = new LocalLlmPollerService();
        var balancePoller = new ApiBalancePollerService(keyStore);

        var server = new DashboardServer(
            storage, warehouse, keyStore, tailer, inventory, hardware, llmPoller, balancePoller);

        server.StartAsync(preferredPort).GetAwaiter().GetResult();

        if (headless)
        {
            Console.WriteLine($"{AppInfo.Title} v{AppInfo.Version} headless listening on {server.LaunchUrl}");
            using var stopEvent = new ManualResetEventSlim(false);
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                stopEvent.Set();
            };
            AppDomain.CurrentDomain.ProcessExit += (_, _) => stopEvent.Set();
            stopEvent.Wait();
            server.DisposeAsync().AsTask().GetAwaiter().GetResult();
            return;
        }

        System.Windows.Forms.Application.EnableVisualStyles();
        System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
        var trayCtx = new TrayApplicationContext(server, storage.DataDirectory, !noWindow);

        using var pipeCts = new CancellationTokenSource();
        _ = ListenForActivationAsync(trayCtx, pipeCts.Token);

        System.Windows.Forms.Application.Run(trayCtx);

        pipeCts.Cancel();
        server.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private static void RunStatusLineForwarder(string[] args)
    {
        string stdinPayload = "";
        try
        {
            if (Console.IsInputRedirected)
                stdinPayload = Console.In.ReadToEnd();
        }
        catch { }

        if (!string.IsNullOrWhiteSpace(stdinPayload))
        {
            try
            {
                var storage = new StoragePaths();
                try
                {
                    var tmp = storage.ClaudeStatusLineLatestPath + $".{Environment.ProcessId}.tmp";
                    File.WriteAllText(tmp, stdinPayload, Encoding.UTF8);
                    File.Move(tmp, storage.ClaudeStatusLineLatestPath, overwrite: true);
                }
                catch { }

                int port = 17420;
                if (File.Exists(storage.ActivePortPath) && int.TryParse(File.ReadAllText(storage.ActivePortPath).Trim(), out var p) && p is >= 1024 and <= 65535)
                    port = p;

                using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(1000) };
                using var content = new StringContent(stdinPayload, Encoding.UTF8, "application/json");
                _ = http.PostAsync($"http://127.0.0.1:{port}/api/hooks/claude", content).GetAwaiter().GetResult();
            }
            catch { }
        }

        int b64Idx = Array.FindIndex(args, a => a.Equals("--then-b64", StringComparison.OrdinalIgnoreCase));
        if (b64Idx >= 0 && b64Idx + 1 < args.Length)
        {
            try
            {
                var origCmd = Encoding.UTF8.GetString(Convert.FromBase64String(args[b64Idx + 1]));
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {origCmd}",
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                using var child = System.Diagnostics.Process.Start(psi);
                if (child is not null)
                {
                    child.StandardInput.Write(stdinPayload);
                    child.StandardInput.Close();
                    var readTask = child.StandardOutput.ReadToEndAsync();
                    if (child.WaitForExit(1500))
                    {
                        var output = readTask.GetAwaiter().GetResult();
                        if (!string.IsNullOrEmpty(output))
                            Console.Write(output);
                    }
                    else
                    {
                        try { child.Kill(entireProcessTree: true); } catch { }
                    }
                }
            }
            catch { }
        }
    }

    private static string GetActivationPipeName()
    {
        var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(sid)))[..12];
        return $"AgentPulse_Activate_v1_{hash}";
    }

    private static void TrySignalExistingInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", GetActivationPipeName(), PipeDirection.Out);
            client.Connect(600);
            var msg = Encoding.UTF8.GetBytes("OPEN");
            client.Write(msg, 0, msg.Length);
        }
        catch { }
    }

    private static async Task ListenForActivationAsync(TrayApplicationContext trayCtx, CancellationToken ct)
    {
        var pipeName = GetActivationPipeName();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await pipe.WaitForConnectionAsync(ct);
                trayCtx.ShowMainWindow();
            }
            catch (OperationCanceledException) { break; }
            catch { }
        }
    }
}
