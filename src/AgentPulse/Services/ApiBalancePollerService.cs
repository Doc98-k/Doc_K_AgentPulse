using System.Net.Http.Headers;
using System.Text.Json;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Polls optional DPAPI-stored API keys with bounded SWR caching and honest capability tiers.
/// Never promises balance endpoints that providers do not offer.
/// </summary>
public sealed class ApiBalancePollerService
{
    private readonly DpapiKeyStore _keyStore;
    private readonly HttpClient _http;
    private readonly object _lock = new();
    private List<ApiBalanceStatus> _cached = new();
    private DateTimeOffset _lastPollUtc = DateTimeOffset.MinValue;

    private static readonly (string Id, string Display, string Tier, string DefaultNote)[] Providers =
    [
        ("deepseek", "DeepSeek API", "DirectBalance", "Official GET /user/balance endpoint (standard key supported)"),
        ("openrouter", "OpenRouter", "DirectBalance", "Standard key: /api/v1/key · Management key: /api/v1/credits"),
        ("moonshot", "Moonshot (Kimi)", "DirectBalance", "Official GET /v1/users/me/balance (.ai / .cn)"),
        ("siliconflow", "SiliconFlow", "DirectBalance", "Official GET /v1/user/info"),
        ("xai", "xAI (Grok)", "DirectBalance", "Requires Management Key + Team ID (/prepaid/balance)"),
        ("openai_admin", "OpenAI (Admin Key)", "AdminUsageOnly", "sk-admin-* required for /v1/organization/costs (no balance API)"),
        ("anthropic_admin", "Anthropic (Admin Key)", "AdminUsageOnly", "sk-ant-admin-* required for cost_report (no balance API)")
    ];

    public ApiBalancePollerService(DpapiKeyStore keyStore)
    {
        _keyStore = keyStore;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
    }

    public async Task<List<ApiBalanceStatus>> GetBalancesAsync(
        IReadOnlyDictionary<string, double> estimatedSpendByProvider,
        bool forceRefresh,
        CancellationToken ct)
    {
        if (!forceRefresh && (DateTimeOffset.UtcNow - _lastPollUtc).TotalSeconds < 60 && _cached.Count > 0)
        {
            lock (_lock)
            {
                return UpdateEstimatedSpend(_cached, estimatedSpendByProvider);
            }
        }

        var creds = _keyStore.GetAllMetadata();
        var results = new List<ApiBalanceStatus>();

        foreach (var (id, display, tier, defaultNote) in Providers)
        {
            creds.TryGetValue(id, out var meta);
            var rawKey = _keyStore.TryGetDecryptedKey(id);
            var masked = _keyStore.GetMaskedKey(id);

            var status = new ApiBalanceStatus
            {
                Provider = id,
                DisplayName = display,
                CapabilityTier = tier,
                HasConfiguredKey = !string.IsNullOrEmpty(rawKey),
                MaskedKey = masked,
                ManualBudgetUsd = meta?.ManualBudgetUsd,
                Note = defaultNote,
                Status = string.IsNullOrEmpty(rawKey)
                    ? (meta?.ManualBudgetUsd.HasValue == true ? "ok" : "unconfigured")
                    : "ok"
            };

            if (!string.IsNullOrEmpty(rawKey))
            {
                await PollProviderAsync(id, rawKey, meta?.ExtraAccountOrTeamId, status, ct);
            }

            results.Add(status);
        }

        lock (_lock)
        {
            _cached = results;
            _lastPollUtc = DateTimeOffset.UtcNow;
            return UpdateEstimatedSpend(_cached, estimatedSpendByProvider);
        }
    }

    private static List<ApiBalanceStatus> UpdateEstimatedSpend(
        List<ApiBalanceStatus> source,
        IReadOnlyDictionary<string, double> estimatedSpendByProvider)
    {
        var copy = new List<ApiBalanceStatus>(source.Count);
        foreach (var s in source)
        {
            double est = 0;
            if (s.Provider == "anthropic_admin") estimatedSpendByProvider.TryGetValue("claude", out est);
            else if (s.Provider == "openai_admin") estimatedSpendByProvider.TryGetValue("codex", out est);
            else if (s.Provider == "gemini")
            {
                estimatedSpendByProvider.TryGetValue("antigravity", out var a);
                estimatedSpendByProvider.TryGetValue("gemini", out var g);
                est = a + g;
            }
            else
            {
                estimatedSpendByProvider.TryGetValue(s.Provider, out est);
            }

            var clone = new ApiBalanceStatus
            {
                Provider = s.Provider,
                DisplayName = s.DisplayName,
                CapabilityTier = s.CapabilityTier,
                HasConfiguredKey = s.HasConfiguredKey,
                MaskedKey = s.MaskedKey,
                RemainingBalanceUsd = s.RemainingBalanceUsd ?? (s.ManualBudgetUsd.HasValue ? Math.Round(s.ManualBudgetUsd.Value - est, 4) : null),
                PeriodSpendUsd = s.PeriodSpendUsd,
                ManualBudgetUsd = s.ManualBudgetUsd,
                EstimatedLocalSpendUsd = Math.Round(est, 4),
                Currency = s.Currency,
                Status = s.Status,
                Note = s.Note,
                LastCheckedUtc = s.LastCheckedUtc
            };
            copy.Add(clone);
        }
        return copy;
    }

