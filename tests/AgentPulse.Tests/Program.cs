using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentPulse.Models;
using AgentPulse.Services;
using AgentPulse.Web;

int passed = 0;
int failed = 0;

void Assert(bool cond, string name)
{
    if (cond)
    {
        passed++;
        Console.WriteLine($"[PASS] {name}");
    }
    else
    {
        failed++;
        Console.Error.WriteLine($"[FAIL] {name}");
    }
}

void AssertNear(double actual, double expected, double tol, string name)
{
    Assert(Math.Abs(actual - expected) <= tol, $"{name} (actual={actual}, expected={expected})");
}

// 1. Provider Cache Inclusion / Exclusion Semantics
{
    var claudeTurn = new TurnUsageRecord { AgentKind = "claude", Model = "claude-sonnet-4" };
    PricingAndCacheEngine.PopulateNormalizedUsage(claudeTurn, rawInput: 1000, rawCacheRead: 8000, rawCacheWrite5m: 1000, rawCacheWrite1h: 0, rawOutput: 500, rawReasoning: 0, inputIncludesCached: false, cacheTelemetryPresent: true);
    Assert(claudeTurn.TotalInputTokens == 10_000, "Claude exclusive total_input = 1000+8000+1000");
    AssertNear(claudeTurn.CacheHitRate!.Value, 0.80, 0.001, "Claude CHR = 80%");

    var codexTurn = new TurnUsageRecord { AgentKind = "codex", Model = "gpt-5-codex" };
    PricingAndCacheEngine.PopulateNormalizedUsage(codexTurn, rawInput: 10_000, rawCacheRead: 9_000, rawCacheWrite5m: 0, rawCacheWrite1h: 0, rawOutput: 400, rawReasoning: 150, inputIncludesCached: true, cacheTelemetryPresent: true);
    Assert(codexTurn.UncachedInputTokens == 1000, "Codex inclusive uncached = 10000 - 9000");
    AssertNear(codexTurn.CacheHitRate!.Value, 0.90, 0.001, "Codex CHR = 90%");

    var agyTurn = new TurnUsageRecord { AgentKind = "antigravity", Model = "gemini-4-neon-high" };
    PricingAndCacheEngine.PopulateNormalizedUsage(agyTurn, rawInput: 5059, rawCacheRead: 43722, rawCacheWrite5m: 0, rawCacheWrite1h: 0, rawOutput: 889, rawReasoning: 0, inputIncludesCached: false, cacheTelemetryPresent: true);
    Assert(agyTurn.TotalInputTokens == 48_781, "Antigravity exclusive total_input matches empirical transcript");

    // Strict contract clamp if inclusive flag receives cache_read > input
    var guardTurn = new TurnUsageRecord { AgentKind = "gemini", Model = "gemini-2.5-pro" };
    PricingAndCacheEngine.PopulateNormalizedUsage(guardTurn, rawInput: 5000, rawCacheRead: 25000, rawCacheWrite5m: 0, rawCacheWrite1h: 0, rawOutput: 200, rawReasoning: 0, inputIncludesCached: true, cacheTelemetryPresent: true);
    Assert(guardTurn.TotalInputTokens == 5000 && guardTurn.CacheReadTokens == 5000 && guardTurn.UncachedInputTokens == 0, "Strict inclusive contract clamp prevents inflating TotalInputTokens");

    // Telemetry absent must return null CHR
    var oldOllama = new TurnUsageRecord { AgentKind = "ollama", Model = "qwen3" };
    PricingAndCacheEngine.PopulateNormalizedUsage(oldOllama, rawInput: 2000, rawCacheRead: 0, rawCacheWrite5m: 0, rawCacheWrite1h: 0, rawOutput: 100, rawReasoning: 0, inputIncludesCached: true, cacheTelemetryPresent: false);
    Assert(oldOllama.CacheHitRate is null && oldOllama.CacheMode == CacheAccountingMode.TelemetryAbsent, "TelemetryAbsent yields null CHR");
}

// 2. Net Cache Savings (1-turn cache write surcharge produces negative net savings)
{
    var bustTurn = new TurnUsageRecord { AgentKind = "claude", Model = "claude-sonnet-4" };
    PricingAndCacheEngine.PopulateNormalizedUsage(bustTurn, rawInput: 0, rawCacheRead: 0, rawCacheWrite5m: 100_000, rawCacheWrite1h: 0, rawOutput: 0, rawReasoning: 0, inputIncludesCached: false, cacheTelemetryPresent: true);
    Assert(bustTurn.NetCacheSavingsUsd < 0, "1-turn 5m cache write has negative net savings due to 1.25x surcharge");
}

