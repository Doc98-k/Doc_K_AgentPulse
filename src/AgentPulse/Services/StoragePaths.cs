using System.Globalization;
using System.Text;
using System.Text.Json;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Resolves portable-aware data directory and persists settings + 30-day-proof usage warehouse.
/// </summary>
public sealed class StoragePaths
{
    private static readonly object SettingsFileLock = new();

    public string DataDirectory { get; }
    public bool IsPortable { get; }
    public string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    public string WarehousePath => Path.Combine(DataDirectory, "warehouse.json");
    public string QuotaCachePath => Path.Combine(DataDirectory, "quota-cache.json");
    public string ActivePortPath => Path.Combine(DataDirectory, "active-port.txt");
    public string ClaudeStatusLineLatestPath => Path.Combine(DataDirectory, "claude-statusline-latest.json");

    public StoragePaths(string? overrideDataDir = null)
    {
        if (!string.IsNullOrWhiteSpace(overrideDataDir))
        {
            DataDirectory = overrideDataDir;
            IsPortable = true;
        }
        else
        {
            var exeDir = AppContext.BaseDirectory;
            var portableFlag = Path.Combine(exeDir, "portable.flag");
            if (File.Exists(portableFlag))
            {
                DataDirectory = Path.Combine(exeDir, "data");
                IsPortable = true;
            }
            else
            {
                var localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                DataDirectory = Path.Combine(localApp, "AgentPulse");
                IsPortable = false;
            }
        }

        Directory.CreateDirectory(DataDirectory);
    }

    public AppSettingsState LoadSettings()
    {
        if (File.Exists(SettingsPath))
        {
            try
            {
                var fi = new FileInfo(SettingsPath);
                if (fi.Length <= 512 * 1024)
                {
                    var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                    var parsed = JsonSerializer.Deserialize<AppSettingsState>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (parsed is not null)
                    {
                        if (string.Equals(parsed.Language, "zh", StringComparison.OrdinalIgnoreCase))
                            parsed.Language = "zh-CN";
                        parsed.SubscriptionPlans = new Dictionary<string, string>(
                            parsed.SubscriptionPlans ?? new Dictionary<string, string>(),
                            StringComparer.OrdinalIgnoreCase);
                        foreach (var k in new[] { "claude", "codex", "antigravity", "grok", "gemini" })
                            parsed.SubscriptionPlans.TryAdd(k, "Auto");
                        parsed.EstimatedCapsUsd = new Dictionary<string, double>(
                            parsed.EstimatedCapsUsd ?? new Dictionary<string, double>(),
                            StringComparer.OrdinalIgnoreCase);
                        return parsed;
                    }
                }
            }
            catch
            {
                try { File.Move(SettingsPath, SettingsPath + $".corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}", overwrite: true); } catch { }
            }
        }

        var ui = CultureInfo.CurrentUICulture;
        var uiName = ui.Name.ToLowerInvariant();
        var isoLang = ui.TwoLetterISOLanguageName.ToLowerInvariant();
        var lang = uiName switch
        {
            var n when n.StartsWith("zh-tw") || n.StartsWith("zh-hk") || n.StartsWith("zh-hant") => "zh-TW",
            var n when n.StartsWith("zh") => "zh-CN",
            _ => isoLang is "en" or "es" or "ja" or "ko" or "mn" or "ru" ? isoLang : "en"
        };
        return new AppSettingsState { Language = lang };
    }

    public void SaveSettings(AppSettingsState settings)
    {
        lock (SettingsFileLock)
        {
            var tmp = SettingsPath + $".{Guid.NewGuid():N}.tmp";
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(tmp, json, Encoding.UTF8);
            File.Move(tmp, SettingsPath, overwrite: true);
        }
    }
}

public sealed class WarehouseStore
{
    private readonly string _path;
    private readonly object _lock = new();
    private WarehouseState _state = new();

