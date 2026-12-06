using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Polls local LLM runtimes (Ollama /api/ps + /api/tags, LM Studio /api/v0/models, llama.cpp, vLLM)
/// safely across concurrent tasks, normalizing OLLAMA_HOST (0.0.0.0 &amp; missing port).
/// </summary>
public sealed class LocalLlmPollerService
{
    private readonly HttpClient _http;

    public LocalLlmPollerService()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(450) };
    }

    public static string NormalizeOllamaHostUrl(string? envHost, string fallbackUrl)
    {
        if (string.IsNullOrWhiteSpace(envHost))
            return fallbackUrl.TrimEnd('/');

        var h = envHost.Trim();
        if (!h.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !h.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            h = "http://" + h;

        if (Uri.TryCreate(h, UriKind.Absolute, out var uri))
        {
            var host = uri.Host is "0.0.0.0" or "::" or "[::]" ? "127.0.0.1" : uri.Host;
            // If user set OLLAMA_HOST=127.0.0.1 without port, default to 11434 instead of port 80
            int port = uri.IsDefaultPort && !h.Contains($":{uri.Port}", StringComparison.Ordinal) ? 11434 : uri.Port;
            return $"{uri.Scheme}://{host}:{port}";
        }

        return fallbackUrl.TrimEnd('/');
    }

    public async Task<(List<LocalModelStatus> Models, Dictionary<string, bool> DetectedRuntimes)> PollAllAsync(
        AppSettingsState settings,
        CancellationToken ct)
    {
        var models = new List<LocalModelStatus>();
        var detected = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        var ollamaBase = NormalizeOllamaHostUrl(Environment.GetEnvironmentVariable("OLLAMA_HOST"), settings.OllamaUrl);

        var tasks = new Task[]
        {
            PollOllamaAsync(ollamaBase, models, detected, ct),
            PollLmStudioAsync(settings.LmStudioUrl.TrimEnd('/'), models, detected, ct),
            PollLlamaCppAsync(settings.LlamaCppUrl.TrimEnd('/'), models, detected, ct),
            PollVllmAsync(settings.VllmUrl.TrimEnd('/'), models, detected, ct)
        };

        await Task.WhenAll(tasks);
        return (models, new Dictionary<string, bool>(detected, StringComparer.OrdinalIgnoreCase));
    }

    private async Task PollOllamaAsync(string baseUrl, List<LocalModelStatus> models, ConcurrentDictionary<string, bool> detected, CancellationToken ct)
    {
        var loadedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var resp = await _http.GetAsync($"{baseUrl}/api/ps", ct);
            if (resp.IsSuccessStatusCode)
            {
                detected["ollama"] = true;
                var json = await resp.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("models", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var m in arr.EnumerateArray())
                    {
                        var name = m.TryGetProperty("name", out var n) ? n.GetString() ?? "unknown" : "unknown";
                        loadedNames.Add(name);
                        long size = m.TryGetProperty("size", out var s) && s.TryGetInt64(out var sv) ? sv : 0;
                        long vram = m.TryGetProperty("size_vram", out var v) && v.TryGetInt64(out var vv) ? vv : 0;
                        int ctx = m.TryGetProperty("context_length", out var c) && c.TryGetInt32(out var cv) ? cv : 0;
                        DateTimeOffset? exp = m.TryGetProperty("expires_at", out var ex) && DateTimeOffset.TryParse(ex.GetString(), out var ev) ? ev : null;

                        string? quant = null;
                        if (m.TryGetProperty("details", out var det) && det.TryGetProperty("quantization_level", out var q))
                            quant = q.GetString();

                        var (fam, _) = ContextExtractorService.ResolveFamily("ollama", name);
                        lock (models)
                        {
                            models.Add(new LocalModelStatus
                            {
                                Runtime = "Ollama",
                                Family = fam,
                                Name = name,
                                IsLoaded = true,
                                SizeBytes = size,
                                VramBytes = vram,
                                ContextLength = ctx,
                                Quantization = quant,
                                ExpiresAtUtc = exp?.ToUniversalTime(),
                                IsProcessing = false // Loaded in VRAM; actual active generation tracked via proxy
                            });
                        }
                    }
                }
            }
        }
        catch { }

        try
        {
            using var tagsResp = await _http.GetAsync($"{baseUrl}/api/tags", ct);
            if (!tagsResp.IsSuccessStatusCode) return;
            detected["ollama"] = true;

            var json = await tagsResp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("models", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return;

            foreach (var m in arr.EnumerateArray())
            {
                var name = m.TryGetProperty("name", out var n) ? n.GetString() ?? "unknown" : "unknown";
                if (loadedNames.Contains(name)) continue;

                long size = m.TryGetProperty("size", out var s) && s.TryGetInt64(out var sv) ? sv : 0;
                string? quant = null;
                if (m.TryGetProperty("details", out var det) && det.TryGetProperty("quantization_level", out var q))
                    quant = q.GetString();

                var (fam, _) = ContextExtractorService.ResolveFamily("ollama", name);
                lock (models)
                {
                    models.Add(new LocalModelStatus
                    {
                        Runtime = "Ollama",
                        Family = fam,
                        Name = name,
                        IsLoaded = false,
                        SizeBytes = size,
                        VramBytes = 0,
                        Quantization = quant,
                        IsProcessing = false
                    });
                }
            }
        }
        catch { }
    }

    private async Task PollLmStudioAsync(string baseUrl, List<LocalModelStatus> models, ConcurrentDictionary<string, bool> detected, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync($"{baseUrl}/api/v0/models", ct);
            if (!resp.IsSuccessStatusCode) return;
            detected["lmstudio"] = true;

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return;

            foreach (var m in arr.EnumerateArray())
            {
                var state = m.TryGetProperty("state", out var st) ? st.GetString() : null;
                bool isLoaded = string.Equals(state, "loaded", StringComparison.OrdinalIgnoreCase);

                var id = m.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "lmstudio-model" : "lmstudio-model";
                int ctx = m.TryGetProperty("loaded_context_length", out var c) && c.TryGetInt32(out var cv) ? cv : 0;
                var quant = m.TryGetProperty("quantization", out var q) ? q.GetString() : null;
                var (fam, _) = ContextExtractorService.ResolveFamily("lmstudio", id);

                lock (models)
                {
                    models.Add(new LocalModelStatus
                    {
                        Runtime = "LM Studio",
                        Family = fam,
                        Name = id,
                        IsLoaded = isLoaded,
                        ContextLength = ctx,
                        Quantization = quant,
                        IsProcessing = false
                    });
                }
            }
        }
        catch { }
    }

    private async Task PollLlamaCppAsync(string baseUrl, List<LocalModelStatus> models, ConcurrentDictionary<string, bool> detected, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync($"{baseUrl}/slots", ct);
            if (!resp.IsSuccessStatusCode) return;
            detected["llamacpp"] = true;

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return;

            bool busy = false;
            int nCtx = 0;
            string modelName = "llama-server";
            foreach (var slot in doc.RootElement.EnumerateArray())
            {
                if (slot.TryGetProperty("is_processing", out var ip) && ip.ValueKind == JsonValueKind.True)
                    busy = true;
                if (slot.TryGetProperty("n_ctx", out var nc) && nc.TryGetInt32(out var ncv))
                    nCtx = Math.Max(nCtx, ncv);
                if (slot.TryGetProperty("model", out var mp) && mp.GetString() is { Length: > 0 } mn)
                    modelName = Path.GetFileName(mn);
            }

            var (fam, _) = ContextExtractorService.ResolveFamily("llamacpp", modelName);
            lock (models)
            {
                models.Add(new LocalModelStatus
                {
                    Runtime = "llama.cpp",
                    Family = fam,
                    Name = modelName,
                    IsLoaded = true,
                    ContextLength = nCtx,
                    IsProcessing = busy
                });
            }
        }
        catch { }
    }

    private async Task PollVllmAsync(string baseUrl, List<LocalModelStatus> models, ConcurrentDictionary<string, bool> detected, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync($"{baseUrl}/metrics", ct);
            if (!resp.IsSuccessStatusCode) return;

            var text = await resp.Content.ReadAsStringAsync(ct);
            if (!text.Contains("vllm:", StringComparison.Ordinal))
                return;

            detected["vllm"] = true;
            double? kvUsage = null;
            bool running = false;

            var mKv = Regex.Match(text, @"vllm:(?:gpu_cache_usage_perc|kv_cache_usage_perc)\{[^}]*\}\s+([0-9.eE+-]+)");
            if (mKv.Success && double.TryParse(mKv.Groups[1].Value, CultureInfo.InvariantCulture, out var kv))
                kvUsage = Math.Round(kv * 100.0, 1);

            var mRun = Regex.Match(text, @"vllm:num_requests_running\{[^}]*\}\s+([0-9.]+)");
            if (mRun.Success && double.TryParse(mRun.Groups[1].Value, CultureInfo.InvariantCulture, out var r))
                running = r > 0;

            lock (models)
            {
                models.Add(new LocalModelStatus
                {
                    Runtime = "vLLM",
                    Family = "LocalLLM",
                    Name = "vLLM Active Model",
                    IsLoaded = true,
                    KvCacheUsagePercent = kvUsage,
                    IsProcessing = running
                });
            }
        }
        catch { }
    }
}
