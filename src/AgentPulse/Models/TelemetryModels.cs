using System.Text.Json.Serialization;

namespace AgentPulse.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CacheAccountingMode
{
    ExplicitFull,
    ImplicitFreeWrite,
    TelemetryAbsent
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CoTVisibility
{
    RawStream,
    Summary,
    EncryptedOrOmitted,
    Unsupported
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CacheBustKind
{
    None,
    IdleTtlExpire,
    PrefixInvalidation,
    ContextCompact
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BillingMode
{
    Subscription,
    ApiPayg
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AgentRunState
{
    Running,
    Active,
    Idle,
    Standby,
    Offline
}

public sealed record ModelPricing(
    string Pattern,
    double InputPerMillionUsd,
    double OutputPerMillionUsd,
    double CacheReadMultiplier,
    double CacheWrite5mMultiplier,
    double CacheWrite1hMultiplier,
    bool ImplicitFreeCacheWrite,
    int DefaultContextWindow
);

public sealed class AgentExecutionContext
{
    public List<string> Conditions { get; set; } = new();
    public List<string> Harnesses { get; set; } = new();
    public List<string> Prompts { get; set; } = new();
    public List<string> Modules { get; set; } = new();
}

public sealed class TurnUsageRecord
{
    public string TurnId { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string AgentKind { get; set; } = ""; // claude, codex, antigravity, gemini, ollama, lmstudio, llamacpp, vllm
    public string Model { get; set; } = "";
    public DateTimeOffset TimestampUtc { get; set; }
    public DateTimeOffset? TurnStartUtc { get; set; }

    public long UncachedInputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheWrite5mTokens { get; set; }
    public long CacheWrite1hTokens { get; set; }
    public long OutputTokens { get; set; }
    public long ReasoningTokens { get; set; }

    public long TotalInputTokens => UncachedInputTokens + CacheReadTokens + CacheWrite5mTokens + CacheWrite1hTokens;
    public long TotalTokens => TotalInputTokens + OutputTokens;

    public CacheAccountingMode CacheMode { get; set; } = CacheAccountingMode.TelemetryAbsent;
    public bool WriteCostEstimated { get; set; }
    public double? CacheHitRate => TotalInputTokens > 0 && CacheMode != CacheAccountingMode.TelemetryAbsent
        ? Math.Min(1.0, (double)CacheReadTokens / TotalInputTokens)
        : null;

    public double ActualCostUsd { get; set; }
    public double NoCacheBaselineCostUsd { get; set; }
    public double NetCacheSavingsUsd => NoCacheBaselineCostUsd - ActualCostUsd;

    public CoTVisibility CoTVisibility { get; set; } = CoTVisibility.Unsupported;
    public string? CoTText { get; set; }
    public string? CoTReasonHint { get; set; }
    public double? ThinkingDurationSec { get; set; }

    public List<string> ToolCalls { get; set; } = new();
    public string? ToolSignature { get; set; }
    public bool IsErrorTurn { get; set; }
    public CacheBustKind CacheBust { get; set; } = CacheBustKind.None;
    public string? CacheBustDetail { get; set; }

    // Execution context hints detected directly inside the turn payload
    public List<string> TurnConditions { get; set; } = new();
    public List<string> TurnHarnesses { get; set; } = new();
    public List<string> TurnPrompts { get; set; } = new();
    public List<string> TurnModules { get; set; } = new();
}

public sealed class CoTStreamEntry
{
    public string Id { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string AgentKind { get; set; } = "";
    public string AgentName { get; set; } = "";
    public string Model { get; set; } = "";
    public DateTimeOffset TimestampUtc { get; set; }
    public CoTVisibility Visibility { get; set; }
    public string Text { get; set; } = "";
    public long ReasoningTokens { get; set; }
    public double? DurationSec { get; set; }
    public string? Hint { get; set; }
    public bool Truncated { get; set; }
}

public sealed class CacheBustAlert
{
    public string SessionId { get; set; } = "";
    public string AgentName { get; set; } = "";
    public string Model { get; set; } = "";
    public DateTimeOffset TimestampUtc { get; set; }
    public CacheBustKind Kind { get; set; }
    public string Detail { get; set; } = "";
    public double PreviousHitRate { get; set; }
    public double CurrentHitRate { get; set; }
    public long RewrittenTokens { get; set; }
    public double EstimatedWasteUsd { get; set; }
}

public sealed class AgentSessionState
{
    public string SessionId { get; set; } = "";
    public string AgentKind { get; set; } = ""; // claude, codex, antigravity, gemini, ollama, lmstudio, llamacpp, vllm
    public string Family { get; set; } = "Antigravity"; // Antigravity, Claude, Codex, Gemma, Qwen, or dynamic local family
    public bool IsDynamicLocalFamily { get; set; }
    public string AppSurface { get; set; } = ""; // Antigravity IDE, Claude Code CLI, Codex CLI, Ollama Local, etc.
    public string ProjectOrTask { get; set; } = ""; // Active task or standby workspace
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "main"; // main | subagent
    public string? ParentSessionId { get; set; }
    public string? ParentDisplayName { get; set; }
    public string Status { get; set; } = "idle"; // active, idle, stale, loop_warn, loop_critical, completed, standby
    public AgentRunState RunState { get; set; } = AgentRunState.Idle;
    public bool IsCurrentlyActive { get; set; }
    public string Model { get; set; } = "";
    public string WorkspacePath { get; set; } = "";
    public DateTimeOffset LastActivityUtc { get; set; }
    public DateTimeOffset? PrefillAnchorUtc { get; set; }

    public int TurnCount { get; set; }
    public long TotalInputTokens { get; set; }
    public long UncachedInputTokens { get; set; }
    public long CacheReadTokens { get; set; }
    public long CacheWrite5mTokens { get; set; }
    public long CacheWrite1hTokens { get; set; }
    public long OutputTokens { get; set; }
    public long ReasoningTokens { get; set; }
    public long LatestContextTokens { get; set; }
    public int ContextWindowLimit { get; set; } = 200_000;

    public double? CacheHitRate { get; set; }
    public double? WarmCacheHitRate { get; set; }
    public CacheAccountingMode CacheMode { get; set; } = CacheAccountingMode.TelemetryAbsent;
    public bool WriteCostEstimated { get; set; }
    public double ActualCostUsd { get; set; }
    public double NetCacheSavingsUsd { get; set; }

    // Prefill-anchored TTL state
    public int CacheTtlSeconds { get; set; } = 300;
    public double? TtlRemainingSeconds { get; set; }
    public string TtlSeverity { get; set; } = "none"; // none, healthy, amber, red, expired
    public double AtRiskRewriteCostUsd { get; set; }
    public string? TtlAdvisory { get; set; }

    // Loop detection
    public int ConsecutiveRepeatCount { get; set; }
    public string? RepeatedToolSignature { get; set; }
    public string LoopSeverity { get; set; } = "none"; // none, warn, critical

    // Active runtime components & ExecutionContext
    public List<string> ActiveTools { get; set; } = new();
    public List<string> ActiveSkills { get; set; } = new();
    public List<string> ActivePlugins { get; set; } = new();
    public List<string> ActiveMcps { get; set; } = new();
    public AgentExecutionContext ExecutionContext { get; set; } = new();
    public List<TurnMiniBar> RecentTurnBars { get; set; } = new();

    // Latest CoT preview
    public CoTVisibility LatestCoTVisibility { get; set; } = CoTVisibility.Unsupported;
    public string? LatestCoTPreview { get; set; }
    public string? LatestCoTHint { get; set; }
}

public sealed class TurnMiniBar
{
    public DateTimeOffset TimestampUtc { get; set; }
    public long CacheRead { get; set; }
    public long CacheWrite { get; set; }
    public long Uncached { get; set; }
    public CacheBustKind Bust { get; set; }
}

public sealed class SystemHardwareSummary
{
    public double RamUsedMb { get; set; }
    public double RamTotalMb { get; set; }
    public double RamUsedPercent => RamTotalMb > 0 ? Math.Round(Math.Min(100.0, RamUsedMb * 100.0 / RamTotalMb), 1) : 0;
    public double VramUsedMb { get; set; }
    public double VramTotalMb { get; set; }
    public double VramUsedPercent => VramTotalMb > 0 ? Math.Round(Math.Min(100.0, VramUsedMb * 100.0 / VramTotalMb), 1) : 0;
    public string VramSource { get; set; } = "";
}

public sealed class QuotaWindowDetail
{
    public string State { get; set; } = "disconnected"; // active | estimated | no_limit | disconnected | waiting | not_reported
    public bool IsEstimated { get; set; }
    public double? UsedPercent { get; set; }
    public double? RemainingPercent { get; set; }
    public double? ApiEqUsd { get; set; }
    public DateTimeOffset? ResetsAtUtc { get; set; }
    public string Source { get; set; } = "";
    public string? Detail { get; set; }
}

public sealed class AgentQuotaCard
{
    public string AgentId { get; set; } = ""; // claude, codex, antigravity, grok, gemini
    public string DisplayName { get; set; } = "";
    public string PlanTier { get; set; } = ""; // Resolved manual or locally-detected non-secret tier, or empty if unknown
    public string TierSource { get; set; } = "none"; // detected | manual | none
    public bool IsConnected { get; set; }
    public bool IsActiveNow { get; set; }
    public long Local5hTokens { get; set; }
    public long Local7dTokens { get; set; }
    public int Local5hTurns { get; set; }
    public int Local7dTurns { get; set; }
    public double Local7dApiEqUsd { get; set; }
    public bool SupportsOneClickHook { get; set; }
    public bool HookConfigured { get; set; }
    public DateTimeOffset? QuotaObservedAtUtc { get; set; }
    public QuotaWindowDetail FiveHour { get; set; } = new();
    public QuotaWindowDetail Weekly { get; set; } = new();
}

public sealed class RecentWorkspaceActivity
{
    public string ProjectName { get; set; } = "";
    public string RoomOrFolder { get; set; } = "";
    public string AgentName { get; set; } = "";
    public string Family { get; set; } = "";
    public string AppSurface { get; set; } = "";
    public DateTimeOffset LastTouchedUtc { get; set; }
}

public sealed class QuotaWindowInfo
{
    public string Provider { get; set; } = "";
    public string Label { get; set; } = "";
    public double UsedPercent { get; set; }
    public int WindowMinutes { get; set; }
    public DateTimeOffset? ResetsAtUtc { get; set; }
    public DateTimeOffset? ObservedAtUtc { get; set; }
    public string? LimitId { get; set; }
    public string? PlanType { get; set; }
    public string Source { get; set; } = ""; // codex-jsonl, claude-statusline
}

public sealed class LocalModelStatus
{
    public string Runtime { get; set; } = ""; // Ollama, LM Studio, llama.cpp, vLLM, KoboldCpp
    public string Family { get; set; } = "Local"; // Gemma, Qwen, Llama, DeepSeek, or custom user model family
    public string Name { get; set; } = "";
    public bool IsLoaded { get; set; } = true;
    public long SizeBytes { get; set; }
    public long VramBytes { get; set; }
    public long CpuSpillBytes => Math.Max(0, SizeBytes - VramBytes);
    public double GpuOffloadPercent => SizeBytes > 0 ? Math.Min(100.0, (double)VramBytes * 100.0 / SizeBytes) : 0;
    public int ContextLength { get; set; }
    public string? Quantization { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public bool IsProcessing { get; set; }
    public double? TokensPerSecond { get; set; }
    public double? KvCacheUsagePercent { get; set; }
}

public sealed class LocalProcessMemoryInfo
{
    public int Pid { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = ""; // AgentCLI, LocalLLM, IDE
    public int ChildProcessCount { get; set; }
    public double RamPrivateMb { get; set; }
    public double RamWorkingSetMb { get; set; }
    public double DedicatedVramMb { get; set; }
    public double SharedGpuMemoryMb { get; set; }
    public double GpuUtilizationPercent { get; set; }
    public List<int> ListeningPorts { get; set; } = new();
}

public sealed class GpuAdapterSummary
{
    public string Name { get; set; } = "";
    public double TotalVramMb { get; set; }
    public double UsedVramMb { get; set; }
    public double? TemperatureC { get; set; }
    public double? PowerWatts { get; set; }
    public double? UtilizationPercent { get; set; }
    public string Source { get; set; } = ""; // nvidia-smi, pdh
}

public sealed class ApiBalanceStatus
{
    public string Provider { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string CapabilityTier { get; set; } = ""; // DirectBalance, AdminUsageOnly, ManualLedger, Unsupported
    public bool HasConfiguredKey { get; set; }
    public string? MaskedKey { get; set; }
    public double? RemainingBalanceUsd { get; set; }
    public double? PeriodSpendUsd { get; set; }
    public double? ManualBudgetUsd { get; set; }
    public double? EstimatedLocalSpendUsd { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "unconfigured"; // ok, unconfigured, error, unsupported
    public string? Note { get; set; }
    public DateTimeOffset? LastCheckedUtc { get; set; }
}

public sealed class InventoryItem
{
    public string Kind { get; set; } = ""; // Plugin, Skill, Subagent, McpServer
    public string Ecosystem { get; set; } = ""; // ClaudeCode, Codex, Antigravity, GeminiCLI, Workspace
    public string Name { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public bool IsActiveNow { get; set; }
    public int InvocationCount { get; set; }
    public DateTimeOffset? LastUsedUtc { get; set; }
}

public sealed class AgentDailyStats
{
    public long Tokens { get; set; }
    public long CacheRead { get; set; }
    public long CacheEligibleInput { get; set; }
    public double CostUsd { get; set; }
    public double NetSavingsUsd { get; set; }
    public double? CacheHitRate => (CacheEligibleInput > 0 && CacheEligibleInput >= CacheRead)
        ? Math.Min(1.0, (double)CacheRead / CacheEligibleInput)
        : null;
}

public sealed class DailyUsagePoint
{
    public string Date { get; set; } = "";
    public long UncachedInput { get; set; }
    public long CacheRead { get; set; }
    public long CacheWrite { get; set; }
    public long CacheEligibleInput { get; set; }
    public long OutputTokens { get; set; }
    public long ReasoningTokens { get; set; }
    public double CostUsd { get; set; }
    public double NetSavingsUsd { get; set; }
    public double? CacheHitRate { get; set; }
    public Dictionary<string, AgentDailyStats> ByAgent { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class DiscoveryBadge
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Detected { get; set; }
    public string Detail { get; set; } = "";
}

public sealed class AppSettingsState
{
    public string Language { get; set; } = "en"; // en, es, ja, ko, mn, ru, zh-CN, zh-TW
    public BillingMode BillingMode { get; set; } = BillingMode.Subscription;
    public bool PrivacyMask { get; set; } = true;
    public bool RedactSecrets { get; set; } = true;
    public bool PersistCoTText { get; set; } = false;
    public bool CompactMode { get; set; } = false;
    public bool AlwaysOnTop { get; set; } = false;
    public bool LocalTapProxyEnabled { get; set; } = false;
    public int LocalTapProxyPort { get; set; } = 17421;
    public string OllamaUrl { get; set; } = "http://127.0.0.1:11434";
    public string LmStudioUrl { get; set; } = "http://127.0.0.1:1234";
    public string LlamaCppUrl { get; set; } = "http://127.0.0.1:8080";
    public string VllmUrl { get; set; } = "http://127.0.0.1:8000";
    public Dictionary<string, string> SubscriptionPlans { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["claude"] = "Auto",
        ["codex"] = "Auto",
        ["antigravity"] = "Auto",
        ["grok"] = "Auto",
        ["gemini"] = "Auto"
    };
    public Dictionary<string, double> EstimatedCapsUsd { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> ExtraWorkspaceRoots { get; set; } = new();
}

public sealed class DashboardSnapshot
{
    public int SchemaVersion { get; set; } = 3;
    public DateTimeOffset GeneratedAtUtc { get; set; }
    public string AppTitle { get; set; } = AppInfo.Title;
    public string AppVersion { get; set; } = AppInfo.Version;
    public string HostName { get; set; } = Environment.MachineName;
    public string DataDirectory { get; set; } = "";
    public bool IsPortableMode { get; set; }
    public AppSettingsState Settings { get; set; } = new();

    public List<DiscoveryBadge> Discoveries { get; set; } = new();
    public SystemHardwareSummary SystemHardware { get; set; } = new();
    public List<AgentQuotaCard> AgentQuotas { get; set; } = new();
    public AgentQuotaCard? GeminiSubQuota { get; set; }
    public List<RecentWorkspaceActivity> RecentWorkspaces { get; set; } = new();

    // Fleet KPIs
    public long TodayTotalTokens { get; set; }
    public long TodayInputTokens { get; set; }
    public long TodayOutputTokens { get; set; }
    public long TodayReasoningTokens { get; set; }
    public long TodayCacheReadTokens { get; set; }
    public long TodayCacheWriteTokens { get; set; }
    public long TodayUncachedInputTokens { get; set; }
    public double TodayCostUsd { get; set; }
    public double TodayNetSavingsUsd { get; set; }
    public double? TodayCacheHitRate { get; set; }

    public long WeeklyTotalTokens { get; set; }
    public double WeeklyCostUsd { get; set; }
    public double WeeklyNetSavingsUsd { get; set; }
    public double? WeeklyCacheHitRate { get; set; }

    public int ActiveMainAgentsCount { get; set; }
    public int ActiveSubagentsCount { get; set; }
    public int ActiveSkillsCount { get; set; }
    public int TotalSkillsCount { get; set; }
    public int ActivePluginsCount { get; set; }
    public int TotalPluginsCount { get; set; }
    public int LoopAlertCount { get; set; }
    public int CacheBustAlertCount { get; set; }

    public List<DailyUsagePoint> DailyTrend { get; set; } = new();
    public List<QuotaWindowInfo> Quotas { get; set; } = new();
    public List<AgentSessionState> Sessions { get; set; } = new();
    public List<CoTStreamEntry> CoTStream { get; set; } = new();
    public List<CacheBustAlert> CacheBusts { get; set; } = new();

    public List<GpuAdapterSummary> Gpus { get; set; } = new();
    public List<LocalProcessMemoryInfo> Processes { get; set; } = new();
    public List<LocalModelStatus> LocalModels { get; set; } = new();

    public List<ApiBalanceStatus> ApiBalances { get; set; } = new();
    public List<InventoryItem> Inventory { get; set; } = new();
}
