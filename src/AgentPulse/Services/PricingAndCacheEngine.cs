using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Versioned model pricing, provider-aware cache inclusion normalization, net savings,
/// prefill-anchored TTL countdown, cache-bust classification, and runaway-loop detection.
/// </summary>
public sealed class PricingAndCacheEngine
{
    private static readonly ModelPricing[] PricingTable =
    [
        // Anthropic Claude (specific newer tiers & context limits BEFORE general prefixes)
        new("opus-5", 5.0, 25.0, 0.10, 1.25, 2.00, false, 1_000_000),
        new("sonnet-5", 3.0, 15.0, 0.10, 1.25, 2.00, false, 1_000_000),
        new("opus-4-7", 5.0, 25.0, 0.10, 1.25, 2.00, false, 1_000_000),
        new("opus-4-6", 5.0, 25.0, 0.10, 1.25, 2.00, false, 1_000_000),
        new("opus-4-5", 5.0, 25.0, 0.10, 1.25, 2.00, false, 200_000),
        new("opus-4", 15.0, 75.0, 0.10, 1.25, 2.00, false, 200_000),
        new("sonnet-4-6", 3.0, 15.0, 0.10, 1.25, 2.00, false, 1_000_000),
        new("sonnet-4", 3.0, 15.0, 0.10, 1.25, 2.00, false, 200_000),
        new("haiku-4-5", 1.0, 5.0, 0.10, 1.25, 2.00, false, 200_000),
        new("haiku-4", 0.80, 4.0, 0.10, 1.25, 2.00, false, 200_000),
        new("claude-3-7", 3.0, 15.0, 0.10, 1.25, 2.00, false, 200_000),
        new("claude-3-5-sonnet", 3.0, 15.0, 0.10, 1.25, 2.00, false, 200_000),
        new("claude-3-5-haiku", 0.80, 4.0, 0.10, 1.25, 2.00, false, 200_000),

        // OpenAI / Codex (specific 2026 GPT-6 / GPT-5.3 tiers BEFORE generic gpt-5 / codex)
        new("gpt-6.2-astra", 8.0, 40.0, 0.05, 1.00, 1.00, true, 400_000),
        new("gpt-6.2-sol", 3.0, 15.0, 0.05, 1.00, 1.00, true, 400_000),
        new("gpt-6.1-terra", 3.0, 15.0, 0.05, 1.00, 1.00, true, 400_000),
        new("gpt-6", 3.0, 15.0, 0.05, 1.00, 1.00, true, 400_000),
        new("gpt-5.3-codex", 1.75, 14.0, 0.10, 1.00, 1.00, true, 400_000),
        new("gpt-5-codex", 1.50, 10.0, 0.10, 1.00, 1.00, true, 272_000),
        new("gpt-5", 1.25, 10.0, 0.10, 1.00, 1.00, true, 272_000),
        new("codex", 1.50, 6.0, 0.10, 1.00, 1.00, true, 272_000),
        new("o3", 2.0, 8.0, 0.10, 1.00, 1.00, true, 200_000),
        new("o4-mini", 1.10, 4.40, 0.25, 1.00, 1.00, true, 200_000),
        new("gpt-4.1", 2.0, 8.0, 0.25, 1.00, 1.00, true, 1_000_000),
        new("gpt-4o", 2.50, 10.0, 0.50, 1.00, 1.00, true, 128_000),

        // Google Gemini (specific variants BEFORE general families)
        new("gemini-4-neon", 3.0, 15.0, 0.05, 1.00, 1.00, true, 1_000_000),
        new("gemini-4", 2.0, 12.0, 0.05, 1.00, 1.00, true, 1_000_000),
        new("gemini-3.1-pro", 2.0, 12.0, 0.10, 1.00, 1.00, true, 1_000_000),
        new("gemini-3", 1.25, 10.0, 0.10, 1.00, 1.00, true, 1_000_000),
        new("gemini-2.5-flash-lite", 0.10, 0.40, 0.10, 1.00, 1.00, true, 1_000_000),
        new("gemini-2.5-flash", 0.30, 2.50, 0.10, 1.00, 1.00, true, 1_000_000),
        new("gemini-2.5-pro", 1.25, 10.0, 0.10, 1.00, 1.00, true, 1_000_000),
        new("gemini-2.0", 0.10, 0.40, 0.25, 1.00, 1.00, true, 1_000_000),

        // xAI Grok
        new("grok-code-fast", 0.20, 1.50, 0.25, 1.00, 1.00, true, 256_000),
        new("grok-4", 3.0, 15.0, 0.25, 1.00, 1.00, true, 256_000),
        new("grok-3-mini", 0.30, 0.50, 0.25, 1.00, 1.00, true, 131_072),
        new("grok-3", 3.0, 15.0, 0.25, 1.00, 1.00, true, 131_072),
        new("grok-2", 2.0, 10.0, 0.25, 1.00, 1.00, true, 131_072),
        new("grok", 3.0, 15.0, 0.25, 1.00, 1.00, true, 131_072),

        // DeepSeek / Local
        new("deepseek", 0.28, 0.42, 0.10, 1.00, 1.00, true, 128_000),
        new("qwen", 0.0, 0.0, 0.0, 1.00, 1.00, true, 32_768),
        new("llama", 0.0, 0.0, 0.0, 1.00, 1.00, true, 32_768),
        new("mistral", 0.0, 0.0, 0.0, 1.00, 1.00, true, 32_768),
    ];