    public WarehouseStore(string path)
    {
        _path = path;
        Load();
    }

    public void RecordTurn(TurnUsageRecord turn, bool allowUpsert = false)
    {
        var day = turn.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var minKeepDay = DateOnly.FromDateTime(DateTime.Now).AddDays(-90).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (string.CompareOrdinal(day, minKeepDay) < 0)
            return;

        var turnKey = string.IsNullOrWhiteSpace(turn.TurnId)
            ? $"anon|{turn.SessionId}|{turn.TimestampUtc.ToUnixTimeMilliseconds()}|{turn.TotalInputTokens}|{turn.OutputTokens}"
            : turn.TurnId;

        lock (_lock)
        {
            if (_state.SeenTurnSnapshots.TryGetValue(turnKey, out var prev))
            {
                if (!allowUpsert) return;

                // Apply delta against previously recorded snapshot in the same day bucket
                if (_state.Daily.TryGetValue(prev.Date, out var oldBucket))
                {
                    if (oldBucket.CacheEligibleInput < oldBucket.CacheRead + oldBucket.CacheWrite)
                        oldBucket.CacheEligibleInput = oldBucket.UncachedInput + oldBucket.CacheRead + oldBucket.CacheWrite;

                    oldBucket.UncachedInput = Math.Max(0, oldBucket.UncachedInput - prev.UncachedInput);
                    oldBucket.CacheRead = Math.Max(0, oldBucket.CacheRead - prev.CacheRead);
                    oldBucket.CacheWrite = Math.Max(0, oldBucket.CacheWrite - prev.CacheWrite);
                    oldBucket.CacheEligibleInput = Math.Max(0, oldBucket.CacheEligibleInput - prev.CacheEligibleInput);
                    oldBucket.OutputTokens = Math.Max(0, oldBucket.OutputTokens - prev.OutputTokens);
                    oldBucket.ReasoningTokens = Math.Max(0, oldBucket.ReasoningTokens - prev.ReasoningTokens);
                    oldBucket.CostUsd = Math.Max(0, oldBucket.CostUsd - prev.CostUsd);
                    oldBucket.NetSavingsUsd -= prev.NetSavingsUsd;
                    oldBucket.CacheHitRate = (oldBucket.CacheEligibleInput > 0 && oldBucket.CacheEligibleInput >= oldBucket.CacheRead)
                        ? Math.Min(1.0, (double)oldBucket.CacheRead / oldBucket.CacheEligibleInput)
                        : null;

                    if (!string.IsNullOrEmpty(prev.AgentKind) && oldBucket.ByAgent.TryGetValue(prev.AgentKind, out var oldAg))
                    {
                        oldAg.Tokens = Math.Max(0, oldAg.Tokens - (prev.UncachedInput + prev.CacheRead + prev.CacheWrite + prev.OutputTokens));
                        oldAg.CacheRead = Math.Max(0, oldAg.CacheRead - prev.CacheRead);
                        oldAg.CacheEligibleInput = Math.Max(0, oldAg.CacheEligibleInput - prev.CacheEligibleInput);
                        oldAg.CostUsd = Math.Max(0, oldAg.CostUsd - prev.CostUsd);
                        oldAg.NetSavingsUsd -= prev.NetSavingsUsd;
                    }
                }
            }

            if (_state.SeenTurnSnapshots.Count > 50_000)
            {
                var keep = _state.SeenTurnSnapshots
                    .Where(kv => string.CompareOrdinal(kv.Value.Date, minKeepDay) >= 0)
                    .OrderByDescending(kv => kv.Value.Date, StringComparer.Ordinal)
                    .Take(40_000)
                    .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
                _state.SeenTurnSnapshots = keep;
            }

            if (!_state.Daily.TryGetValue(day, out var bucket))
            {
                bucket = new DailyUsagePoint { Date = day };
                _state.Daily[day] = bucket;
            }
            bucket.ByAgent ??= new Dictionary<string, AgentDailyStats>(StringComparer.OrdinalIgnoreCase);

            // Repair mixed legacy v1.0.4 bucket BEFORE adding new turn!
            if (bucket.CacheEligibleInput < bucket.CacheRead + bucket.CacheWrite)
                bucket.CacheEligibleInput = bucket.UncachedInput + bucket.CacheRead + bucket.CacheWrite;

            long cw = turn.CacheWrite5mTokens + turn.CacheWrite1hTokens;
            long eligible = turn.CacheMode != CacheAccountingMode.TelemetryAbsent
                ? turn.UncachedInputTokens + turn.CacheReadTokens + cw
                : 0;
            bucket.UncachedInput += turn.UncachedInputTokens;
            bucket.CacheRead += turn.CacheReadTokens;
            bucket.CacheWrite += cw;
            bucket.CacheEligibleInput += eligible;
            bucket.OutputTokens += turn.OutputTokens;
            bucket.ReasoningTokens += turn.ReasoningTokens;
            bucket.CostUsd += turn.ActualCostUsd;
            bucket.NetSavingsUsd += turn.NetCacheSavingsUsd;

            bucket.CacheHitRate = (bucket.CacheEligibleInput > 0 && bucket.CacheEligibleInput >= bucket.CacheRead)
                ? Math.Min(1.0, (double)bucket.CacheRead / bucket.CacheEligibleInput)
                : null;

            var agKey = string.IsNullOrWhiteSpace(turn.AgentKind) ? "other" : turn.AgentKind;
            if (!bucket.ByAgent.TryGetValue(agKey, out var agStats))
            {
                agStats = new AgentDailyStats();
                bucket.ByAgent[agKey] = agStats;
            }
            agStats.Tokens += turn.UncachedInputTokens + turn.CacheReadTokens + cw + turn.OutputTokens;
            agStats.CacheRead += turn.CacheReadTokens;
            agStats.CacheEligibleInput += eligible;
            agStats.CostUsd += turn.ActualCostUsd;
            agStats.NetSavingsUsd += turn.NetCacheSavingsUsd;

            _state.SeenTurnSnapshots[turnKey] = new TurnSnap(day, turn.UncachedInputTokens, turn.CacheReadTokens, cw, eligible, turn.OutputTokens, turn.ReasoningTokens, turn.ActualCostUsd, turn.NetCacheSavingsUsd, agKey);
        }
    }

