using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentPulse.Models;
using AgentPulse.Services;

namespace AgentPulse.Web;

public sealed class DashboardServer : IAsyncDisposable
{
    private readonly StoragePaths _storage;
    private readonly WarehouseStore _warehouse;
    private readonly DpapiKeyStore _keyStore;
    private readonly LogTailerService _tailer;
    private readonly InventoryScannerService _inventory;
    private readonly WindowsHardwareMonitorService _hardware;
    private readonly LocalLlmPollerService _llmPoller;
    private readonly ApiBalancePollerService _balancePoller;
    private readonly LocalLlmTapProxyService _tapProxy;

    private AppSettingsState _settings;
    private readonly object _settingsLock = new();
    private readonly string _authToken;
    private readonly string _cookieSecret;
    private readonly object _snapLock = new();
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private List<InventoryItem> _cachedInventory = new();
    private DateTimeOffset _lastInventoryScanUtc = DateTimeOffset.MinValue;
    private DashboardSnapshot _latestSnapshot;
    private string _latestSnapshotJson = "{}";
    private long _snapshotVersion;
    private int _activeSseStreams;
    private WebApplication? _app;
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;

    private static readonly JsonSerializerOptions PascalJson = new();
    private static readonly JsonSerializerOptions CaseInsensitiveJson = new() { PropertyNameCaseInsensitive = true };

    public int BoundPort { get; private set; }
    public string LaunchUrl => $"http://127.0.0.1:{BoundPort}/auth?token={_authToken}";
    public AppSettingsState CurrentSettings { get { lock (_settingsLock) return CloneSettings(_settings, includeSecrets: false); } }

    public event Action<string, string>? OnAlertToast;

    private readonly HashSet<string> _notifiedAlerts = new(StringComparer.Ordinal);