    public static ModelPricing ResolvePricing(string? model, string? agentKind = null)
    {
        if (agentKind is "ollama" or "lmstudio" or "llamacpp" or "vllm")
            return new ModelPricing("local", 0.0, 0.0, 0.0, 1.0, 1.0, true, 32_768);

        var m = (model ?? "").ToLowerInvariant();
        foreach (var entry in PricingTable)
        {
            if (m.Contains(entry.Pattern, StringComparison.Ordinal))
                return entry;
        }

        if (m.Contains("claude", StringComparison.Ordinal) || agentKind == "claude")
            return new ModelPricing("claude-default", 3.0, 15.0, 0.10, 1.25, 2.00, false, 200_000);
        if (m.Contains("gemini", StringComparison.Ordinal) || agentKind is "antigravity" or "gemini")
            return new ModelPricing("gemini-default", 1.25, 10.0, 0.10, 1.00, 1.00, true, 1_000_000);
        if (agentKind == "codex")
            return new ModelPricing("codex-default", 1.50, 6.0, 0.10, 1.00, 1.00, true, 272_000);
        if (agentKind == "grok")
            return new ModelPricing("grok-default", 3.0, 15.0, 0.25, 1.00, 1.00, true, 131_072);

        return new ModelPricing("generic-local", 0.0, 0.0, 0.0, 1.0, 1.0, true, 32_768);
    }

    /// <summary>
    /// Normalizes raw provider input/cache fields respecting exclusive vs inclusive semantics.
    /// </summary>
    public static void PopulateNormalizedUsage(
        TurnUsageRecord turn,
        long rawInput,
        long rawCacheRead,
        long rawCacheWrite5m,
        long rawCacheWrite1h,
        long rawOutput,
        long rawReasoning,
        bool inputIncludesCached,
        bool cacheTelemetryPresent)
    {
        turn.OutputTokens = Math.Max(0, rawOutput);
        turn.ReasoningTokens = Math.Max(0, rawReasoning);

        if (!cacheTelemetryPresent)
        {
            turn.UncachedInputTokens = Math.Max(0, rawInput);
            turn.CacheReadTokens = 0;
            turn.CacheWrite5mTokens = 0;
            turn.CacheWrite1hTokens = 0;
            turn.CacheMode = CacheAccountingMode.TelemetryAbsent;
        }
        else if (inputIncludesCached)
        {
            // Strict contract clamp: when inclusive input < reported cached sum, clamp cached sum instead of inflating TotalInputTokens
            long safeInput = Math.Max(0, rawInput);
            if (rawCacheRead + rawCacheWrite5m + rawCacheWrite1h > safeInput)
            {
                turn.CacheReadTokens = Math.Min(Math.Max(0, rawCacheRead), safeInput);
                long remAfterRead = Math.Max(0, safeInput - turn.CacheReadTokens);
                turn.CacheWrite5mTokens = Math.Min(Math.Max(0, rawCacheWrite5m), remAfterRead);
                long remAfter5m = Math.Max(0, remAfterRead - turn.CacheWrite5mTokens);
                turn.CacheWrite1hTokens = Math.Min(Math.Max(0, rawCacheWrite1h), remAfter5m);
                turn.UncachedInputTokens = 0;
            }
            else
            {
                turn.CacheReadTokens = Math.Max(0, rawCacheRead);
                turn.CacheWrite5mTokens = Math.Max(0, rawCacheWrite5m);
                turn.CacheWrite1hTokens = Math.Max(0, rawCacheWrite1h);
                turn.UncachedInputTokens = Math.Max(0, safeInput - turn.CacheReadTokens - turn.CacheWrite5mTokens - turn.CacheWrite1hTokens);
            }
        }
        else
        {
            // Exclusive (Anthropic, Antigravity transcript.jsonl, llama.cpp native timings)
            turn.UncachedInputTokens = Math.Max(0, rawInput);
            turn.CacheReadTokens = Math.Max(0, rawCacheRead);
            turn.CacheWrite5mTokens = Math.Max(0, rawCacheWrite5m);
            turn.CacheWrite1hTokens = Math.Max(0, rawCacheWrite1h);
        }

        var pricing = ResolvePricing(turn.Model, turn.AgentKind);
        if (cacheTelemetryPresent)
        {
            bool hasExplicitWrite = rawCacheWrite5m > 0 || rawCacheWrite1h > 0 || turn.AgentKind == "claude";
            bool isClaudeViaAntigravity = turn.AgentKind == "antigravity"
                                          && turn.Model.Contains("claude", StringComparison.OrdinalIgnoreCase)
                                          && rawCacheWrite5m == 0 && rawCacheWrite1h == 0;

            turn.CacheMode = hasExplicitWrite || !pricing.ImplicitFreeCacheWrite
                ? CacheAccountingMode.ExplicitFull
                : CacheAccountingMode.ImplicitFreeWrite;
            turn.WriteCostEstimated = isClaudeViaAntigravity;
        }

        // Compute actual and no-cache baseline costs (apply >200K long-context multiplier on Gemini Pro tiers)
        double longInMul = 1.0, longOutMul = 1.0;
        if (turn.TotalInputTokens > 200_000 && pricing.Pattern is "gemini-2.5-pro" or "gemini-3.1-pro")
        {
            longInMul = 2.0;
            longOutMul = 1.5;
        }
        double baseIn = (pricing.InputPerMillionUsd * longInMul) / 1_000_000.0;
        double baseOut = (pricing.OutputPerMillionUsd * longOutMul) / 1_000_000.0;

        double inputActual =
            turn.UncachedInputTokens * baseIn +
            turn.CacheReadTokens * (baseIn * pricing.CacheReadMultiplier) +
            turn.CacheWrite5mTokens * (baseIn * pricing.CacheWrite5mMultiplier) +
            turn.CacheWrite1hTokens * (baseIn * pricing.CacheWrite1hMultiplier);

        double inputNoCache = turn.TotalInputTokens * baseIn;
        double outputCost = turn.OutputTokens * baseOut;

        turn.ActualCostUsd = inputActual + outputCost;
        turn.NoCacheBaselineCostUsd = inputNoCache + outputCost;
    }