    public List<DailyUsagePoint> GetRecentDays(int days = 14)
    {
        lock (_lock)
        {
            var result = new List<DailyUsagePoint>();
            var today = DateOnly.FromDateTime(DateTime.Now);
            for (int i = days - 1; i >= 0; i--)
            {
                var key = today.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (_state.Daily.TryGetValue(key, out var pt))
                {
                    var byAgentCopy = new Dictionary<string, AgentDailyStats>(StringComparer.OrdinalIgnoreCase);
                    if (pt.ByAgent is not null)
                    {
                        foreach (var kv in pt.ByAgent)
                        {
                            byAgentCopy[kv.Key] = new AgentDailyStats
                            {
                                Tokens = kv.Value.Tokens,
                                CacheRead = kv.Value.CacheRead,
                                CacheEligibleInput = kv.Value.CacheEligibleInput,
                                CostUsd = Math.Round(kv.Value.CostUsd, 6),
                                NetSavingsUsd = Math.Round(kv.Value.NetSavingsUsd, 6)
                            };
                        }
                    }
                    result.Add(new DailyUsagePoint
                    {
                        Date = pt.Date,
                        UncachedInput = pt.UncachedInput,
                        CacheRead = pt.CacheRead,
                        CacheWrite = pt.CacheWrite,
                        CacheEligibleInput = pt.CacheEligibleInput,
                        OutputTokens = pt.OutputTokens,
                        ReasoningTokens = pt.ReasoningTokens,
                        CostUsd = Math.Round(pt.CostUsd, 6),
                        NetSavingsUsd = Math.Round(pt.NetSavingsUsd, 6),
                        CacheHitRate = pt.CacheHitRate,
                        ByAgent = byAgentCopy
                    });
                }
                else
                {
                    result.Add(new DailyUsagePoint { Date = key });
                }
            }
            return result;
        }
    }