    public DashboardServer(
        StoragePaths storage,
        WarehouseStore warehouse,
        DpapiKeyStore keyStore,
        LogTailerService tailer,
        InventoryScannerService inventory,
        WindowsHardwareMonitorService hardware,
        LocalLlmPollerService llmPoller,
        ApiBalancePollerService balancePoller)
    {
        _storage = storage;
        _warehouse = warehouse;
        _keyStore = keyStore;
        _tailer = tailer;
        _inventory = inventory;
        _hardware = hardware;
        _llmPoller = llmPoller;
        _balancePoller = balancePoller;

        _settings = NormalizeSettings(_storage.LoadSettings());
        _authToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        _cookieSecret = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        _tapProxy = new LocalLlmTapProxyService(
            () => { lock (_settingsLock) return _settings; },
            turn => _tailer.IngestLocalProxyTurn(turn));

        _latestSnapshot = new DashboardSnapshot
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            AppTitle = AppInfo.Title,
            AppVersion = AppInfo.Version,
            HostName = _settings.PrivacyMask ? "Local PC" : Environment.MachineName,
            DataDirectory = _settings.PrivacyMask ? SecretRedactor.Redact(_storage.DataDirectory, true, true) : _storage.DataDirectory,
            IsPortableMode = _storage.IsPortable,
            Settings = CloneSettings(_settings, includeSecrets: false)
        };
        _latestSnapshotJson = JsonSerializer.Serialize(_latestSnapshot, PascalJson);
    }

    public async Task StartAsync(int preferredPort = 17420)
    {
        Exception? lastErr = null;

        for (int port = preferredPort; port < preferredPort + 10; port++)
        {
            WebApplication? candidate = null;
            try
            {
                var builder = WebApplication.CreateSlimBuilder();
                builder.Logging.ClearProviders();
                builder.WebHost.ConfigureKestrel(k =>
                {
                    k.Listen(IPAddress.Loopback, port);
                });

                candidate = builder.Build();
                ConfigureRoutes(candidate);
                await candidate.StartAsync();

                _app = candidate;
                BoundPort = port;
                try { File.WriteAllText(_storage.ActivePortPath, port.ToString()); } catch { }
                break;
            }
            catch (Exception ex)
            {
                lastErr = ex;
                if (candidate is not null)
                {
                    try { await candidate.DisposeAsync(); } catch { }
                }
            }
        }

        if (_app is null)
            throw new InvalidOperationException($"Failed to bind AgentPulse dashboard port ({preferredPort}..{preferredPort + 9})", lastErr);

        _tailer.StartWatchers();
        _tailer.PollFiles(fullInitialScan: true);
        await RefreshSnapshotAsync(forceBalance: true, CancellationToken.None);

        bool proxyOn;
        int proxyPort;
        lock (_settingsLock)
        {
            proxyOn = _settings.LocalTapProxyEnabled;
            proxyPort = _settings.LocalTapProxyPort;
        }
        if (proxyOn)
            await _tapProxy.SyncStateAsync(true, proxyPort);

        _loopCts = new CancellationTokenSource();
        _loopTask = Task.Run(() => BackgroundRefreshLoopAsync(_loopCts.Token));
    }

    public async Task TogglePrivacyMaskAsync()
    {
        lock (_settingsLock)
        {
            var next = CloneSettings(_settings, includeSecrets: true);
            next.PrivacyMask = !next.PrivacyMask;
            _settings = NormalizeSettings(next);
            _storage.SaveSettings(_settings);
        }
        await RefreshSnapshotAsync(forceBalance: false, CancellationToken.None);
    }

    public async Task ToggleTapProxyAsync()
    {
        bool enabled;
        int port;
        lock (_settingsLock)
        {
            var next = CloneSettings(_settings, includeSecrets: true);
            next.LocalTapProxyEnabled = !next.LocalTapProxyEnabled;
            _settings = NormalizeSettings(next);
            _storage.SaveSettings(_settings);
            enabled = _settings.LocalTapProxyEnabled;
            port = _settings.LocalTapProxyPort;
        }
        await _tapProxy.SyncStateAsync(enabled, port);
        await RefreshSnapshotAsync(forceBalance: false, CancellationToken.None);
    }

    private void ConfigureRoutes(WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["Content-Security-Policy"] =
                "default-src 'self'; style-src 'self' 'unsafe-inline'; script-src 'self'; img-src 'self' data:; connect-src 'self';";
            await next();
        });

        app.MapGet("/", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx, allowCookieOnly: true))
            {
                if (IsLoopbackRequest(ctx) &&
                    ctx.Request.Query.TryGetValue("token", out var qTok) &&
                    FixedTimeEqualsSha256(qTok.ToString(), _authToken))
                {
                    var extraParams = new List<string>();
                    foreach (var kv in ctx.Request.Query)
                    {
                        if (!string.Equals(kv.Key, "token", StringComparison.OrdinalIgnoreCase))
                            extraParams.Add($"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value.ToString())}");
                    }
                    var nextTarget = extraParams.Count > 0 ? "/?" + string.Join("&", extraParams) : "/";
                    return Results.Redirect($"/auth?token={Uri.EscapeDataString(_authToken)}&next={Uri.EscapeDataString(nextTarget)}");
                }
                return Results.Content(RenderUnauthorizedHtml(), "text/html; charset=utf-8");
            }
            return ServeEmbedded("wwwroot.index.html", "text/html; charset=utf-8");
        });

        app.MapGet("/styles.css", () => ServeEmbedded("wwwroot.styles.css", "text/css; charset=utf-8"));
        app.MapGet("/app.js", () => ServeEmbedded("wwwroot.app.js", "application/javascript; charset=utf-8"));
        app.MapGet("/icon.svg", () => ServeEmbedded("wwwroot.icon.svg", "image/svg+xml; charset=utf-8"));
        app.MapGet("/guide-full.png", () => ServeEmbedded("wwwroot.guide-full.png", "image/png"));

        app.MapGet("/auth", (HttpContext ctx) =>
        {
            if (!IsAllowedHost(ctx) || !IsLoopbackRequest(ctx)) return Results.StatusCode(403);
            var token = ctx.Request.Query["token"].ToString();
            if (!FixedTimeEqualsSha256(token, _authToken))
                return Results.Unauthorized();

            ctx.Response.Cookies.Append("ap_session", _cookieSecret, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Path = "/"
            });
            var next = ctx.Request.Query["next"].ToString();
            if (IsSafeRelativeRedirect(next))
                return Results.Redirect(next);
            return Results.Redirect("/");
        });

        app.MapGet("/api/health", (HttpContext ctx) =>
        {
            if (!IsLoopbackRequest(ctx))
                return Results.Ok(new { status = "ok", title = AppInfo.Title, version = AppInfo.Version });

            return Results.Ok(new
            {
                status = "ok",
                title = AppInfo.Title,
                version = AppInfo.Version,
                port = BoundPort,
                tapProxyRunning = _tapProxy.IsRunning,
                tapProxyPort = _tapProxy.BoundPort
            });
        });

        app.MapGet("/api/snapshot", (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            string json;
            lock (_snapLock) { json = _latestSnapshotJson; }
            return Results.Text(json, "application/json; charset=utf-8");
        });

        app.MapGet("/api/stream", async (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx))
            {
                ctx.Response.StatusCode = 401;
                return;
            }
            if (Interlocked.Increment(ref _activeSseStreams) > 16)
            {
                Interlocked.Decrement(ref _activeSseStreams);
                ctx.Response.StatusCode = 429;
                return;
            }

            try
            {
                ctx.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
                ctx.Response.Headers.CacheControl = "no-cache";
                ctx.Response.Headers["X-Accel-Buffering"] = "no";

                long lastSentVer = -1;
                int ticksSinceKeepalive = 0;

                while (!ctx.RequestAborted.IsCancellationRequested)
                {
                    long ver;
                    string json;
                    lock (_snapLock)
                    {
                        ver = _snapshotVersion;
                        json = _latestSnapshotJson;
                    }

                    if (ver != lastSentVer)
                    {
                        await ctx.Response.WriteAsync($"event: snapshot\ndata: {json}\n\n", ctx.RequestAborted);
                        await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
                        lastSentVer = ver;
                        ticksSinceKeepalive = 0;
                    }
                    else if (++ticksSinceKeepalive >= 15)
                    {
                        await ctx.Response.WriteAsync(": keepalive\n\n", ctx.RequestAborted);
                        await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
                        ticksSinceKeepalive = 0;
                    }

                    try { await Task.Delay(1000, ctx.RequestAborted); }
                    catch (OperationCanceledException) { break; }
                }
            }
            finally
            {
                Interlocked.Decrement(ref _activeSseStreams);
            }
        });

        app.MapPost("/api/hooks/claude/install", async (HttpContext ctx) =>
        {
            if (!IsLoopbackRequest(ctx) || !IsAuthorized(ctx))
                return Results.StatusCode(IsAuthorized(ctx) ? 403 : 401);

            var exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                return Results.BadRequest(new { ok = false, message = "Executable path not found" });

            var res = ClaudeHookInstaller.Install(exePath);
            if (!res.Ok)
                return Results.BadRequest(new { ok = false, message = res.Message });

            await RefreshSnapshotAsync(forceBalance: false, ctx.RequestAborted);
            return Results.Ok(new { ok = true, message = res.Message, chained = res.Chained });
        });

        app.MapDelete("/api/hooks/claude/install", async (HttpContext ctx) =>
        {
            if (!IsLoopbackRequest(ctx) || !IsAuthorized(ctx))
                return Results.StatusCode(IsAuthorized(ctx) ? 403 : 401);

            bool ok = ClaudeHookInstaller.Uninstall();
            await RefreshSnapshotAsync(forceBalance: false, ctx.RequestAborted);
            return Results.Ok(new { ok });
        });

        app.MapPost("/api/hooks/claude", async (HttpContext ctx) =>
        {
            if (!IsTrustedLocalCliHook(ctx)) return Results.StatusCode(403);
            using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            _tailer.IngestClaudeHookJson(body);
            return Results.Ok(new { accepted = true });
        });

        app.MapPost("/api/settings", async (HttpContext ctx) =>
        {
            if (!IsAuthorized(ctx)) return Results.Unauthorized();
            var patch = await JsonSerializer.DeserializeAsync<AppSettingsState>(ctx.Request.Body, CaseInsensitiveJson);
            if (patch is null) return Results.BadRequest();

            bool isLoopback = IsLoopbackRequest(ctx);
            bool proxyOn;
            int proxyPort;
            AppSettingsState sanitized;

            lock (_settingsLock)
            {
                var next = CloneSettings(_settings, includeSecrets: true);
                var reqLang = string.Equals(patch.Language, "zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : patch.Language;
                next.Language = reqLang is "en" or "es" or "ja" or "ko" or "mn" or "ru" or "zh-CN" or "zh-TW" ? reqLang : next.Language;
                next.BillingMode = patch.BillingMode;
                next.PrivacyMask = patch.PrivacyMask;
                next.RedactSecrets = patch.RedactSecrets;
                next.PersistCoTText = patch.PersistCoTText;
                next.CompactMode = patch.CompactMode;
                next.AlwaysOnTop = patch.AlwaysOnTop;

                if (patch.SubscriptionPlans is { Count: > 0 })
                {
                    foreach (var kv in patch.SubscriptionPlans)
                        next.SubscriptionPlans[kv.Key] = kv.Value;
                }

                if (patch.EstimatedCapsUsd is { Count: > 0 })
                {
                    foreach (var kv in patch.EstimatedCapsUsd)
                    {
                        if (kv.Value > 0 && double.IsFinite(kv.Value))
                            next.EstimatedCapsUsd[kv.Key] = Math.Round(kv.Value, 2);
                        else
                            next.EstimatedCapsUsd.Remove(kv.Key);
                    }
                }

                // Security & local-host settings can ONLY be changed from loopback
                if (isLoopback)
                {
                    next.LocalTapProxyEnabled = patch.LocalTapProxyEnabled;
                    if (patch.LocalTapProxyPort is >= 1024 and <= 65535)
                        next.LocalTapProxyPort = patch.LocalTapProxyPort;
                    if (patch.ExtraWorkspaceRoots is { Count: > 0 })
                        next.ExtraWorkspaceRoots = patch.ExtraWorkspaceRoots.Where(r => !r.StartsWith(@"\\", StringComparison.Ordinal)).Take(12).ToList();
                }

                _settings = NormalizeSettings(next);
                _storage.SaveSettings(_settings);
                proxyOn = _settings.LocalTapProxyEnabled;
                proxyPort = _settings.LocalTapProxyPort;
                sanitized = CloneSettings(_settings, includeSecrets: false);
            }

            await _tapProxy.SyncStateAsync(proxyOn, proxyPort);
            await RefreshSnapshotAsync(forceBalance: false, ctx.RequestAborted);
            return Results.Json(sanitized, PascalJson);
        });

        app.MapPost("/api/keys", async (HttpContext ctx) =>
        {
            if (!IsLoopbackRequest(ctx) || !IsAuthorized(ctx))
                return Results.StatusCode(IsAuthorized(ctx) ? 403 : 401);

            using var doc = await JsonDocument.ParseAsync(ctx.Request.Body);
            var root = doc.RootElement;
            var provider = root.TryGetProperty("provider", out var p) ? p.GetString() : null;
            if (string.IsNullOrWhiteSpace(provider)) return Results.BadRequest();

            var apiKey = root.TryGetProperty("apiKey", out var k) ? k.GetString() : null;
            var extra = root.TryGetProperty("extraId", out var ex) ? ex.GetString() : null;
            double? budget = root.TryGetProperty("manualBudgetUsd", out var mb) && mb.ValueKind == JsonValueKind.Number
                ? mb.GetDouble()
                : null;

            _keyStore.SetCredential(provider, apiKey, extra, budget);
            _ = Task.Run(async () => { try { await RefreshSnapshotAsync(forceBalance: true, CancellationToken.None); } catch { } });
            return Results.Ok(new { saved = true });
        });

        app.MapDelete("/api/keys/{provider}", (HttpContext ctx, string provider) =>
        {
            if (!IsLoopbackRequest(ctx) || !IsAuthorized(ctx))
                return Results.StatusCode(IsAuthorized(ctx) ? 403 : 401);

            _keyStore.DeleteCredential(provider);
            _ = Task.Run(async () => { try { await RefreshSnapshotAsync(forceBalance: true, CancellationToken.None); } catch { } });
            return Results.Ok(new { deleted = true });
        });
    }

    private async Task BackgroundRefreshLoopAsync(CancellationToken ct)
    {
        int tick = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                _tailer.PollFiles(fullInitialScan: false);
                bool forceBal = tick % 60 == 0;
                await RefreshSnapshotAsync(forceBal, ct);
                if (tick % 15 == 0)
                    _warehouse.Flush();
                tick++;
            }
            catch (OperationCanceledException) { break; }
            catch { }

            try { await Task.Delay(1200, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    public async Task RefreshSnapshotAsync(bool forceBalance, CancellationToken ct)
    {
        await _refreshGate.WaitAsync(ct);
        try
        {
            AppSettingsState settingsSnap;
            lock (_settingsLock) settingsSnap = CloneSettings(_settings, includeSecrets: true);

            var (sessions, cotStream, cacheBusts, quotas, compStats, spendByProv) = _tailer.GetLiveState(settingsSnap);
            var (processes, gpus) = _hardware.Sample();
            var sysHw = _hardware.BuildSystemHardwareSummary(gpus);
            var (localModels, llmDetected) = await _llmPoller.PollAllAsync(settingsSnap, ct);
            var balances = await _balancePoller.GetBalancesAsync(spendByProv, forceBalance, ct);
            var agentQuotas = _tailer.BuildUnifiedAgentQuotas(settingsSnap, sessions);
            var geminiSubQuota = _tailer.BuildGeminiSubQuota(settingsSnap, sessions);
            var recentWorkspaces = _tailer.BuildRecentWorkspaces(sessions, settingsSnap);

            foreach (var lm in localModels)
            {
                bool alreadyTracked = sessions.Any(s =>
                    (s.AgentKind is "ollama" or "lmstudio" or "llamacpp" or "vllm") &&
                    s.Model.Equals(lm.Name, StringComparison.OrdinalIgnoreCase));
                if (alreadyTracked) continue;

                var kindKey = lm.Runtime.ToLowerInvariant().Replace(".", "").Replace(" ", "");
                var (fam, isDyn) = ContextExtractorService.ResolveFamily(kindKey, lm.Name);
                double vramGb = lm.VramBytes / 1073741824.0;
                double totalGb = lm.SizeBytes / 1073741824.0;
                sessions.Add(new AgentSessionState
                {
                    SessionId = $"local-{kindKey}-{lm.Name}",
                    AgentKind = kindKey,
                    Family = fam,
                    IsDynamicLocalFamily = isDyn,
                    AppSurface = lm.Runtime,
                    ProjectOrTask = lm.IsLoaded ? $"VRAM {vramGb:F1}/{totalGb:F1} GB" : $"Standby ({totalGb:F1} GB)",
                    DisplayName = $"{lm.Runtime} · {lm.Name}",
                    Role = "main",
                    Status = lm.IsProcessing ? "active" : lm.IsLoaded ? "active" : "standby",
                    RunState = lm.IsProcessing ? AgentRunState.Running : lm.IsLoaded ? AgentRunState.Active : AgentRunState.Standby,
                    IsCurrentlyActive = lm.IsLoaded,
                    Model = lm.Name,
                    WorkspacePath = lm.Runtime,
                    LastActivityUtc = lm.IsLoaded ? DateTimeOffset.UtcNow : DateTimeOffset.UtcNow.AddHours(-1),
                    ContextWindowLimit = lm.ContextLength > 0 ? lm.ContextLength : 32768,
                    ExecutionContext = new AgentExecutionContext
                    {
                        Conditions = [lm.IsLoaded ? "vram-loaded" : "disk-standby", lm.Quantization ?? "local-quant", "local-only:no-cloud"],
                        Harnesses = [$"{lm.Runtime} Runtime"],
                        Prompts = ["Modelfile / System Prompt"],
                        Modules = [$"Model:{lm.Name}"]
                    }
                });
            }

            if ((DateTimeOffset.UtcNow - _lastInventoryScanUtc).TotalSeconds >= 30 || _cachedInventory.Count == 0)
            {
                _cachedInventory = new InventoryScannerService(extraRoots: settingsSnap.ExtraWorkspaceRoots).Scan(compStats);
                _lastInventoryScanUtc = DateTimeOffset.UtcNow;
            }
            var inventory = settingsSnap.PrivacyMask
                ? _cachedInventory.Select(i => new InventoryItem
                {
                    Kind = i.Kind,
                    Ecosystem = i.Ecosystem,
                    Name = i.Name,
                    SourcePath = SecretRedactor.Redact(i.SourcePath, true, true),
                    IsActiveNow = i.IsActiveNow,
                    InvocationCount = i.InvocationCount,
                    LastUsedUtc = i.LastUsedUtc
                }).ToList()
                : _cachedInventory;

            var dailyTrend = _warehouse.GetRecentDays(14);
            var todayStr = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
            var todayBucket = dailyTrend.LastOrDefault(d => d.Date == todayStr) ?? new DailyUsagePoint { Date = todayStr };
            var last7 = dailyTrend.TakeLast(7).ToList();

            long wIn = last7.Sum(d => d.UncachedInput + d.CacheRead + d.CacheWrite);
            long wEligIn = last7.Sum(d => d.CacheEligibleInput > 0 ? d.CacheEligibleInput : (d.CacheRead > 0 ? d.UncachedInput + d.CacheRead + d.CacheWrite : 0));
            long wRead = last7.Sum(d => d.CacheRead);
            long wOut = last7.Sum(d => d.OutputTokens);
            double? weeklyChr = (wEligIn > 0 && wEligIn >= wRead)
                ? Math.Round(Math.Min(1.0, (double)wRead / wEligIn), 4)
                : null;

            var discoveries = new List<DiscoveryBadge>
            {
                new() { Id = "claude", Name = "Claude Code", Detected = _tailer.ClaudeDetected, Detail = _tailer.ClaudeDetected ? "~/.claude/projects" : "Not detected" },
                new() { Id = "codex", Name = "Codex", Detected = _tailer.CodexDetected, Detail = _tailer.CodexDetected ? "~/.codex/sessions" : "Not detected" },
                new() { Id = "antigravity", Name = "Antigravity", Detected = _tailer.AntigravityDetected, Detail = _tailer.AntigravityDetected ? "local transcripts" : "Not detected" },
                new() { Id = "grok", Name = "Grok", Detected = _tailer.GrokDetected, Detail = _tailer.GrokDetected ? "~/.grok" : "Not detected" },
                new() { Id = "ollama", Name = "Ollama", Detected = llmDetected.GetValueOrDefault("ollama"), Detail = llmDetected.GetValueOrDefault("ollama") ? "127.0.0.1:11434" : "Offline" },
                new() { Id = "lmstudio", Name = "LM Studio", Detected = llmDetected.GetValueOrDefault("lmstudio"), Detail = llmDetected.GetValueOrDefault("lmstudio") ? "127.0.0.1:1234" : "Offline" }
            };

            var skills = inventory.Where(i => i.Kind == "Skill").ToList();
            var plugins = inventory.Where(i => i.Kind == "Plugin").ToList();
            var sanitizedSettings = CloneSettings(settingsSnap, includeSecrets: false);

            var finalSnap = new DashboardSnapshot
            {
                SchemaVersion = 3,
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                AppTitle = AppInfo.Title,
                AppVersion = AppInfo.Version,
                HostName = settingsSnap.PrivacyMask ? "Local PC" : Environment.MachineName,
                DataDirectory = settingsSnap.PrivacyMask ? SecretRedactor.Redact(_storage.DataDirectory, true, true) : _storage.DataDirectory,
                IsPortableMode = _storage.IsPortable,
                Settings = sanitizedSettings,
                Discoveries = discoveries,
                SystemHardware = sysHw,
                AgentQuotas = agentQuotas,
                GeminiSubQuota = geminiSubQuota,
                RecentWorkspaces = recentWorkspaces,
                TodayTotalTokens = todayBucket.UncachedInput + todayBucket.CacheRead + todayBucket.CacheWrite + todayBucket.OutputTokens,
                TodayInputTokens = todayBucket.UncachedInput + todayBucket.CacheRead + todayBucket.CacheWrite,
                TodayOutputTokens = todayBucket.OutputTokens,
                TodayReasoningTokens = todayBucket.ReasoningTokens,
                TodayCacheReadTokens = todayBucket.CacheRead,
                TodayCacheWriteTokens = todayBucket.CacheWrite,
                TodayUncachedInputTokens = todayBucket.UncachedInput,
                TodayCostUsd = Math.Round(todayBucket.CostUsd, 4),
                TodayNetSavingsUsd = Math.Round(todayBucket.NetSavingsUsd, 4),
                TodayCacheHitRate = todayBucket.CacheHitRate,
                WeeklyTotalTokens = wIn + wOut,
                WeeklyCostUsd = Math.Round(last7.Sum(d => d.CostUsd), 4),
                WeeklyNetSavingsUsd = Math.Round(last7.Sum(d => d.NetSavingsUsd), 4),
                WeeklyCacheHitRate = weeklyChr,
                ActiveMainAgentsCount = sessions.Count(s => s.Role == "main" && s.IsCurrentlyActive),
                ActiveSubagentsCount = sessions.Count(s => s.Role == "subagent" && s.IsCurrentlyActive),
                ActiveSkillsCount = skills.Count(s => s.IsActiveNow),
                TotalSkillsCount = skills.Count,
                ActivePluginsCount = plugins.Count(p => p.IsActiveNow),
                TotalPluginsCount = plugins.Count,
                LoopAlertCount = sessions.Count(s => s.LoopSeverity is "warn" or "critical"),
                CacheBustAlertCount = cacheBusts.Count,
                DailyTrend = last7,
                Quotas = quotas,
                Sessions = sessions,
                CoTStream = cotStream,
                CacheBusts = cacheBusts,
                Gpus = gpus,
                Processes = processes,
                LocalModels = localModels,
                ApiBalances = balances,
                Inventory = inventory
            };

            foreach (var s in finalSnap.Sessions.Where(s => s.LoopSeverity == "critical"))
            {
                var alertId = $"loop|{s.SessionId}|{s.ConsecutiveRepeatCount}";
                if (_notifiedAlerts.Count > 512) _notifiedAlerts.Clear();
                if (_notifiedAlerts.Add(alertId))
                {
                    OnAlertToast?.Invoke($"{AppInfo.Title} Loop Alert",
                        $"{s.DisplayName}: {s.RepeatedToolSignature} repeated {s.ConsecutiveRepeatCount}x");
                }
            }

            var serialized = JsonSerializer.Serialize(finalSnap, PascalJson);
            lock (_snapLock)
            {
                _latestSnapshot = finalSnap;
                _latestSnapshotJson = serialized;
                _snapshotVersion++;
            }
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private static AppSettingsState NormalizeSettings(AppSettingsState s)
    {
        s.SubscriptionPlans = new Dictionary<string, string>(
            s.SubscriptionPlans ?? new Dictionary<string, string>(),
            StringComparer.OrdinalIgnoreCase);
        s.EstimatedCapsUsd = new Dictionary<string, double>(
            s.EstimatedCapsUsd ?? new Dictionary<string, double>(),
            StringComparer.OrdinalIgnoreCase);
        if (s.LocalTapProxyPort is < 1024 or > 65535)
            s.LocalTapProxyPort = 17421;
        return s;
    }

    public static AppSettingsState CloneSettings(AppSettingsState s, bool includeSecrets)
    {
        var copy = new AppSettingsState
        {
            Language = s.Language,
            BillingMode = s.BillingMode,
            PrivacyMask = s.PrivacyMask,
            RedactSecrets = s.RedactSecrets,
            PersistCoTText = s.PersistCoTText,
            CompactMode = s.CompactMode,
            AlwaysOnTop = s.AlwaysOnTop,
            LocalTapProxyEnabled = s.LocalTapProxyEnabled,
            LocalTapProxyPort = s.LocalTapProxyPort,
            OllamaUrl = s.OllamaUrl,
            LmStudioUrl = s.LmStudioUrl,
            LlamaCppUrl = s.LlamaCppUrl,
            VllmUrl = s.VllmUrl,
            SubscriptionPlans = new Dictionary<string, string>(s.SubscriptionPlans ?? new(), StringComparer.OrdinalIgnoreCase),
            EstimatedCapsUsd = new Dictionary<string, double>(s.EstimatedCapsUsd ?? new(), StringComparer.OrdinalIgnoreCase),
            ExtraWorkspaceRoots = s.PrivacyMask && !includeSecrets ? new List<string>() : new List<string>(s.ExtraWorkspaceRoots ?? new())
        };
        return copy;
    }

    private bool IsAuthorized(HttpContext ctx, bool allowCookieOnly = false)
    {
        if (!IsAllowedHost(ctx) || !IsLoopbackRequest(ctx)) return false;

        if (ctx.Request.Headers.TryGetValue("Origin", out var origin) && !string.IsNullOrEmpty(origin))
        {
            if (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var origUri) ||
                !string.Equals(origUri.Authority, ctx.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        if (ctx.Request.Cookies.TryGetValue("ap_session", out var cookie) && FixedTimeEqualsSha256(cookie, _cookieSecret))
            return true;

        if (allowCookieOnly) return false;

        if (IsLoopbackRequest(ctx))
        {
            if (ctx.Request.Query.TryGetValue("token", out var qTok) && FixedTimeEqualsSha256(qTok.ToString(), _authToken))
                return true;

            if (ctx.Request.Headers.TryGetValue("Authorization", out var auth))
            {
                var val = auth.ToString();
                if (val.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
                    FixedTimeEqualsSha256(val[7..].Trim(), _authToken))
                    return true;
            }
        }

        return false;
    }

    private static bool IsAllowedHost(HttpContext ctx)
    {
        var host = ctx.Request.Host.Host;
        return string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsTrustedLocalCliHook(HttpContext ctx)
    {
        if (!IsLoopbackRequest(ctx)) return false;
        if (ctx.Request.Headers.Origin.Count > 0) return false;
        var host = ctx.Request.Host.Host;
        var port = ctx.Request.Host.Port;
        return port == BoundPort &&
               (string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsLoopbackRequest(HttpContext ctx)
    {
        var ip = ctx.Connection.RemoteIpAddress;
        return ip is not null && IPAddress.IsLoopback(ip);
    }

    private static bool IsSafeRelativeRedirect(string? next)
    {
        if (string.IsNullOrEmpty(next)) return false;
        if (next.Any(char.IsControl)) return false;
        return next == "/" || (next.StartsWith("/?", StringComparison.Ordinal) && !next.StartsWith("//", StringComparison.Ordinal) && !next.StartsWith(@"/\", StringComparison.Ordinal));
    }

    private static bool FixedTimeEqualsSha256(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        var ha = SHA256.HashData(Encoding.UTF8.GetBytes(a));
        var hb = SHA256.HashData(Encoding.UTF8.GetBytes(b));
        return CryptographicOperations.FixedTimeEquals(ha, hb);
    }

    private static IResult ServeEmbedded(string suffix, string contentType)
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (resName is null) return Results.NotFound();
        using var stream = asm.GetManifestResourceStream(resName);
        if (stream is null) return Results.NotFound();
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return Results.Bytes(ms.ToArray(), contentType);
    }

    private static string RenderUnauthorizedHtml() =>
        """
        <!doctype html><html lang="en"><head><meta charset="utf-8"><title>AgentPulse Auth</title>
        <style>body{background:#0a0a0a;color:#ededed;font-family:system-ui,sans-serif;display:grid;place-items:center;height:100vh;margin:0}
        .box{background:#111111;border:1px solid #2a2a2a;border-radius:10px;padding:24px;max-width:420px}
        code{background:#181818;padding:2px 6px;border-radius:4px}</style></head>
        <body><div class="box"><h2>🔒 AgentPulse Authentication Required</h2>
        <p>Loopback authentication is enforced to keep local telemetry private.</p>
        <p>Open the dashboard from the system tray icon or via the launch URL containing <code>/?token=...</code>.</p></div></body></html>
        """;

    public async ValueTask DisposeAsync()
    {
        if (_loopCts is not null)
        {
            try { _loopCts.Cancel(); } catch { }
        }
        if (_loopTask is not null)
        {
            try { await _loopTask; } catch { }
        }
        if (_loopCts is not null)
        {
            try { _loopCts.Dispose(); } catch { }
        }
        await _tapProxy.DisposeAsync();
        if (_app is not null)
        {
            try { await _app.StopAsync(); await _app.DisposeAsync(); } catch { }
        }
    }
}