    public static CacheBustAlert? EvaluateTurnTransition(
        AgentSessionState session,
        TurnUsageRecord? prevTurn,
        TurnUsageRecord currentTurn)
    {
        if (prevTurn is null)
            return null;

        long prevTotal = prevTurn.TotalInputTokens;
        long currTotal = currentTurn.TotalInputTokens;
        if (prevTotal < 2048 || currTotal < 2048)
            return null;

        double prevHit = prevTurn.CacheHitRate ?? 0;
        double currHit = currentTurn.CacheHitRate ?? 0;
        double gapSec = (currentTurn.TimestampUtc - prevTurn.TimestampUtc).TotalSeconds;
        long currWrite = currentTurn.CacheWrite5mTokens + currentTurn.CacheWrite1hTokens;

        // Sharp drop in context size indicates normal compaction
        if (currTotal < prevTotal * 0.60 && currHit < prevHit - 0.30)
        {
            currentTurn.CacheBust = CacheBustKind.ContextCompact;
            currentTurn.CacheBustDetail = $"Context compacted ({prevTotal:N0} -> {currTotal:N0} tok)";
            return null;
        }

        // Did a high cache drop happen? (avoid false positives during turn-1 warm-up when prev cache_read == 0)
        bool significantDrop = prevHit >= 0.65 && currHit <= prevHit - 0.45;
        bool bigRewrite = prevTurn.CacheReadTokens >= 2048 && currentTurn.CacheReadTokens < prevTurn.CacheReadTokens * 0.50 && currWrite >= 2048;

        if (!significantDrop && !bigRewrite)
            return null;

        var pricing = ResolvePricing(currentTurn.Model, currentTurn.AgentKind);
        double writeSurchargeUsd = (currWrite * pricing.InputPerMillionUsd / 1_000_000.0) * (pricing.CacheWrite5mMultiplier - pricing.CacheReadMultiplier);

        if (gapSec > session.CacheTtlSeconds)
        {
            currentTurn.CacheBust = CacheBustKind.IdleTtlExpire;
            currentTurn.CacheBustDetail = $"Idle gap {gapSec:F0}s exceeded {session.CacheTtlSeconds}s TTL";
        }
        else
        {
            currentTurn.CacheBust = CacheBustKind.PrefixInvalidation;
            currentTurn.CacheBustDetail = $"Cache dropped {prevHit:P0} -> {currHit:P0} within TTL ({gapSec:F0}s); check dynamic prompt/MCP/TodoWrite";
        }

        return new CacheBustAlert
        {
            SessionId = session.SessionId,
            AgentName = session.DisplayName,
            Model = currentTurn.Model,
            TimestampUtc = currentTurn.TimestampUtc,
            Kind = currentTurn.CacheBust,
            Detail = currentTurn.CacheBustDetail,
            PreviousHitRate = prevHit,
            CurrentHitRate = currHit,
            RewrittenTokens = currWrite > 0 ? currWrite : currentTurn.UncachedInputTokens,
            EstimatedWasteUsd = Math.Round(Math.Max(0, writeSurchargeUsd), 4)
        };
    }