    public void Flush()
    {
        lock (_lock)
        {
            try
            {
                var tmp = _path + ".tmp";
                var json = JsonSerializer.Serialize(_state);
                File.WriteAllText(tmp, json, Encoding.UTF8);
                File.Move(tmp, _path, overwrite: true);
            }
            catch { }
        }
    }

    private void Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_path))
                return;
            try
            {
                var json = File.ReadAllText(_path, Encoding.UTF8);
                var parsed = JsonSerializer.Deserialize<WarehouseState>(json);
                if (parsed is not null)
                {
                    _state = parsed;
                    bool migrated = false;
                    if (_state.SchemaVersion < 2)
                    {
                        migrated = true;
                        foreach (var pt in _state.Daily.Values)
                        {
                            pt.ByAgent ??= new Dictionary<string, AgentDailyStats>(StringComparer.OrdinalIgnoreCase);
                            if (pt.CacheEligibleInput < pt.CacheRead + pt.CacheWrite)
                                pt.CacheEligibleInput = pt.UncachedInput + pt.CacheRead + pt.CacheWrite;
                            pt.CacheHitRate = (pt.CacheEligibleInput > 0 && pt.CacheEligibleInput >= pt.CacheRead)
                                ? Math.Min(1.0, (double)pt.CacheRead / pt.CacheEligibleInput)
                                : null;
                        }
                        foreach (var kv in _state.SeenTurnSnapshots.ToList())
                        {
                            var s = kv.Value;
                            if (s.CacheEligibleInput < s.CacheRead + s.CacheWrite)
                                _state.SeenTurnSnapshots[kv.Key] = s with { CacheEligibleInput = s.UncachedInput + s.CacheRead + s.CacheWrite };
                        }
                        _state.SchemaVersion = 2;
                    }
                    else
                    {
                        // Guard corrupt buckets even on v2 files
                        foreach (var pt in _state.Daily.Values)
                        {
                            pt.ByAgent ??= new Dictionary<string, AgentDailyStats>(StringComparer.OrdinalIgnoreCase);
                            if (pt.CacheEligibleInput < pt.CacheRead + pt.CacheWrite && (pt.UncachedInput + pt.CacheRead + pt.CacheWrite) > 0)
                            {
                                pt.CacheEligibleInput = pt.UncachedInput + pt.CacheRead + pt.CacheWrite;
                                pt.CacheHitRate = pt.CacheEligibleInput >= pt.CacheRead
                                    ? Math.Min(1.0, (double)pt.CacheRead / pt.CacheEligibleInput)
                                    : null;
                                migrated = true;
                            }
                        }
                    }
                    if (migrated)
                    {
                        try
                        {
                            var tmp = _path + ".tmp";
                            File.WriteAllText(tmp, JsonSerializer.Serialize(_state), Encoding.UTF8);
                            File.Move(tmp, _path, overwrite: true);
                        }
                        catch { }
                    }
                }
            }
            catch
            {
                _state = new WarehouseState { SchemaVersion = 2 };
            }
        }
    }

    private sealed record TurnSnap(string Date, long UncachedInput, long CacheRead, long CacheWrite, long CacheEligibleInput, long OutputTokens, long ReasoningTokens, double CostUsd, double NetSavingsUsd, string? AgentKind = null);

    private sealed class WarehouseState
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, DailyUsagePoint> Daily { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, TurnSnap> SeenTurnSnapshots { get; set; } = new(StringComparer.Ordinal);
    }
}