// 3. Claude Code JSONL dedup + thinking/redacted_thinking + Raw-byte split Korean tailer
{
    var tmpDir = Path.Combine(Path.GetTempPath(), "AgentPulseTest_" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(tmpDir);
    try
    {
        var wh = new WarehouseStore(Path.Combine(tmpDir, "wh.json"));
        using var tailer = new LogTailerService(wh, tmpDir);

        var claudeDir = Path.Combine(tmpDir, ".claude", "projects", "C--proj");
        Directory.CreateDirectory(claudeDir);
        var claudeJsonl = Path.Combine(claudeDir, "sess1.jsonl");

        // Write partial line without newline first (simulate mid-flush) + UTF-8 Korean split
        string line1 = "{\"type\":\"assistant\",\"sessionId\":\"s1\",\"requestId\":\"req1\",\"timestamp\":\"2026-12-06T07:00:00Z\",\"message\":{\"id\":\"msg1\",\"model\":\"claude-sonnet-4\",\"usage\":{\"input_tokens\":500,\"output_tokens\":50,\"cache_read_input_tokens\":4500,\"cache_creation\":{\"ephemeral_5m_input_tokens\":0,\"ephemeral_1h_input_tokens\":0}},\"content\":[{\"type\":\"thinking\",\"thinking\":\"한국어 사고 테스트\"}]}}\n";
        string line2 = "{\"type\":\"assistant\",\"sessionId\":\"s1\",\"requestId\":\"req1\",\"timestamp\":\"2026-12-06T07:00:01Z\",\"message\":{\"id\":\"msg1\",\"model\":\"claude-sonnet-4\",\"usage\":{\"input_tokens\":500,\"output_tokens\":220,\"cache_read_input_tokens\":4500,\"cache_creation\":{\"ephemeral_5m_input_tokens\":0,\"ephemeral_1h_input_tokens\":0}},\"content\":[{\"type\":\"tool_use\",\"name\":\"mcp__linear__list_issues\",\"input\":{}}]}}\n";

        byte[] b1 = Encoding.UTF8.GetBytes(line1);
        int splitAt = b1.Length - 20;
        File.WriteAllBytes(claudeJsonl, b1[..splitAt]);
        tailer.TailSingleFile(claudeJsonl);
        var st0 = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        Assert(st0.Sessions.Count == 0, "Partial line without 0x0A is NOT prematurely parsed");

        using (var fs = new FileStream(claudeJsonl, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
        {
            fs.Write(b1[splitAt..]);
            fs.Write(Encoding.UTF8.GetBytes(line2));
        }
        tailer.TailSingleFile(claudeJsonl);
        var st1 = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        Assert(st1.Sessions.Count == 1, "Complete lines parsed cleanly after flush");
        Assert(st1.Sessions[0].TurnCount == 1 && st1.Sessions[0].OutputTokens == 220, "Claude (message.id, requestId) deduplicates chunks & keeps max output_tokens");
        Assert(st1.Sessions[0].LatestCoTPreview!.Contains("한국어 사고 테스트"), "Korean UTF-8 thinking preserved across partial read");
        Assert(st1.Sessions[0].ActiveMcps.Contains("mcp__linear__list_issues"), "MCP tool call tracked live");

        // 4. Codex CLI last_token_usage + rate_limits + encrypted reasoning
        var codexDir = Path.Combine(tmpDir, ".codex", "sessions", "2026", "12", "06");
        Directory.CreateDirectory(codexDir);
        var codexJsonl = Path.Combine(codexDir, "rollout-1.jsonl");
        File.WriteAllText(codexJsonl,
            "{\"timestamp\":\"2026-12-06T07:01:00Z\",\"type\":\"session_meta\",\"payload\":{\"id\":\"cx1\",\"cwd\":\"C:\\\\work\"}}\n" +
            "{\"timestamp\":\"2026-12-06T07:01:01Z\",\"type\":\"response_item\",\"payload\":{\"type\":\"reasoning\",\"encrypted_content\":\"AAAA\",\"summary\":[]}}\n" +
            "{\"timestamp\":\"2026-12-06T07:01:02Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"input_tokens\":8000,\"cached_input_tokens\":7200,\"output_tokens\":300,\"reasoning_output_tokens\":120},\"total_token_usage\":{\"input_tokens\":99000,\"cached_input_tokens\":80000,\"output_tokens\":5000}},\"rate_limits\":{\"primary\":{\"used_percent\":18.5,\"window_minutes\":300,\"resets_at\":1796600000}}}}\n",
            Encoding.UTF8);
        tailer.TailSingleFile(codexJsonl);
        var st2 = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        var codexSess = st2.Sessions.FirstOrDefault(s => s.AgentKind == "codex");
        Assert(codexSess is not null && codexSess.TotalInputTokens == 8000 && codexSess.CacheReadTokens == 7200, "Codex uses last_token_usage (not total_token_usage)");
        Assert(codexSess!.LatestCoTVisibility == CoTVisibility.EncryptedOrOmitted && codexSess.ReasoningTokens == 120, "Codex encrypted reasoning maps to EncryptedOrOmitted");
        Assert(st2.Quotas.Any(q => q.Provider == "Codex" && Math.Abs(q.UsedPercent - 18.5) < 0.01), "Codex rate_limits parsed with neutral provider name");

        // 5. Antigravity transcript.jsonl
        var agyDir = Path.Combine(tmpDir, ".gemini", "antigravity", "brain", "abc-123", ".system_generated", "logs");
        Directory.CreateDirectory(agyDir);
        var agyJsonl = Path.Combine(agyDir, "transcript.jsonl");
        File.WriteAllText(agyJsonl,
            "{\"type\":\"PLANNER_RESPONSE\",\"step_index\":1,\"created_at\":\"2026-12-06T07:02:00Z\",\"model\":\"gemini-4-neon-high\",\"input_tokens\":5000,\"cache_read_tokens\":25000,\"output_tokens\":600,\"thinking\":\"계획 점검\",\"tool_calls\":[{\"name\":\"invoke_subagent\",\"arguments\":{}}]}\n",
            Encoding.UTF8);
        tailer.TailSingleFile(agyJsonl);
        var st3 = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        var agySess = st3.Sessions.FirstOrDefault(s => s.AgentKind == "antigravity");
        Assert(agySess is not null && agySess.TotalInputTokens == 30_000 && Math.Abs(agySess.CacheHitRate!.Value - (25000.0 / 30000.0)) < 0.001, "Antigravity exclusive input+cache_read normalized accurately");
    }
    finally
    {
        try { Directory.Delete(tmpDir, true); } catch { }
    }
}

// 6. ThinkTagStreamSplitter (7-char holdback across split chunks)
{
    var sp = new ThinkTagStreamSplitter();
    var outAns = new StringBuilder();
    var outThk = new StringBuilder();
    string[] chunks = ["Hello <th", "ink>안녕하", "세요</thi", "nk>World!"];
    foreach (var c in chunks)
    {
        var (a, t) = sp.Feed(c);
        outAns.Append(a);
        outThk.Append(t);
    }
    var (fa, ft) = sp.Flush();
    outAns.Append(fa);
    outThk.Append(ft);
    Assert(outThk.ToString() == "안녕하세요", "7-char holdback splitter captures split <think>...</think> cleanly");
    Assert(outAns.ToString() == "Hello World!", "7-char holdback splitter strips tags from answer cleanly");
}

// 7. SecretRedactor & DPAPI Key Store
{
    string raw = "key=sk-ant-1234567890abcdef123456 and Bearer mySecretTokenValue123456 and C:\\Users\\alice\\secret";
    string red = SecretRedactor.Redact(raw, redactSecrets: true, redactPaths: true);
    Assert(!red.Contains("sk-ant-1234") && !red.Contains("mySecretTokenValue") && red.Contains(@"C:\Users\<user>"), "SecretRedactor masks keys, bearer tokens, and user paths");

    var dpDir = Path.Combine(Path.GetTempPath(), "AgentPulseDpapi_" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(dpDir);
    try
    {
        var ks = new DpapiKeyStore(dpDir);
        ks.SetCredential("deepseek", "sk-deepseek-test-9988776655", null, 25.0);
        string disk = File.ReadAllText(Path.Combine(dpDir, "keys.dpapi.json"));
        Assert(!disk.Contains("sk-deepseek-test-9988776655"), "DPAPI key file contains zero plaintext key");
        Assert(ks.TryGetDecryptedKey("deepseek") == "sk-deepseek-test-9988776655", "DPAPI decrypts round-trip accurately");
    }
    finally
    {
        try { Directory.Delete(dpDir, true); } catch { }
    }
}

// 8. Runaway loop & Cache Bust Detector
{
    var sess = new AgentSessionState { SessionId = "s", DisplayName = "S", CacheTtlSeconds = 300 };
    var turns = Enumerable.Range(0, 5).Select(i => new TurnUsageRecord
    {
        TurnId = $"t{i}",
        ToolSignature = "Bash:pytest",
        TimestampUtc = DateTimeOffset.UtcNow.AddSeconds(i * 10)
    }).ToList();
    PricingAndCacheEngine.UpdateLoopDetector(sess, turns);
    Assert(sess.LoopSeverity == "critical" && sess.ConsecutiveRepeatCount == 5, "5x identical tool calls triggers critical loop alert");

    var tPrev = new TurnUsageRecord { Model = "claude-sonnet-4", AgentKind = "claude", TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(-2) };
    PricingAndCacheEngine.PopulateNormalizedUsage(tPrev, 500, 50_000, 0, 0, 100, 0, false, true);
    var tCurr = new TurnUsageRecord { Model = "claude-sonnet-4", AgentKind = "claude", TimestampUtc = DateTimeOffset.UtcNow };
    PricingAndCacheEngine.PopulateNormalizedUsage(tCurr, 500, 0, 50_000, 0, 100, 0, false, true);
    var bust = PricingAndCacheEngine.EvaluateTurnTransition(sess, tPrev, tCurr);
    Assert(bust is not null && bust.Kind == CacheBustKind.PrefixInvalidation, "Cache drop inside TTL detected as PrefixInvalidation");

    // Warm-up transition from 0 cache_read should NOT trigger false bigRewrite alert
    var tWarm0 = new TurnUsageRecord { Model = "claude-sonnet-4", AgentKind = "claude", TimestampUtc = DateTimeOffset.UtcNow.AddSeconds(-30) };
    PricingAndCacheEngine.PopulateNormalizedUsage(tWarm0, 500, 0, 5_000, 0, 100, 0, false, true);
    var tWarm1 = new TurnUsageRecord { Model = "claude-sonnet-4", AgentKind = "claude", TimestampUtc = DateTimeOffset.UtcNow };
    PricingAndCacheEngine.PopulateNormalizedUsage(tWarm1, 500, 5_000, 4_000, 0, 100, 0, false, true);
    Assert(PricingAndCacheEngine.EvaluateTurnTransition(sess, tWarm0, tWarm1) is null, "Turn-1 warm-up does not false-trigger cache-bust");
}

// 9. Regression tests for Claude Code Review fixes (Opus 4.5 pricing, >300 turns cumulative, Codex total_tokens dedup, Warehouse upsert)
{
    var p45 = PricingAndCacheEngine.ResolvePricing("claude-opus-4-5-20251101", "claude");
    var p40 = PricingAndCacheEngine.ResolvePricing("claude-opus-4-20250514", "claude");
    AssertNear(p45.InputPerMillionUsd, 5.0, 0.001, "Opus 4.5 input pricing is $5/1M (not $15)");
    AssertNear(p40.InputPerMillionUsd, 15.0, 0.001, "Opus 4.0 input pricing remains $15/1M");

    var tmpDir = Path.Combine(Path.GetTempPath(), "AgentPulseReg_" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(tmpDir);
    try
    {
        var wh = new WarehouseStore(Path.Combine(tmpDir, "wh.json"));
        using var tailer = new LogTailerService(wh, tmpDir);

        // >300 turns cumulative check + duplicate guard
        var claudeDir = Path.Combine(tmpDir, ".claude", "projects", "C--reg");
        Directory.CreateDirectory(claudeDir);
        var cFile = Path.Combine(claudeDir, "long.jsonl");
        var sb = new StringBuilder();
        for (int i = 0; i < 310; i++)
        {
            sb.AppendLine($"{{\"type\":\"assistant\",\"sessionId\":\"long1\",\"requestId\":\"r{i}\",\"timestamp\":\"2026-12-06T07:00:00Z\",\"message\":{{\"id\":\"m{i}\",\"model\":\"claude-sonnet-4\",\"usage\":{{\"input_tokens\":100,\"output_tokens\":50,\"cache_read_input_tokens\":900,\"cache_creation\":{{\"ephemeral_5m_input_tokens\":0,\"ephemeral_1h_input_tokens\":0}}}},\"content\":[]}}}}");
        }
        File.WriteAllText(cFile, sb.ToString(), Encoding.UTF8);
        tailer.TailSingleFile(cFile);
        var st = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        var longSess = st.Sessions.First(s => s.SessionId == "claude-long1");
        Assert(longSess.TurnCount == 310 && longSess.TotalInputTokens == 310_000, "Cumulative session stats preserved beyond 300-turn window");

        // Codex repeated total_token_usage.total_tokens dedup
        var codexDir = Path.Combine(tmpDir, ".codex", "sessions", "2026", "12", "06");
        Directory.CreateDirectory(codexDir);
        var cxFile = Path.Combine(codexDir, "rollout-dup.jsonl");
        File.WriteAllText(cxFile,
            "{\"timestamp\":\"2026-12-06T07:01:00Z\",\"type\":\"session_meta\",\"payload\":{\"id\":\"cxdup\",\"cwd\":\"C:\\\\w\"}}\n" +
            "{\"timestamp\":\"2026-12-06T07:01:01Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"input_tokens\":1000,\"cached_input_tokens\":800,\"output_tokens\":100,\"reasoning_output_tokens\":0},\"total_token_usage\":{\"total_tokens\":1100}}}}\n" +
            "{\"timestamp\":\"2026-12-06T07:01:02Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"input_tokens\":1000,\"cached_input_tokens\":800,\"output_tokens\":100,\"reasoning_output_tokens\":0},\"total_token_usage\":{\"total_tokens\":1100}}}}\n",
            Encoding.UTF8);
        tailer.TailSingleFile(cxFile);
        var stCx = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        var cxSess = stCx.Sessions.First(s => s.SessionId == "codex-cxdup");
        Assert(cxSess.TurnCount == 1 && cxSess.TotalInputTokens == 1000, "Codex duplicate token_count with same total_tokens is deduplicated");

        // Corrupt DPAPI file backup preservation
        var corruptDir = Path.Combine(tmpDir, "dpapi");
        Directory.CreateDirectory(corruptDir);
        File.WriteAllText(Path.Combine(corruptDir, "keys.dpapi.json"), "{CORRUPT_JSON");
        _ = new DpapiKeyStore(corruptDir);
        Assert(Directory.GetFiles(corruptDir, "keys.dpapi.json.corrupt-*").Length == 1, "Corrupt DPAPI key file backed up before reset");

        // 10. v1.0.1 Family resolver, ContextExtractorService, and Antigravity subagent split
        Assert(ContextExtractorService.ResolveFamily("antigravity", "gemini-4-neon-high").Family == "Antigravity", "Family resolver maps Antigravity");
        Assert(ContextExtractorService.ResolveFamily("claude", "claude-opus-4-5").Family == "Claude", "Family resolver maps Claude");
        Assert(ContextExtractorService.ResolveFamily("codex", "gpt-5.6-sol").Family == "Codex", "Family resolver maps Codex");
        Assert(ContextExtractorService.ResolveFamily("ollama", "gemma3:12b-it-q4").Family == "Gemma", "Family resolver maps Gemma");
        Assert(ContextExtractorService.ResolveFamily("ollama", "qwen3:32b").Family == "Qwen", "Family resolver maps Qwen");
        var dyn = ContextExtractorService.ResolveFamily("ollama", "mycustombot-7b:latest");
        Assert(dyn.Family == "Mycustombot" && dyn.IsDynamicLocal, "Family resolver dynamically categorizes custom local models");
        var hfDyn = ContextExtractorService.ResolveFamily("ollama", "hf.co/user/Foo-GGUF:Q4_K_M");
        Assert(hfDyn.Family == "Foo" && hfDyn.IsDynamicLocal, "Family resolver strips repo owner and tag cleanly");
        var gptOss = ContextExtractorService.ResolveFamily("ollama", "gpt-oss:20b");
        Assert(gptOss.Family == "GPT-OSS" && gptOss.IsDynamicLocal, "Local gpt-oss is NOT misclassified as Codex");

        Assert(LocalLlmPollerService.NormalizeOllamaHostUrl("0.0.0.0:11435", "http://127.0.0.1:11434") == "http://127.0.0.1:11435", "NormalizeOllamaHostUrl rewrites 0.0.0.0 to 127.0.0.1");
        Assert(LocalLlmPollerService.NormalizeOllamaHostUrl("127.0.0.1", "http://127.0.0.1:11434") == "http://127.0.0.1:11434", "NormalizeOllamaHostUrl defaults missing port to 11434");

        var wsDir = Path.Combine(tmpDir, "ws");
        Directory.CreateDirectory(Path.Combine(wsDir, ".agents", "rules"));
        File.WriteAllText(Path.Combine(wsDir, "AGENTS.md"), "# AGENTS");
        File.WriteAllText(Path.Combine(wsDir, "CLAUDE.md"), "# CLAUDE");
        File.WriteAllText(Path.Combine(wsDir, ".agents", "rules", "style.md"), "# Style");
        var extractor = new ContextExtractorService(tmpDir);
        var ctx = extractor.ExtractContext("antigravity", wsDir, ["custom-cond"], null, null, ["extra-mod"]);
        Assert(ctx.Conditions.Contains("custom-cond") && ctx.Harnesses.Contains("Antigravity Workspace"), "ContextExtractor extracts & merges Conditions and Harnesses");
        Assert(ctx.Prompts.Contains("AGENTS.md") && ctx.Prompts.Contains("CLAUDE.md") && ctx.Prompts.Contains(".agents/rules/style.md"), "ContextExtractor extracts universal Prompts & Rules");
        Assert(ctx.Modules.Contains("extra-mod"), "ContextExtractor extracts Modules");

        var agySubDir = Path.Combine(tmpDir, ".gemini", "antigravity", "brain", "sub-999", ".system_generated", "logs");
        Directory.CreateDirectory(agySubDir);
        var agySubJsonl = Path.Combine(agySubDir, "transcript.jsonl");
        File.WriteAllText(agySubJsonl,
            "{\"type\":\"PLANNER_RESPONSE\",\"step_index\":1,\"created_at\":\"2026-12-06T09:00:00Z\",\"model\":\"gemini-4-neon-high\",\"input_tokens\":1000,\"cache_read_tokens\":5000,\"output_tokens\":200,\"tool_calls\":[{\"name\":\"invoke_subagent\",\"arguments\":{\"Role\":\"Code Reviewer\",\"TypeName\":\"research\"}}]}\n",
            Encoding.UTF8);
        tailer.TailSingleFile(agySubJsonl);
        var stSub = tailer.GetLiveState(new AppSettingsState { PrivacyMask = false });
        Assert(stSub.Sessions.Any(s => s.Role == "subagent" && s.ParentSessionId == "agy-sub-999" && s.DisplayName.Contains("Code Reviewer")), "Antigravity invoke_subagent populates separate Subagent card with parent link");

        // 11. v1.0.5 Hardware RAM, Honest Quotas, Neutral Naming, 2026 Pricing, 8-Lang ABCD Parity & Zero Demo/PII
        using var hwMon = new WindowsHardwareMonitorService();
        var (ramUsed, ramTotal) = hwMon.SampleSystemMemory();
        Assert(ramTotal > 0 && ramUsed >= 0 && ramUsed <= ramTotal, "WindowsHardwareMonitorService samples physical RAM (used <= total)");
        var hwSummary = hwMon.BuildSystemHardwareSummary([new GpuAdapterSummary { Name = "Mock", UsedVramMb = 1024, TotalVramMb = 8192, Source = "mock" }]);
        AssertNear(hwSummary.VramUsedPercent, 12.5, 0.2, "SystemHardwareSummary aggregates VRAM percent accurately");

        // 2026 Model pricing verification
        var pAstra = PricingAndCacheEngine.ResolvePricing("gpt-6.2-astra", "codex");
        var pCodex53 = PricingAndCacheEngine.ResolvePricing("gpt-5.3-codex", "codex");
        var pNeon = PricingAndCacheEngine.ResolvePricing("gemini-4-neon-high", "antigravity");
        var pLite = PricingAndCacheEngine.ResolvePricing("gemini-2.5-flash-lite", "gemini");
        var pHaiku45 = PricingAndCacheEngine.ResolvePricing("claude-haiku-4-5", "claude");
        var pOpus46 = PricingAndCacheEngine.ResolvePricing("claude-opus-4-6", "claude");
        var pOpus5 = PricingAndCacheEngine.ResolvePricing("claude-opus-5", "claude");
        var pGrok4 = PricingAndCacheEngine.ResolvePricing("grok-4", "grok");
        AssertNear(pAstra.InputPerMillionUsd, 8.0, 0.001, "GPT-6.2-Astra pricing is $8/1M input");
        AssertNear(pAstra.OutputPerMillionUsd, 40.0, 0.001, "GPT-6.2-Astra pricing is $40/1M output");
        AssertNear(pCodex53.InputPerMillionUsd, 1.75, 0.001, "GPT-5.3-Codex pricing is $1.75/1M input (before generic gpt-5)");
        AssertNear(pNeon.InputPerMillionUsd, 3.0, 0.001, "Gemini 4 Neon pricing is $3/1M input");
        AssertNear(pLite.InputPerMillionUsd, 0.10, 0.001, "Gemini 2.5 Flash-Lite pricing is $0.10/1M input");
        AssertNear(pHaiku45.OutputPerMillionUsd, 5.0, 0.001, "Claude Haiku 4.5 pricing is $5/1M output");
        AssertNear(pOpus5.InputPerMillionUsd, 5.0, 0.001, "Claude Opus 5 pricing is $5/1M input");
        AssertNear(pGrok4.InputPerMillionUsd, 3.0, 0.001, "Grok 4 pricing is $3/1M input (not free local)");
        Assert(pOpus46.DefaultContextWindow == 1_000_000, "Claude Opus 4.6 context window is 1M");

        // Codex monotonicity, Pro 100 no_limit vs estimated % + predicted rolling resets on Antigravity & Grok
        var qDir = Path.Combine(tmpDir, "qtest");
        Directory.CreateDirectory(Path.Combine(qDir, ".codex", "sessions", "2026", "12", "06"));
        Directory.CreateDirectory(Path.Combine(qDir, ".gemini", "antigravity", "brain", "ag1", ".system_generated", "logs"));
        Directory.CreateDirectory(Path.Combine(qDir, ".claude", "projects", "C--c1"));
        Directory.CreateDirectory(Path.Combine(qDir, ".grok", "sessions"));
        var nowIso = DateTimeOffset.UtcNow.AddMinutes(-15).ToString("o");
        var futureReset = DateTimeOffset.UtcNow.AddDays(3).ToUnixTimeSeconds();
        var cxNew = Path.Combine(qDir, ".codex", "sessions", "2026", "12", "06", "rollout-new.jsonl");
        var cxOld = Path.Combine(qDir, ".codex", "sessions", "2026", "12", "06", "rollout-old.jsonl");
        File.WriteAllText(cxNew,
            $"{{\"timestamp\":\"2026-12-06T20:00:00Z\",\"type\":\"event_msg\",\"payload\":{{\"type\":\"token_count\",\"info\":{{\"last_token_usage\":{{\"input_tokens\":1000,\"cached_input_tokens\":500,\"output_tokens\":100,\"reasoning_output_tokens\":0}},\"total_token_usage\":{{\"total_tokens\":1100}}}},\"rate_limits\":{{\"plan_type\":\"pro_100\",\"primary\":null,\"secondary\":{{\"used_percent\":66.0,\"window_minutes\":10080,\"resets_at\":{futureReset}}}}}}}}}\n",
            Encoding.UTF8);
        File.WriteAllText(cxOld,
            $"{{\"timestamp\":\"2026-12-06T12:00:00Z\",\"type\":\"event_msg\",\"payload\":{{\"type\":\"token_count\",\"info\":{{\"last_token_usage\":{{\"input_tokens\":2000,\"cached_input_tokens\":500,\"output_tokens\":100,\"reasoning_output_tokens\":0}},\"total_token_usage\":{{\"total_tokens\":2100}}}},\"rate_limits\":{{\"plan_type\":\"plus\",\"primary\":{{\"used_percent\":99.0,\"window_minutes\":300,\"resets_at\":{futureReset}}},\"secondary\":{{\"used_percent\":12.0,\"window_minutes\":10080,\"resets_at\":{futureReset}}}}}}}}}\n",
            Encoding.UTF8);
        var agQFile = Path.Combine(qDir, ".gemini", "antigravity", "brain", "ag1", ".system_generated", "logs", "transcript.jsonl");
        File.WriteAllText(agQFile,
            $"{{\"type\":\"PLANNER_RESPONSE\",\"step_index\":1,\"created_at\":\"{nowIso}\",\"model\":\"gemini-4-neon\",\"input_tokens\":100000,\"cache_read_tokens\":400000,\"output_tokens\":20000}}\n",
            Encoding.UTF8);
        var grokFile = Path.Combine(qDir, ".grok", "sessions", "g1.jsonl");
        File.WriteAllText(grokFile,
            "{\"model\":\"grok-3\",\"usage\":{\"prompt_tokens\":9999,\"completion_tokens\":999}}\n" +
            $"{{\"timestamp\":\"{nowIso}\",\"model\":\"grok-4\",\"usage\":{{\"prompt_tokens\":200000,\"prompt_tokens_details\":{{\"cached_tokens\":100000}},\"completion_tokens\":30000}}}}\n",
            Encoding.UTF8);

        var qWh = new WarehouseStore(Path.Combine(tmpDir, "qwh.json"));
        var qCachePath = Path.Combine(tmpDir, "quota-cache.json");
        using var qTailer = new LogTailerService(qWh, qDir, qCachePath);
        qTailer.TailSingleFile(cxNew);
        qTailer.TailSingleFile(cxOld);
        qTailer.TailSingleFile(agQFile);
        qTailer.TailSingleFile(grokFile);
        qTailer.IngestClaudeHookJson($"{{\"session_id\":\"cs1\",\"hook_event_name\":\"Stop\",\"rate_limits\":{{\"five_hour\":{{\"used_percentage\":14.0,\"resets_at\":{futureReset}}}}}}}");

        var qSt = qTailer.GetLiveState(new AppSettingsState { PrivacyMask = true });
        var qCards = qTailer.BuildUnifiedAgentQuotas(new AppSettingsState { PrivacyMask = true }, qSt.Sessions);
        var qClaude = qCards.First(x => x.AgentId == "claude");
        var qCodex = qCards.First(x => x.AgentId == "codex");
        var qAgy = qCards.First(x => x.AgentId == "antigravity");
        var qGrok = qCards.First(x => x.AgentId == "grok");
        var qGem = qTailer.BuildGeminiSubQuota(new AppSettingsState { PrivacyMask = true }, qSt.Sessions);

        Assert(qCards.Count == 4, "Top quota strip returns exact 4 frontier cards (Claude Code, Codex, Antigravity, Grok)");
        Assert(qClaude.DisplayName == "Claude Code" && qClaude.FiveHour.State == "active" && Math.Abs((qClaude.FiveHour.UsedPercent ?? 0) - 14.0) < 0.1 && qClaude.FiveHour.ResetsAtUtc is not null, "Claude Code statusLine Unix resets_at parsed & keeps proper name");
        Assert(qCodex.DisplayName == "Codex" && qCodex.PlanTier == "Pro 100" && qCodex.TierSource == "detected", "Codex newer rate_limits wins over older file & detects Pro 100");
        Assert(qCodex.FiveHour.State == "no_limit" && Math.Abs((qCodex.Weekly.RemainingPercent ?? 0) - 34.0) < 0.1, "Codex Pro 100 weekly-only uses no_limit on 5h & keeps 34% remaining");
        Assert(qAgy.DisplayName == "Antigravity" && qAgy.PlanTier == "" && qAgy.FiveHour.State == "estimated" && qAgy.FiveHour.IsEstimated && qAgy.FiveHour.ResetsAtUtc is not null && qAgy.Weekly.ResetsAtUtc is not null, "Antigravity computes honest estimated % + rolling predicted 5h/7d resets");
        Assert(qGrok.DisplayName == "Grok" && qGrok.IsConnected && qGrok.FiveHour.State == "estimated" && qGrok.Local7dTokens == 230_000 && qGrok.FiveHour.ResetsAtUtc is not null, "Grok drops timestampless lines, parses prompt_tokens_details.cached_tokens, & predicts reset");
        Assert(qGem.DisplayName == "Gemini CLI" && !qGem.IsConnected && qGem.FiveHour.State == "disconnected", "Gemini separated into collapsible drawer & disconnected when absent");

        // Quota cache persistence across restarts
        using var qReload = new LogTailerService(qWh, Path.Combine(tmpDir, "empty-home"), qCachePath);
        var qReloadCards = qReload.BuildUnifiedAgentQuotas(new AppSettingsState { PrivacyMask = true }, [new AgentSessionState { AgentKind = "claude", DisplayName = "Claude Code" }]);
        var qClaudeReload = qReloadCards.First(x => x.AgentId == "claude");
        Assert(qClaudeReload.FiveHour.State == "active" && Math.Abs((qClaudeReload.FiveHour.UsedPercent ?? 0) - 14.0) < 0.1, "Persisted quota-cache.json restores Claude Code 5h quota across restarts");

        // Legacy v1.0.4 Warehouse migration backfill (fixes false 100.0% cache hit bug!)
        var migPath = Path.Combine(tmpDir, "wh_v1.json");
        var todayKey = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        File.WriteAllText(migPath, $"{{\"Daily\":{{\"{todayKey}\":{{\"Date\":\"{todayKey}\",\"UncachedInput\":5000,\"CacheRead\":5000,\"CacheWrite\":0,\"CacheEligibleInput\":0,\"OutputTokens\":100,\"CacheHitRate\":0.5}}}},\"SeenTurnSnapshots\":{{}}}}", Encoding.UTF8);
        var migWh = new WarehouseStore(migPath);
        var extraTurn = new TurnUsageRecord { TurnId = "mig-turn-2", SessionId = "s-mig", AgentKind = "claude", Model = "claude-sonnet-4", TimestampUtc = DateTimeOffset.UtcNow };
        PricingAndCacheEngine.PopulateNormalizedUsage(extraTurn, rawInput: 500, rawCacheRead: 500, rawCacheWrite5m: 0, rawCacheWrite1h: 0, rawOutput: 50, rawReasoning: 0, inputIncludesCached: false, cacheTelemetryPresent: true);
        migWh.RecordTurn(extraTurn, allowUpsert: false);
        var todayMig = migWh.GetRecentDays(1).Last();
        AssertNear(todayMig.CacheHitRate ?? 0, 0.50, 0.01, "Legacy v1.0.4 warehouse backfill prevents false 100.0% Cache Hit Rate");
        Assert(todayMig.ByAgent.TryGetValue("claude", out var claudeAgStats) && claudeAgStats.Tokens == 1050, "Warehouse records per-agent daily breakdown for By-Agent chart tab");

        // ClaudeHookInstaller non-destructive chaining + uninstall restore
        var hookHome = Path.Combine(tmpDir, "hookhome");
        Directory.CreateDirectory(Path.Combine(hookHome, ".claude"));
        var claudeSettingsPath = Path.Combine(hookHome, ".claude", "settings.json");
        File.WriteAllText(claudeSettingsPath, "{\"customKey\":42,\"statusLine\":{\"type\":\"command\",\"command\":\"echo MY_BAR\"}}", Encoding.UTF8);
        var instRes = ClaudeHookInstaller.Install(@"C:\Tools\AgentPulse.exe", hookHome);
        Assert(instRes.Ok && instRes.Chained && ClaudeHookInstaller.IsInstalled(hookHome), "ClaudeHookInstaller chains existing statusLine non-destructively");
        var rawAfterInstall = File.ReadAllText(claudeSettingsPath, Encoding.UTF8);
        Assert(rawAfterInstall.Contains("\"customKey\": 42") && rawAfterInstall.Contains("--then-b64"), "ClaudeHookInstaller preserves unknown keys and encodes original command");
        Assert(ClaudeHookInstaller.Uninstall(hookHome) && !ClaudeHookInstaller.IsInstalled(hookHome), "ClaudeHookInstaller uninstalls cleanly");
        Assert(File.ReadAllText(claudeSettingsPath, Encoding.UTF8).Contains("echo MY_BAR"), "ClaudeHookInstaller restores original user statusLine on uninstall");

        // Stale hook detection & auto-repair + offline claude-statusline-latest.json + Auto Pro $22 baseline + 1-sample calibration
        var staleExe = Path.Combine(tmpDir, "missing-old.exe");
        var freshExe = Path.Combine(tmpDir, "AgentPulse.exe");
        File.WriteAllText(freshExe, "stub");
        File.WriteAllText(claudeSettingsPath, $"{{\"statusLine\":{{\"type\":\"command\",\"command\":\"\\\"{staleExe.Replace("\\", "\\\\")}\\\" --statusline-forward --then-b64 ZWNobw==\"}}}}", Encoding.UTF8);
        Assert(!ClaudeHookInstaller.IsInstalled(hookHome, verifyTargetExists: true), "Stale deleted statusLine executable is NOT treated as linked");
        var repaired = ClaudeHookInstaller.RepairStaleHookIfNeeded(freshExe, hookHome);
        Assert(repaired is { Ok: true, Chained: true } && ClaudeHookInstaller.IsInstalled(hookHome, verifyTargetExists: true) && File.ReadAllText(claudeSettingsPath, Encoding.UTF8).Contains("--then-b64 ZWNobw=="), "RepairStaleHookIfNeeded re-links valid EXE while preserving chained command");

        var offlineDir = Path.Combine(tmpDir, "offlineclaude");
        Directory.CreateDirectory(offlineDir);
        var offCachePath = Path.Combine(offlineDir, "quota-cache.json");
        var offStatusPath = Path.Combine(offlineDir, "claude-statusline-latest.json");
        var offWh = new WarehouseStore(Path.Combine(offlineDir, "wh.json"));
        var offClaudeHome = Path.Combine(tmpDir, "offchome");
        Directory.CreateDirectory(Path.Combine(offClaudeHome, ".claude", "projects", "p1"));
        var offJsonl = Path.Combine(offClaudeHome, ".claude", "projects", "p1", "s1.jsonl");
        File.WriteAllText(offJsonl, $"{{\"type\":\"assistant\",\"timestamp\":\"{DateTimeOffset.UtcNow.AddMinutes(-10):o}\",\"requestId\":\"r_o1\",\"message\":{{\"id\":\"m_o1\",\"model\":\"claude-opus-4-7\",\"usage\":{{\"input_tokens\":1000000,\"cache_read_input_tokens\":2000000,\"output_tokens\":200000}}}}}}\n", Encoding.UTF8);
        using (var offTailer = new LogTailerService(offWh, offClaudeHome, offCachePath))
        {
            offTailer.PollFiles(fullInitialScan: true);
            var estCard = offTailer.BuildUnifiedAgentQuotas(new AppSettingsState(), offTailer.GetLiveState(new AppSettingsState()).Sessions).First(c => c.AgentId == "claude");
            Assert(estCard.FiveHour.IsEstimated && (estCard.FiveHour.Detail?.Contains("$22 cap") ?? false), "Claude Auto uncalibrated baseline uses Pro $22/5h scale");

            File.WriteAllText(offStatusPath, $"{{\"session_id\":\"cs_off\",\"rate_limits\":{{\"five_hour\":{{\"used_percentage\":44.0,\"resets_at\":{DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds()}}},\"seven_day\":{{\"used_percentage\":27.0,\"resets_at\":{DateTimeOffset.UtcNow.AddDays(4).ToUnixTimeSeconds()}}}}}}}", Encoding.UTF8);
            offTailer.PollFiles(fullInitialScan: false);
            var liveCard = offTailer.BuildUnifiedAgentQuotas(new AppSettingsState(), offTailer.GetLiveState(new AppSettingsState()).Sessions).First(c => c.AgentId == "claude");
            Assert(!liveCard.FiveHour.IsEstimated && Math.Abs((liveCard.FiveHour.RemainingPercent ?? 0) - 56.0) < 0.2 && Math.Abs((liveCard.Weekly.RemainingPercent ?? 0) - 73.0) < 0.2, "Offline claude-statusline-latest.json hydrates live Claude 5h/7d quotas and calibrates after 1 sample");
        }

        // Legacy settings with DemoMode:true & Language:'zh' loads cleanly
        var legDir = Path.Combine(tmpDir, "leg");
        Directory.CreateDirectory(legDir);
        File.WriteAllText(Path.Combine(legDir, "settings.json"), "{\"Language\":\"zh\",\"DemoMode\":true}");
        var legSettings = new StoragePaths(legDir).LoadSettings();
        Assert(legSettings.Language == "zh-CN", "Legacy settings Language 'zh' normalizes to 'zh-CN' & ignores removed DemoMode");

        var recentWs = tailer.BuildRecentWorkspaces(
        [
            new AgentSessionState { DisplayName = "Old", Family = "Claude", AppSurface = "Claude", WorkspacePath = @"C:\Users\alice\proj-old", LastActivityUtc = DateTimeOffset.UtcNow.AddMinutes(-20) },
            new AgentSessionState { DisplayName = "New", Family = "Codex", AppSurface = "Codex", WorkspacePath = @"C:\Users\alice\proj-new", LastActivityUtc = DateTimeOffset.UtcNow.AddSeconds(-5) }
        ], new AppSettingsState { PrivacyMask = true });
        Assert(recentWs.Count == 2 && recentWs[0].ProjectName == "proj-new" && !recentWs[0].RoomOrFolder.Contains("alice"), "RecentWorkspaces sorted newest-first & user profile scrubbed");

        var asm = typeof(DashboardSnapshot).Assembly;
        string ReadEmbeddedText(string suffix)
        {
            var res = asm.GetManifestResourceNames().First(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            using var s = asm.GetManifestResourceStream(res)!;
            using var r = new StreamReader(s, Encoding.UTF8);
            return r.ReadToEnd();
        }
        var cssText = ReadEmbeddedText("wwwroot.styles.css");
        var jsText = ReadEmbeddedText("wwwroot.app.js");
        var htmlText = ReadEmbeddedText("wwwroot.index.html");
        Assert(cssText.Contains("--gauge-sub: #FFFFFF") && cssText.Contains("--gauge-cache: #64D2FF") && cssText.Contains("--gauge-other: #3FD47A"), "Unified Obsidian gauge colors (White/SkyBlue/Green) defined in CSS");
        Assert(!cssText.Contains(".qt-fill-local") && cssText.Contains(".qt-fill-sub.is-est"), "All 4 top quota cards use pure WHITE bars cleanly");
        Assert(!htmlText.Contains("btnDemoMode") && !jsText.Contains("demo_on"), "Demo mode cleanly removed from embedded UI assets");

        // Verify 8-language i18n keys match cleanly in exact ABCD order: en, es, ja, ko, mn, ru, zh-CN, zh-TW
        string[] expectedLangs = ["en", "es", "ja", "ko", "mn", "ru", "zh-CN", "zh-TW"];
        var langSelectMatch = Regex.Match(htmlText, @"<select[^>]*id=""langSelect""[^>]*>([\s\S]*?)</select>");
        var htmlLangOpts = Regex.Matches(langSelectMatch.Groups[1].Value, @"<option value=""([^""]+)"">").Select(m => m.Groups[1].Value).ToArray();
        Assert(htmlLangOpts.SequenceEqual(expectedLangs), $"HTML lang dropdown strictly follows 8-lang ABCD order ({string.Join(",", htmlLangOpts)})");

        List<string> ExtractLangKeys(string src, string code)
        {
            var pattern = code.Contains('-') ? $@"    ""{Regex.Escape(code)}"": \{{\r?\n([\s\S]*?)\r?\n    \}}" : $@"    {code}: \{{\r?\n([\s\S]*?)\r?\n    \}}";
            var mBlock = Regex.Match(src, pattern);
            if (!mBlock.Success) return [];
            return Regex.Matches(mBlock.Groups[1].Value, @"^\s+([a-z0-9_]+):", RegexOptions.Multiline)
                .Select(m => m.Groups[1].Value)
                .OrderBy(x => x)
                .ToList();
        }
        var baseKeys = ExtractLangKeys(jsText, "en");
        Assert(baseKeys.Count >= 95, $"i18n 'en' contains full UI dictionary ({baseKeys.Count} keys)");
        foreach (var langCode in expectedLangs.Skip(1))
        {
            var lKeys = ExtractLangKeys(jsText, langCode);
            Assert(baseKeys.SequenceEqual(lKeys), $"i18n '{langCode}' has exact 1:1 key parity with 'en' ({lKeys.Count} keys)");
        }

        var secSettings = new AppSettingsState { PrivacyMask = true, ExtraWorkspaceRoots = [@"C:\secret"], EstimatedCapsUsd = new(StringComparer.OrdinalIgnoreCase) { ["grok-5h"] = 60 } };
        var sanitized = DashboardServer.CloneSettings(secSettings, includeSecrets: false);
        Assert(sanitized.ExtraWorkspaceRoots.Count == 0 && sanitized.EstimatedCapsUsd["grok-5h"] == 60, "CloneSettings redacts workspace paths when PrivacyMask=true & preserves EstimatedCapsUsd");
        string[] forbiddenPii = ["C:\\Users\\", "OneDrive", "@gmail.com", "sk-proj-", "sk-ant-", "[Doc_K]"];
        Assert(forbiddenPii.All(p => !htmlText.Contains(p, StringComparison.OrdinalIgnoreCase) && !jsText.Contains(p, StringComparison.OrdinalIgnoreCase)), "Embedded frontend assets contain zero personal/company leakage");
    }
    finally
    {
        try { Directory.Delete(tmpDir, true); } catch { }
    }
}

Console.WriteLine($"\nSummary: {passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