    public static void UpdateTtlState(AgentSessionState session, TurnUsageRecord latestTurn, DateTimeOffset nowUtc)
    {
        if (latestTurn.CacheWrite1hTokens > 0)
            session.CacheTtlSeconds = 3600;
        else if (latestTurn.CacheWrite5mTokens > 0)
            session.CacheTtlSeconds = 300;
        else if (session.CacheTtlSeconds <= 0)
            session.CacheTtlSeconds = 300;

        // Prefill-anchored TTL calculation (NOT response flush time!)
        DateTimeOffset anchor;
        if (latestTurn.TurnStartUtc.HasValue)
        {
            var clampedStart = latestTurn.TurnStartUtc.Value;
            var minAllowed = latestTurn.TimestampUtc.AddSeconds(-120);
            anchor = clampedStart < minAllowed ? minAllowed : clampedStart;
        }
        else
        {
            double estPrefillOffsetSec = Math.Clamp(latestTurn.OutputTokens / 50.0, 5.0, 45.0);
            anchor = latestTurn.TimestampUtc.AddSeconds(-estPrefillOffsetSec);
        }

        session.PrefillAnchorUtc = anchor;

        // Anti-noise gate: only monitor TTL on Cache-Hot sessions
        if (latestTurn.TotalInputTokens < 4096 || (latestTurn.CacheReadTokens + latestTurn.CacheWrite5mTokens + latestTurn.CacheWrite1hTokens) == 0)
        {
            session.TtlRemainingSeconds = null;
            session.TtlSeverity = "none";
            session.AtRiskRewriteCostUsd = 0;
            session.TtlAdvisory = null;
            return;
        }

        int safetyMargin = session.CacheTtlSeconds >= 3600 ? 120 : 30;
        double elapsed = (nowUtc - anchor).TotalSeconds;
        double remaining = session.CacheTtlSeconds - elapsed - safetyMargin;

        session.TtlRemainingSeconds = Math.Round(remaining, 0);

        var pricing = ResolvePricing(session.Model, session.AgentKind);
        double writeRate = pricing.InputPerMillionUsd * pricing.CacheWrite5mMultiplier / 1_000_000.0;
        session.AtRiskRewriteCostUsd = Math.Round(latestTurn.TotalInputTokens * writeRate, 4);

        if (remaining <= 0)
        {
            session.TtlSeverity = "expired";
            session.TtlAdvisory = session.Role == "subagent"
                ? "Subagent cache TTL expired — consider 1h TTL or shorter idle gaps"
                : "Cache TTL expired — prefix rewrite cost likely on next turn";
        }
        else if (remaining <= 30)
        {
            session.TtlSeverity = "red";
            session.TtlAdvisory = $"Cache expires in {remaining:F0}s";
        }
        else if (remaining <= 60)
        {
            session.TtlSeverity = "amber";
            session.TtlAdvisory = $"Cache TTL warning ({remaining:F0}s left)";
        }
        else
        {
            session.TtlSeverity = "healthy";
            session.TtlAdvisory = null;
        }
    }

    public static void UpdateLoopDetector(AgentSessionState session, IReadOnlyList<TurnUsageRecord> turns)
    {
        if (turns.Count == 0)
        {
            session.ConsecutiveRepeatCount = 0;
            session.LoopSeverity = "none";
            session.RepeatedToolSignature = null;
            return;
        }

        string? lastSig = turns[^1].ToolSignature;
        if (string.IsNullOrEmpty(lastSig))
        {
            session.ConsecutiveRepeatCount = 0;
            session.LoopSeverity = "none";
            session.RepeatedToolSignature = null;
            return;
        }

        int streak = 1;
        for (int i = turns.Count - 2; i >= 0; i--)
        {
            if (string.Equals(turns[i].ToolSignature, lastSig, StringComparison.Ordinal))
                streak++;
            else
                break;
        }

        session.ConsecutiveRepeatCount = streak;
        session.RepeatedToolSignature = streak >= 3 ? lastSig : null;
        session.LoopSeverity = streak >= 5 ? "critical" : streak >= 3 ? "warn" : "none";
    }
}