    private async Task PollProviderAsync(string id, string key, string? extra, ApiBalanceStatus target, CancellationToken ct)
    {
        try
        {
            target.LastCheckedUtc = DateTimeOffset.UtcNow;
            switch (id)
            {
                case "deepseek":
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.deepseek.com/user/balance");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode}"; return; }
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("balance_infos", out var arr) && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0)
                    {
                        var first = arr[0];
                        if (first.TryGetProperty("total_balance", out var tb) && double.TryParse(tb.ToString(), out var val))
                            target.RemainingBalanceUsd = val;
                        if (first.TryGetProperty("currency", out var cur))
                            target.Currency = cur.GetString() ?? "USD";
                    }
                    break;
                }
                case "openrouter":
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, "https://openrouter.ai/api/v1/key");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode}"; return; }
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("data", out var data))
                    {
                        if (data.TryGetProperty("limit_remaining", out var lr) && lr.ValueKind == JsonValueKind.Number)
                            target.RemainingBalanceUsd = lr.GetDouble();
                        if (data.TryGetProperty("usage", out var u) && u.ValueKind == JsonValueKind.Number)
                            target.PeriodSpendUsd = u.GetDouble();
                    }
                    break;
                }
                case "moonshot":
                {
                    var host = string.Equals(extra, "cn", StringComparison.OrdinalIgnoreCase) ? "api.moonshot.cn" : "api.moonshot.ai";
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://{host}/v1/users/me/balance");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode}"; return; }
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("available_balance", out var ab))
                        target.RemainingBalanceUsd = ab.GetDouble();
                    break;
                }
                case "siliconflow":
                {
                    var host = string.Equals(extra, "cn", StringComparison.OrdinalIgnoreCase) ? "api.siliconflow.cn" : "api.siliconflow.com";
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://{host}/v1/user/info");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode}"; return; }
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("totalBalance", out var tb) && double.TryParse(tb.ToString(), out var val))
                        target.RemainingBalanceUsd = val;
                    break;
                }
                case "xai":
                {
                    if (string.IsNullOrWhiteSpace(extra)) { target.Status = "error"; target.Note = "Team ID is required"; return; }
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://management-api.x.ai/v1/billing/teams/{Uri.EscapeDataString(extra)}/prepaid/balance");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode}"; return; }
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("total", out var tot) && tot.TryGetProperty("val", out var v) && double.TryParse(v.ToString(), out var cents))
                        target.RemainingBalanceUsd = Math.Round(cents / 100.0, 2);
                    break;
                }
                case "openai_admin":
                {
                    long startUnix = DateTimeOffset.UtcNow.AddDays(-7).ToUnixTimeSeconds();
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.openai.com/v1/organization/costs?start_time={startUnix}&bucket_width=1d");
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode} (sk-admin-* required)"; return; }
                    using var doc = JsonDocument.Parse(body);
                    double sum = 0;
                    if (doc.RootElement.TryGetProperty("data", out var buckets) && buckets.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var b in buckets.EnumerateArray())
                        {
                            if (b.TryGetProperty("results", out var res) && res.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var r in res.EnumerateArray())
                                {
                                    if (r.TryGetProperty("amount", out var amt) && amt.TryGetProperty("value", out var av) && av.TryGetDouble(out var d))
                                        sum += d;
                                }
                            }
                        }
                    }
                    target.PeriodSpendUsd = Math.Round(sum, 4);
                    target.Note = "7-day Organization actual spend";
                    break;
                }
                case "anthropic_admin":
                {
                    var startIso = DateTimeOffset.UtcNow.AddDays(-7).ToString("yyyy-MM-ddTHH:mm:ssZ");
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.anthropic.com/v1/organizations/cost_report?starting_at={Uri.EscapeDataString(startIso)}");
                    req.Headers.Add("x-api-key", key);
                    req.Headers.Add("anthropic-version", "2023-06-01");
                    using var resp = await _http.SendAsync(req, ct);
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    if (!resp.IsSuccessStatusCode) { target.Status = "error"; target.Note = $"HTTP {(int)resp.StatusCode} (sk-ant-admin-* required)"; return; }
                    using var doc = JsonDocument.Parse(body);
                    double sum = 0;
                    if (doc.RootElement.TryGetProperty("data", out var buckets) && buckets.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var b in buckets.EnumerateArray())
                        {
                            if (b.TryGetProperty("results", out var res) && res.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var r in res.EnumerateArray())
                                {
                                    if (r.TryGetProperty("amount", out var amt) && double.TryParse(amt.ToString(), out var cents))
                                        sum += cents / 100.0;
                                }
                            }
                        }
                    }
                    target.PeriodSpendUsd = Math.Round(sum, 4);
                    target.Note = "7-day Organization actual spend";
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            target.Status = "error";
            target.Note = ex.Message;
        }
    }
}
