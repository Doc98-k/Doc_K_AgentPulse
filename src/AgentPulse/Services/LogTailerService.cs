using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// High-speed Windows-safe incremental JSONL log tailer & normalizer across:
/// - Claude Code (~/.claude/projects/**/*.jsonl & subagents/*.jsonl)
/// - OpenAI Codex CLI (~/.codex/sessions/**/*.jsonl)
/// - Antigravity IDE (~/.gemini/antigravity/brain/*/.system_generated/logs/transcript.jsonl)
/// - Gemini CLI (~/.gemini/tmp/*/chats/session-*.json*)
/// - xAI Grok (~/.grok, $GROK_HOME, ~/.grok-cli)
/// - Plus live HTTP statusLine/Hook events and Opt-in Local LLM Tap Proxy turns.
/// Uses raw-byte 0x0A scanning (never StreamReader.ReadLine) + 64KB FileSystemWatcher + 1s hot poll.
/// </summary>
public sealed class LogTailerService : IDisposable
{
    private readonly string _userHome;
    private readonly string? _quotaCachePath;
    private readonly string? _claudeStatusLinePath;
    private readonly string _resolvedGrokRoot;
    private readonly WarehouseStore _warehouse;
    private readonly ContextExtractorService _contextExtractor;
    private readonly object _stateLock = new();
    private readonly object _pollGate = new();
    private DateTimeOffset _lastQuotaCacheWriteUtc = DateTimeOffset.MinValue;
    private DateTime _lastClaudeStatusLineWriteUtc = DateTime.MinValue;

    private readonly Dictionary<string, TailCursor> _cursors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AgentSessionState> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<TurnUsageRecord>> _sessionTurns = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SessionAccumulator> _accumulators = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TurnUsageRecord> _dedupClaudeTurns = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _codexLastTotalTokens = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, QuotaWindowInfo> _quotas = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<double>> _claudeCapSamples = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _weeklyResetAnchors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (string AgentKind, DateTimeOffset Ts, long Tokens, double CostUsd)> _rollingTurnLedger = new(StringComparer.Ordinal);
    private DateTimeOffset _codexLatestRateLimitTs = DateTimeOffset.MinValue;
    private string? _codexDetectedPlanType;
    private readonly List<CoTStreamEntry> _cotRing = new();
    private readonly List<CacheBustAlert> _cacheBusts = new();
    private readonly Dictionary<string, (int Count, DateTimeOffset LastUsed, bool ActiveNow)> _componentStats = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _pendingTurnStarts = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly ConcurrentQueue<string> _dirtyFiles = new();
    private long _totalCoTRamBytes;
    private const long MaxGlobalCoTRamBytes = 16 * 1024 * 1024;
    private const int MaxCoTEntriesPerSession = 20;

    public bool ClaudeDetected { get; private set; }
    public bool CodexDetected { get; private set; }
    public bool AntigravityDetected { get; private set; }
    public bool GeminiCliDetected { get; private set; }
    public bool GrokDetected { get; private set; }

    public LogTailerService(WarehouseStore warehouse, string? userHome = null, string? quotaCachePath = null)
    {
        _warehouse = warehouse;
        _userHome = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _quotaCachePath = quotaCachePath;
        _claudeStatusLinePath = string.IsNullOrWhiteSpace(quotaCachePath)
            ? null
            : Path.Combine(Path.GetDirectoryName(quotaCachePath) ?? string.Empty, "claude-statusline-latest.json");
        _resolvedGrokRoot = ResolveGrokRoot();
        _contextExtractor = new ContextExtractorService(_userHome);
        LoadQuotaCache();
    }

    public void StartWatchers()
    {
        TryAddWatcher(Path.Combine(_userHome, ".claude", "projects"), "*.jsonl");
        TryAddWatcher(Path.Combine(_userHome, ".codex", "sessions"), "*.jsonl");
        TryAddWatcher(Path.Combine(_userHome, ".gemini", "antigravity", "brain"), "*.jsonl");
        TryAddWatcher(Path.Combine(_userHome, ".gemini", "tmp"), "*.json*");
        var grokRoot = ResolveGrokRoot();
        if (!string.IsNullOrEmpty(grokRoot))
            TryAddWatcher(grokRoot, "*.jsonl");
    }

    private string ResolveGrokRoot()
    {
        var env = Environment.GetEnvironmentVariable("GROK_HOME");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env)) return env;
        var std = Path.Combine(_userHome, ".grok");
        if (Directory.Exists(std)) return std;
        var alt = Path.Combine(_userHome, ".grok-cli");
        if (Directory.Exists(alt)) return alt;
        return std;
    }

    private void TryAddWatcher(string path, string filter)
    {
        if (!Directory.Exists(path)) return;
        try
        {
            var fsw = new FileSystemWatcher(path, filter)
            {
                IncludeSubdirectories = true,
                InternalBufferSize = 65536,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime
            };
            fsw.Changed += (_, e) => _dirtyFiles.Enqueue(e.FullPath);
            fsw.Created += (_, e) => _dirtyFiles.Enqueue(e.FullPath);
            fsw.Renamed += (_, e) => _dirtyFiles.Enqueue(e.FullPath);
            fsw.Error += (_, _) =>
            {
                // Rebuild silently if NTFS overflowed
                try { fsw.EnableRaisingEvents = false; fsw.EnableRaisingEvents = true; } catch { }
            };
            fsw.EnableRaisingEvents = true;
            _watchers.Add(fsw);
        }
        catch { }
    }

    /// <summary>
    /// Scans recent/dirty files incrementally. Designed to run every ~1s safely.
    /// </summary>
    public void PollFiles(bool fullInitialScan = false)
    {
        if (!Monitor.TryEnter(_pollGate))
            return;
        try
        {
            PollFilesCore(fullInitialScan);
        }
        finally
        {
            Monitor.Exit(_pollGate);
        }
    }

    private void PollFilesCore(bool fullInitialScan)
    {
        var filesToScan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (_dirtyFiles.TryDequeue(out var dirty))
            filesToScan.Add(dirty);

        var cutoff = fullInitialScan ? DateTimeOffset.UtcNow.AddDays(-7) : DateTimeOffset.UtcNow.AddMinutes(-15);

        PollOfflineClaudeStatusLineFile();

        // 1. Claude Code
        var claudeProjects = Path.Combine(_userHome, ".claude", "projects");
        if (Directory.Exists(claudeProjects))
        {
            ClaudeDetected = true;
            CollectRecentFiles(claudeProjects, "*.jsonl", cutoff, filesToScan, maxFiles: fullInitialScan ? 250 : 30);
        }

        // 2. Codex CLI
        var codexSessions = Path.Combine(_userHome, ".codex", "sessions");
        if (Directory.Exists(codexSessions))
        {
            CodexDetected = true;
            CollectRecentFiles(codexSessions, "*.jsonl", cutoff, filesToScan, maxFiles: fullInitialScan ? 250 : 30);
        }

        // 3. Antigravity IDE
        var agyBrain = Path.Combine(_userHome, ".gemini", "antigravity", "brain");
        if (Directory.Exists(agyBrain))
        {
            AntigravityDetected = true;
            CollectAntigravityTranscripts(agyBrain, cutoff, filesToScan, maxFiles: fullInitialScan ? 180 : 25);
        }

        // 4. Gemini CLI (~/.gemini/tmp)
        var geminiTmp = Path.Combine(_userHome, ".gemini", "tmp");
        if (Directory.Exists(geminiTmp))
        {
            GeminiCliDetected = true;
            CollectRecentFiles(geminiTmp, "session-*.json*", cutoff, filesToScan, maxFiles: fullInitialScan ? 80 : 15);
        }

        // 5. xAI Grok (~/.grok or GROK_HOME or ~/.grok-cli)
        var grokRoot = ResolveGrokRoot();
        if (Directory.Exists(grokRoot))
        {
            GrokDetected = true;
            CollectRecentFiles(grokRoot, "*.jsonl", cutoff, filesToScan, maxFiles: fullInitialScan ? 80 : 15);
        }

        foreach (var file in filesToScan)
        {
            TailSingleFile(file);
        }

        lock (_stateLock)
        {
            if (_dedupClaudeTurns.Count > 2000)
            {
                var cutoffDedup = DateTimeOffset.UtcNow.AddHours(-2);
                foreach (var k in _dedupClaudeTurns.Where(kv => kv.Value.TimestampUtc < cutoffDedup).Select(kv => kv.Key).ToList())
                    _dedupClaudeTurns.Remove(k);
            }
        }

        if (fullInitialScan)
            _warehouse.Flush();
    }

    private static void CollectRecentFiles(string root, string pattern, DateTimeOffset cutoffUtc, HashSet<string> target, int maxFiles)
    {
        try
        {
            var found = new List<(string Path, DateTime Mtime)>();
            foreach (var f in Directory.EnumerateFiles(root, pattern, new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
            {
                try
                {
                    var mtime = File.GetLastWriteTimeUtc(f);
                    if (mtime >= cutoffUtc.UtcDateTime)
                        found.Add((f, mtime));
                }
                catch { }
            }

            foreach (var item in found.OrderByDescending(x => x.Mtime).Take(maxFiles))
                target.Add(item.Path);
        }
        catch { }
    }

    private static void CollectAntigravityTranscripts(string brainRoot, DateTimeOffset cutoffUtc, HashSet<string> target, int maxFiles)
    {
        try
        {
            var found = new List<(string Path, DateTime Mtime)>();
            foreach (var dir in Directory.EnumerateDirectories(brainRoot))
            {
                var tp = Path.Combine(dir, ".system_generated", "logs", "transcript.jsonl");
                if (!File.Exists(tp)) continue;
                try
                {
                    var mtime = File.GetLastWriteTimeUtc(tp);
                    if (mtime >= cutoffUtc.UtcDateTime)
                        found.Add((tp, mtime));
                }
                catch { }
            }
            foreach (var item in found.OrderByDescending(x => x.Mtime).Take(maxFiles))
                target.Add(item.Path);
        }
        catch { }
    }

    /// <summary>
    /// Raw-byte 0x0A scanner: never uses StreamReader.ReadLine(), never drops partial lines mid-flush.
    /// </summary>
    public void TailSingleFile(string path)
    {
        if (!File.Exists(path)) return;

        // Handle non-JSONL Gemini CLI session-*.json snapshot files separately
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            ParseGeminiJsonSnapshot(path);
            return;
        }

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            TailCursor cursor;
            lock (_stateLock)
            {
                if (!_cursors.TryGetValue(path, out cursor!))
                {
                    cursor = new TailCursor();
                    _cursors[path] = cursor;
                }
            }

            if (fs.Length < cursor.ByteOffset)
                cursor.ByteOffset = 0; // Truncated / rotated

            if (fs.Length == cursor.ByteOffset)
                return;

            fs.Seek(cursor.ByteOffset, SeekOrigin.Begin);
            long remaining = fs.Length - cursor.ByteOffset;
            // Read up to 4 MB per tick to keep UI snappy on huge 80MB+ rollouts
            int toRead = (int)Math.Min(remaining, 4 * 1024 * 1024);
            byte[] buf = new byte[toRead];
            int actuallyRead = 0;
            while (actuallyRead < toRead)
            {
                int n = fs.Read(buf, actuallyRead, toRead - actuallyRead);
                if (n <= 0) break;
                actuallyRead += n;
            }

            if (actuallyRead == 0) return;

            // Scan backwards for last 0x0A ('\n')
            int lastNewline = Array.LastIndexOf(buf, (byte)'\n', actuallyRead - 1);
            if (lastNewline < 0)
            {
                // Advance past oversized >4MB single lines so tailing never stalls forever
                if (actuallyRead == 4 * 1024 * 1024)
                    cursor.ByteOffset += actuallyRead;
                return;
            }

            int start = 0;
            if (cursor.ByteOffset == 0 && actuallyRead >= 3 && buf[0] == 0xEF && buf[1] == 0xBB && buf[2] == 0xBF)
            {
                start = 3; // Strip UTF-8 BOM
            }

            var kind = DetectLogKind(path);
            int pos = start;
            while (pos <= lastNewline)
            {
                int nl = Array.IndexOf(buf, (byte)'\n', pos, lastNewline - pos + 1);
                if (nl < 0) break;

                int len = nl - pos;
                if (len > 0 && buf[nl - 1] == (byte)'\r')
                    len--;

                if (len > 0)
                {
                    var span = new ReadOnlySpan<byte>(buf, pos, len);
                    ProcessJsonlLine(path, kind, span);
                }
                pos = nl + 1;
            }

            cursor.ByteOffset += lastNewline + 1;
        }
        catch
        {
            // Silently ignore transient locks/permissions (e.g. sandboxed/ACL files)
        }
    }

    private string DetectLogKind(string path)
    {
        var norm = path.Replace('/', '\\');
        if (norm.Contains(@"\.claude\projects\", StringComparison.OrdinalIgnoreCase)) return "claude";
        if (norm.Contains(@"\.codex\sessions\", StringComparison.OrdinalIgnoreCase)) return "codex";
        if (norm.Contains(@"\.gemini\antigravity\brain\", StringComparison.OrdinalIgnoreCase)) return "antigravity";
        if (norm.Contains(@"\.gemini\tmp\", StringComparison.OrdinalIgnoreCase)) return "gemini";
        if ((!string.IsNullOrEmpty(_resolvedGrokRoot) && norm.StartsWith(_resolvedGrokRoot.Replace('/', '\\').TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) ||
            norm.Contains(@"\.grok\", StringComparison.OrdinalIgnoreCase) ||
            norm.Contains(@"\.grok-cli\", StringComparison.OrdinalIgnoreCase)) return "grok";
        return "unknown";
    }

    public void ProcessJsonlLine(string filePath, string kind, ReadOnlySpan<byte> utf8Line)
    {
        try
        {
            switch (kind)
            {
                case "claude":
                    ParseClaudeLine(filePath, utf8Line);
                    break;
                case "codex":
                    ParseCodexLine(filePath, utf8Line);
                    break;
                case "antigravity":
                    ParseAntigravityLine(filePath, utf8Line);
                    break;
                case "gemini":
                    ParseGeminiJsonlLine(filePath, utf8Line);
                    break;
                case "grok":
                    ParseGrokLine(filePath, utf8Line);
                    break;
            }
        }
        catch { }
    }

    private void ParseGrokLine(string filePath, ReadOnlySpan<byte> line)
    {
        using var doc = ParseSkippingHeavyBlobs(line);
        if (doc is null) return;
        var root = doc.RootElement;
        if (!root.TryGetProperty("usage", out var u) || u.ValueKind != JsonValueKind.Object)
        {
            if (!root.TryGetProperty("payload", out var pl) || !pl.TryGetProperty("usage", out u))
                return;
        }

        long inTok = u.TryGetProperty("prompt_tokens", out var pt) ? pt.GetInt64() :
                     u.TryGetProperty("input_tokens", out var it) ? it.GetInt64() : 0;
        long outTok = u.TryGetProperty("completion_tokens", out var ct) ? ct.GetInt64() :
                      u.TryGetProperty("output_tokens", out var ot) ? ot.GetInt64() : 0;
        long cached = u.TryGetProperty("cached_tokens", out var ch) ? ch.GetInt64() :
                      (u.TryGetProperty("prompt_tokens_details", out var ptd) && ptd.ValueKind == JsonValueKind.Object && ptd.TryGetProperty("cached_tokens", out var pch) ? pch.GetInt64() : 0);
        if (inTok == 0 && outTok == 0) return;

        var model = root.TryGetProperty("model", out var mEl) ? mEl.GetString() ?? "grok-3" : "grok-3";
        var ts = ParseTimestamp(root, "timestamp");
        if (ts == DateTimeOffset.UnixEpoch)
            ts = ParseTimestamp(root, "created_at");
        if (ts == DateTimeOffset.UnixEpoch) return; // Require valid timestamp to avoid inflating active windows
        var sid = $"grok-{Path.GetFileNameWithoutExtension(filePath)}";

        var turn = new TurnUsageRecord
        {
            TurnId = $"grok|{sid}|{ts.ToUnixTimeMilliseconds()}|{inTok}|{outTok}",
            SessionId = sid,
            AgentKind = "grok",
            Model = model,
            TimestampUtc = ts,
            CoTVisibility = CoTVisibility.Unsupported
        };
        PricingAndCacheEngine.PopulateNormalizedUsage(turn, inTok, cached, 0, 0, outTok, 0, inputIncludesCached: true, cacheTelemetryPresent: cached > 0);
        RecordSessionTurn(turn, "main", null, "Grok", "");
    }

    #region Claude Code Parser (with (message.id, requestId) dedup + Utf8JsonReader blob skip)

    private void ParseClaudeLine(string filePath, ReadOnlySpan<byte> line)
    {
        using var doc = ParseSkippingHeavyBlobs(line);
        if (doc is null) return;
        var root = doc.RootElement;

        var type = root.TryGetProperty("type", out var tEl) ? tEl.GetString() : null;
        var sessionId = root.TryGetProperty("sessionId", out var sidEl) ? sidEl.GetString() : null;
        if (string.IsNullOrEmpty(sessionId))
            sessionId = Path.GetFileNameWithoutExtension(filePath);

        bool isSubagentFile = filePath.Replace('/', '\\').Contains(@"\subagents\", StringComparison.OrdinalIgnoreCase);
        bool isSidechain = root.TryGetProperty("isSidechain", out var sc) && sc.ValueKind == JsonValueKind.True;
        var agentId = root.TryGetProperty("agentId", out var agEl) ? agEl.GetString() : null;
        var effectiveSessionId = isSubagentFile && !string.IsNullOrEmpty(agentId)
            ? $"claude-sub-{agentId}"
            : isSidechain && !string.IsNullOrEmpty(agentId)
                ? $"claude-sub-{agentId}"
                : $"claude-{sessionId}";

        var ts = ParseTimestamp(root, "timestamp");

        if (type == "user")
        {
            lock (_stateLock) { _pendingTurnStarts[effectiveSessionId] = ts; }
            return;
        }

        if (type != "assistant") return;
        if (!root.TryGetProperty("message", out var msg) || msg.ValueKind != JsonValueKind.Object) return;

        var msgId = msg.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
        var reqId = root.TryGetProperty("requestId", out var rqEl) ? rqEl.GetString() ?? "" : "";
        var dedupKey = !string.IsNullOrEmpty(msgId) || !string.IsNullOrEmpty(reqId)
            ? $"claude|{msgId}|{reqId}"
            : $"claude|{filePath}|{ts.ToUnixTimeMilliseconds()}";

        var model = msg.TryGetProperty("model", out var mEl) ? mEl.GetString() ?? "claude" : "claude";
        var cwd = root.TryGetProperty("cwd", out var cwdEl) ? cwdEl.GetString() ?? "" : "";

        long inTok = 0, outTok = 0, cacheRead = 0, cacheWrite5m = 0, cacheWrite1h = 0;
        bool hasUsage = false;
        if (msg.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            hasUsage = true;
            if (usage.TryGetProperty("input_tokens", out var it)) inTok = it.GetInt64();
            if (usage.TryGetProperty("output_tokens", out var ot)) outTok = ot.GetInt64();
            if (usage.TryGetProperty("cache_read_input_tokens", out var cr)) cacheRead = cr.GetInt64();

            if (usage.TryGetProperty("cache_creation", out var cc) && cc.ValueKind == JsonValueKind.Object)
            {
                if (cc.TryGetProperty("ephemeral_5m_input_tokens", out var c5)) cacheWrite5m = c5.GetInt64();
                if (cc.TryGetProperty("ephemeral_1h_input_tokens", out var c1)) cacheWrite1h = c1.GetInt64();
            }
            if (cacheWrite5m == 0 && cacheWrite1h == 0 && usage.TryGetProperty("cache_creation_input_tokens", out var cci))
                cacheWrite5m = cci.GetInt64();
        }

        if (!hasUsage) return;

        var thinkingSb = new StringBuilder();
        bool hasRedacted = false;
        var tools = new List<string>();
        var toolSigParts = new List<string>();

        if (msg.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
        {
            foreach (var block in content.EnumerateArray())
            {
                var bt = block.TryGetProperty("type", out var btEl) ? btEl.GetString() : null;
                if (bt == "thinking" && block.TryGetProperty("thinking", out var thEl) && thEl.GetString() is { Length: > 0 } thStr)
                {
                    thinkingSb.AppendLine(thStr);
                }
                else if (bt == "redacted_thinking")
                {
                    hasRedacted = true;
                }
                else if (bt == "tool_use")
                {
                    var toolName = block.TryGetProperty("name", out var tn) ? tn.GetString() ?? "tool" : "tool";
                    tools.Add(toolName);
                    string target = "";
                    if (block.TryGetProperty("input", out var inp) && inp.ValueKind == JsonValueKind.Object)
                    {
                        if (toolName == "Skill" && inp.TryGetProperty("skill", out var sk))
                            TrackComponent($"Skill:{sk.GetString()}", ts);
                        else if (toolName is "Task" or "Agent" && inp.TryGetProperty("subagent_type", out var sa))
                            TrackComponent($"Subagent:{sa.GetString()}", ts);
                        else if (toolName.StartsWith("mcp__", StringComparison.Ordinal))
                        {
                            var parts = toolName.Split("__");
                            if (parts.Length >= 2) TrackComponent(parts[1], ts);
                        }

                        if (inp.TryGetProperty("command", out var cmd)) target = cmd.GetString() ?? "";
                        else if (inp.TryGetProperty("file_path", out var fp)) target = Path.GetFileName(fp.GetString() ?? "");
                    }
                    toolSigParts.Add(string.IsNullOrEmpty(target) ? toolName : $"{toolName}:{target[..Math.Min(40, target.Length)]}");
                }
            }
        }

        var cotText = thinkingSb.ToString().Trim();
        var cotVis = !string.IsNullOrEmpty(cotText)
            ? CoTVisibility.Summary
            : hasRedacted
                ? CoTVisibility.EncryptedOrOmitted
                : CoTVisibility.Unsupported;

        DateTimeOffset? turnStart = null;
        lock (_stateLock) { if (_pendingTurnStarts.TryGetValue(effectiveSessionId, out var tsStart)) turnStart = tsStart; }

        var turn = new TurnUsageRecord
        {
            TurnId = dedupKey,
            SessionId = effectiveSessionId,
            AgentKind = "claude",
            Model = model,
            TimestampUtc = ts,
            TurnStartUtc = turnStart == default ? null : turnStart,
            CoTVisibility = cotVis,
            CoTText = !string.IsNullOrEmpty(cotText) ? SecretRedactor.TruncateCoT(cotText) : null,
            CoTReasonHint = cotVis == CoTVisibility.Summary
                ? "Claude Thinking Summary"
                : hasRedacted ? "Claude redacted_thinking / omitted" : null,
            ToolCalls = tools,
            ToolSignature = toolSigParts.Count > 0 ? string.Join("|", toolSigParts) : null,
            TurnConditions = root.TryGetProperty("permissionMode", out var pmEl) && pmEl.GetString() is { Length: > 0 } pmStr
                ? [$"permission:{pmStr}"]
                : new List<string>(),
            TurnModules = tools.Where(t => t.StartsWith("mcp__", StringComparison.Ordinal) || t is "Skill" or "Task" or "Agent").Distinct().ToList()
        };

        PricingAndCacheEngine.PopulateNormalizedUsage(
            turn,
            rawInput: inTok,
            rawCacheRead: cacheRead,
            rawCacheWrite5m: cacheWrite5m,
            rawCacheWrite1h: cacheWrite1h,
            rawOutput: outTok,
            rawReasoning: 0,
            inputIncludesCached: false,
            cacheTelemetryPresent: true);

        UpsertClaudeDeduplicatedTurn(
            turn,
            role: (isSubagentFile || isSidechain) ? "subagent" : "main",
            parentSessionId: (isSubagentFile || isSidechain) ? $"claude-{sessionId}" : null,
            displayName: (isSubagentFile || isSidechain) ? $"Claude Code Subagent ({agentId ?? "sub"})" : "Claude Code",
            workspace: cwd);
    }

    #endregion

    #region Codex CLI Parser (last_token_usage + rate_limits + reasoning.summary)

    private sealed record CodexPendingTurn(string Text, bool Encrypted, List<string> Tools, List<string> Conditions);
    private readonly Dictionary<string, (string Model, string Cwd, string SessionId, string Policy)> _codexFileMeta = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CodexPendingTurn> _codexPendingTurn = new(StringComparer.OrdinalIgnoreCase);

    private void ParseCodexLine(string filePath, ReadOnlySpan<byte> line)
    {
        using var doc = ParseSkippingHeavyBlobs(line);
        if (doc is null) return;
        var root = doc.RootElement;

        var type = root.TryGetProperty("type", out var tEl) ? tEl.GetString() : null;
        var ts = ParseTimestamp(root, "timestamp");
        if (!root.TryGetProperty("payload", out var pl) || pl.ValueKind != JsonValueKind.Object) return;

        if (!_codexFileMeta.TryGetValue(filePath, out var meta))
            meta = ("gpt-5-codex", "", Path.GetFileNameWithoutExtension(filePath), "");

        if (type == "session_meta")
        {
            var sid = pl.TryGetProperty("id", out var idEl) ? idEl.GetString() :
                      pl.TryGetProperty("session_id", out var sidEl) ? sidEl.GetString() : meta.SessionId;
            var cwd = pl.TryGetProperty("cwd", out var cwdEl) ? cwdEl.GetString() ?? "" : meta.Cwd;
            _codexFileMeta[filePath] = (meta.Model, cwd, sid ?? meta.SessionId, meta.Policy);
            return;
        }

        if (type == "turn_context")
        {
            var model = pl.TryGetProperty("model", out var mEl) ? mEl.GetString() ?? meta.Model : meta.Model;
            var cwd = pl.TryGetProperty("cwd", out var cwdEl) ? cwdEl.GetString() ?? meta.Cwd : meta.Cwd;
            var ap = pl.TryGetProperty("approval_policy", out var apEl) ? apEl.GetString() ?? "" : "";
            var sbMode = pl.TryGetProperty("sandbox_policy", out var spEl) && spEl.TryGetProperty("mode", out var smEl) ? smEl.GetString() ?? "" : "";
            var pol = string.Join(",", new[] { string.IsNullOrEmpty(ap) ? "" : $"approval:{ap}", string.IsNullOrEmpty(sbMode) ? "" : $"sandbox:{sbMode}" }.Where(x => x.Length > 0));
            _codexFileMeta[filePath] = (model, cwd, meta.SessionId, pol);
            lock (_stateLock) { _pendingTurnStarts[$"codex-{meta.SessionId}"] = ts; }
            return;
        }

        var sessionKey = $"codex-{meta.SessionId}";

        if (type == "response_item")
        {
            var pt = pl.TryGetProperty("type", out var ptEl) ? ptEl.GetString() : null;
            if (pt == "reasoning")
            {
                var sb = new StringBuilder();
                if (pl.TryGetProperty("summary", out var sumArr) && sumArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var s in sumArr.EnumerateArray())
                    {
                        if (s.TryGetProperty("text", out var txt) && txt.GetString() is { Length: > 0 } str)
                            sb.AppendLine(str);
                    }
                }
                bool enc = pl.TryGetProperty("encrypted_content", out _);
                var existing = _codexPendingTurn.TryGetValue(sessionKey, out var ex) ? ex : new CodexPendingTurn("", false, new List<string>(), new List<string>());
                _codexPendingTurn[sessionKey] = new CodexPendingTurn(sb.Length > 0 ? sb.ToString().Trim() : existing.Text, enc || existing.Encrypted, existing.Tools, existing.Conditions);
            }
            else if (pt == "function_call")
            {
                var fn = pl.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "tool" : "tool";
                var existing = _codexPendingTurn.TryGetValue(sessionKey, out var ex) ? ex : new CodexPendingTurn("", false, new List<string>(), new List<string>());
                existing.Tools.Add(fn);
                _codexPendingTurn[sessionKey] = existing;
                TrackComponent(fn, ts);
            }
            return;
        }

        if (type == "event_msg")
        {
            var pt = pl.TryGetProperty("type", out var ptEl) ? ptEl.GetString() : null;
            if (pt == "agent_reasoning" && pl.TryGetProperty("text", out var rtxt) && rtxt.GetString() is { Length: > 0 } rs)
            {
                var existing = _codexPendingTurn.TryGetValue(sessionKey, out var ex) ? ex : new CodexPendingTurn("", false, new List<string>(), new List<string>());
                _codexPendingTurn[sessionKey] = new CodexPendingTurn(rs, existing.Encrypted, existing.Tools, existing.Conditions);
                return;
            }

            if (pt != "token_count") return;

            // Update live ChatGPT/Codex rate limits ONLY when snapshot timestamp is >= latest observed
            if (pl.TryGetProperty("rate_limits", out var rl) && rl.ValueKind == JsonValueKind.Object)
            {
                ApplyCodexRateLimitsSnapshot(rl, ts);
            }

            if (!pl.TryGetProperty("info", out var info) || info.ValueKind != JsonValueKind.Object) return;
            if (!info.TryGetProperty("last_token_usage", out var ltu) || ltu.ValueKind != JsonValueKind.Object) return;

            long inTok = ltu.TryGetProperty("input_tokens", out var it) ? it.GetInt64() : 0;
            long cachedTok = ltu.TryGetProperty("cached_input_tokens", out var ct) ? ct.GetInt64() : 0;
            long outTok = ltu.TryGetProperty("output_tokens", out var ot) ? ot.GetInt64() : 0;
            long reasonTok = ltu.TryGetProperty("reasoning_output_tokens", out var rt) ? rt.GetInt64() : 0;
            if (inTok == 0 && outTok == 0) return;

            long cumulativeTotal = info.TryGetProperty("total_token_usage", out var ttu) && ttu.TryGetProperty("total_tokens", out var ttEl)
                ? ttEl.GetInt64()
                : -1;
            if (cumulativeTotal > 0 && _codexLastTotalTokens.TryGetValue(sessionKey, out var prevTotal) && prevTotal == cumulativeTotal)
                return;
            if (cumulativeTotal > 0)
                _codexLastTotalTokens[sessionKey] = cumulativeTotal;

            var pending = _codexPendingTurn.TryGetValue(sessionKey, out var px) ? px : new CodexPendingTurn("", false, new List<string>(), new List<string>());
            _codexPendingTurn.Remove(sessionKey);

            var cotVis = !string.IsNullOrWhiteSpace(pending.Text)
                ? CoTVisibility.Summary
                : (reasonTok > 0 || pending.Encrypted)
                    ? CoTVisibility.EncryptedOrOmitted
                    : CoTVisibility.Unsupported;

            DateTimeOffset? turnStart = null;
            lock (_stateLock) { if (_pendingTurnStarts.TryGetValue(sessionKey, out var tsStart)) turnStart = tsStart; }

            // Codex can emit duplicate token_count for the exact same usage snapshot; key includes timestamp + counts
            var turnId = $"codex|{meta.SessionId}|{ts.ToUnixTimeMilliseconds()}|{inTok}|{outTok}";

            var turn = new TurnUsageRecord
            {
                TurnId = turnId,
                SessionId = sessionKey,
                AgentKind = "codex",
                Model = meta.Model,
                TimestampUtc = ts,
                TurnStartUtc = turnStart == default ? null : turnStart,
                CoTVisibility = cotVis,
                CoTText = !string.IsNullOrWhiteSpace(pending.Text) ? SecretRedactor.TruncateCoT(pending.Text) : null,
                CoTReasonHint = cotVis == CoTVisibility.Summary
                    ? "Codex Reasoning Summary"
                    : cotVis == CoTVisibility.EncryptedOrOmitted
                        ? $"Encrypted by OpenAI Responses API · {reasonTok:N0} reasoning tok"
                        : null,
                ToolCalls = pending.Tools,
                ToolSignature = pending.Tools.Count > 0 ? string.Join("|", pending.Tools) : null,
                TurnConditions = string.IsNullOrEmpty(meta.Policy)
                    ? new List<string>()
                    : meta.Policy.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
            };

            PricingAndCacheEngine.PopulateNormalizedUsage(
                turn,
                rawInput: inTok,
                rawCacheRead: cachedTok,
                rawCacheWrite5m: 0,
                rawCacheWrite1h: 0,
                rawOutput: outTok,
                rawReasoning: reasonTok,
                inputIncludesCached: true,
                cacheTelemetryPresent: true);

            RecordSessionTurn(turn, "main", null, "Codex", meta.Cwd);
        }
    }

    private void ApplyCodexRateLimitsSnapshot(JsonElement rl, DateTimeOffset ts)
    {
        if (ts == DateTimeOffset.UnixEpoch)
            return; // Ignore snapshots lacking a valid timestamp so older entries cannot overwrite newer ones

        lock (_stateLock)
        {
            if (_codexLatestRateLimitTs != DateTimeOffset.MinValue && ts < _codexLatestRateLimitTs)
                return;

            _codexLatestRateLimitTs = ts;

            string? limitId = rl.TryGetProperty("limit_id", out var lid) && lid.ValueKind == JsonValueKind.String
                ? lid.GetString()
                : null;

            string? detectedPlan = null;
            if (rl.TryGetProperty("plan_type", out var pt) && pt.ValueKind == JsonValueKind.String)
                detectedPlan = NormalizeCodexPlanType(pt.GetString());
            if (!string.IsNullOrEmpty(detectedPlan))
                _codexDetectedPlanType = detectedPlan;

            UpdateCodexQuotaSlotLocked("primary", "Codex Primary", rl, ts, limitId, _codexDetectedPlanType);
            UpdateCodexQuotaSlotLocked("secondary", "Codex Secondary", rl, ts, limitId, _codexDetectedPlanType);
            SaveQuotaCacheLocked(force: false);
        }
    }

    private static string? NormalizeCodexPlanType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToLowerInvariant() switch
        {
            "free" => "Free",
            "go" => "Go",
            "plus" => "Plus",
            "pro" => "Pro",
            "pro_100" or "pro100" or "pro-100" => "Pro 100",
            "pro_200" or "pro200" or "pro-200" => "Pro 200",
            "pro_500" or "pro500" or "pro-500" => "Pro 500",
            "team" => "Team",
            "business" => "Business",
            "enterprise" => "Enterprise",
            _ => null
        };
    }

    private void UpdateCodexQuotaSlotLocked(string bucketKey, string label, JsonElement rl, DateTimeOffset observedAt, string? limitId, string? planType)
    {
        var key = $"codex-{bucketKey}";
        if (!rl.TryGetProperty(bucketKey, out var b) || b.ValueKind != JsonValueKind.Object)
        {
            _quotas.Remove(key);
            return;
        }
        if (!b.TryGetProperty("used_percent", out var up) || up.ValueKind != JsonValueKind.Number ||
            !b.TryGetProperty("window_minutes", out var wm) || wm.ValueKind != JsonValueKind.Number)
        {
            _quotas.Remove(key);
            return;
        }

        double usedPct = up.GetDouble();
        int winMin = wm.GetInt32();
        if (!double.IsFinite(usedPct) || winMin <= 0)
        {
            _quotas.Remove(key);
            return;
        }

        DateTimeOffset? resets = b.TryGetProperty("resets_at", out var ra) ? ParseTimestampElement(ra) : null;
        if (resets == DateTimeOffset.UnixEpoch) resets = null;

        _quotas[key] = new QuotaWindowInfo
        {
            Provider = "Codex",
            Label = label,
            UsedPercent = Math.Round(Math.Clamp(usedPct, 0, 100), 1),
            WindowMinutes = winMin,
            ResetsAtUtc = resets,
            ObservedAtUtc = observedAt,
            LimitId = limitId,
            PlanType = planType,
            Source = "codex-jsonl"
        };
        if (winMin > 600 && resets.HasValue && resets.Value > DateTimeOffset.UtcNow.AddDays(-14))
            _weeklyResetAnchors["codex"] = resets.Value;
    }

    #endregion

    #region Antigravity IDE & Gemini CLI Parser

    private readonly Dictionary<string, (string ParentId, string RoleName)> _antigravitySubagentParents = new(StringComparer.OrdinalIgnoreCase);

    private void ParseAntigravityLine(string filePath, ReadOnlySpan<byte> line)
    {
        using var doc = ParseSkippingHeavyBlobs(line);
        if (doc is null) return;
        var root = doc.RootElement;

        var type = root.TryGetProperty("type", out var tEl) ? tEl.GetString() : null;
        var ts = ParseTimestamp(root, "created_at");

        // Extract conversation UUID from .../brain/<uuid>/.system_generated/logs/transcript.jsonl
        var parts = filePath.Replace('/', '\\').Split('\\');
        int brainIdx = Array.FindIndex(parts, p => p.Equals("brain", StringComparison.OrdinalIgnoreCase));
        var convId = (brainIdx >= 0 && brainIdx + 1 < parts.Length) ? parts[brainIdx + 1] : Path.GetFileNameWithoutExtension(filePath);
        var sessionKey = $"agy-{convId}";

        if (type == "USER_INPUT")
        {
            lock (_stateLock) { _pendingTurnStarts[sessionKey] = ts; }
            return;
        }

        if (type != "PLANNER_RESPONSE") return;

        long inTok = root.TryGetProperty("input_tokens", out var it) ? it.GetInt64() : 0;
        long cacheRead = root.TryGetProperty("cache_read_tokens", out var cr) ? cr.GetInt64() : 0;
        long outTok = root.TryGetProperty("output_tokens", out var ot) ? ot.GetInt64() : 0;
        var model = root.TryGetProperty("model", out var mEl) ? mEl.GetString() ?? "gemini" : "gemini";
        int stepIdx = root.TryGetProperty("step_index", out var si) ? si.GetInt32() : 0;
        var thinking = root.TryGetProperty("thinking", out var thEl) ? thEl.GetString() : null;

        var tools = new List<string>();
        var sigParts = new List<string>();
        var detectedPrompts = new List<string>();
        var detectedModules = new List<string>();
        if (root.TryGetProperty("tool_calls", out var tArr) && tArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var tc in tArr.EnumerateArray())
            {
                var name = tc.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "tool" : "tool";
                tools.Add(name);
                sigParts.Add(name);
                TrackComponent(name, ts);
                if (tc.TryGetProperty("arguments", out var args))
                {
                    var argStr = args.ToString();
                    if (argStr.Contains("SKILL.md", StringComparison.OrdinalIgnoreCase))
                    {
                        var skillName = ExtractSkillFolderName(argStr);
                        TrackComponent(skillName, ts);
                        detectedPrompts.Add($"Skill:{skillName}");
                    }
                    if (name == "invoke_subagent")
                    {
                        var roleName = args.TryGetProperty("Role", out var rl) ? rl.GetString() ?? "Subagent" : "Subagent";
                        var typeName = args.TryGetProperty("TypeName", out var tn) ? tn.GetString() ?? "research" : "research";
                        detectedModules.Add($"Subagent:{roleName} ({typeName})");
                        TrackComponent($"Subagent:{roleName}", ts);
                        // Also spawn/mark virtual subagent card correlated to this Antigravity lead session
                        var subKey = $"agy-sub-{convId[..Math.Min(8, convId.Length)]}-{roleName.Replace(' ', '-')}";
                        lock (_stateLock)
                        {
                            _antigravitySubagentParents[subKey] = (sessionKey, $"{roleName} ({typeName})");
                            if (!_sessions.ContainsKey(subKey))
                            {
                                _sessions[subKey] = new AgentSessionState
                                {
                                    SessionId = subKey,
                                    AgentKind = "antigravity",
                                    Family = "Antigravity",
                                    AppSurface = "Antigravity",
                                    ProjectOrTask = $"Subagent: {roleName}",
                                    DisplayName = $"Antigravity Subagent · {roleName}",
                                    Role = "subagent",
                                    ParentSessionId = sessionKey,
                                    ParentDisplayName = $"Antigravity ({convId[..Math.Min(8, convId.Length)]})",
                                    Model = model,
                                    Status = "active",
                                    RunState = AgentRunState.Active,
                                    IsCurrentlyActive = (DateTimeOffset.UtcNow - ts).TotalMinutes < 5,
                                    LastActivityUtc = ts,
                                    ExecutionContext = new AgentExecutionContext
                                    {
                                        Conditions = ["subagent-sandbox", $"type:{typeName}"],
                                        Harnesses = ["Antigravity Workspace"],
                                        Modules = [$"Subagent:{typeName}"]
                                    }
                                };
                            }
                            else
                            {
                                _sessions[subKey].LastActivityUtc = ts;
                                _sessions[subKey].IsCurrentlyActive = (DateTimeOffset.UtcNow - ts).TotalMinutes < 5;
                            }
                        }
                    }
                }
            }
        }

        if (inTok == 0 && cacheRead == 0 && outTok == 0) return;

        DateTimeOffset? turnStart = null;
        lock (_stateLock) { if (_pendingTurnStarts.TryGetValue(sessionKey, out var tsStart)) turnStart = tsStart; }

        var turn = new TurnUsageRecord
        {
            TurnId = $"agy|{convId}|{stepIdx}",
            SessionId = sessionKey,
            AgentKind = "antigravity",
            Model = model,
            TimestampUtc = ts,
            TurnStartUtc = turnStart == default ? null : turnStart,
            CoTVisibility = !string.IsNullOrWhiteSpace(thinking) ? CoTVisibility.Summary : CoTVisibility.Unsupported,
            CoTText = !string.IsNullOrWhiteSpace(thinking) ? SecretRedactor.TruncateCoT(thinking) : null,
            CoTReasonHint = !string.IsNullOrWhiteSpace(thinking) ? "Antigravity Thought Summary" : null,
            ToolCalls = tools,
            ToolSignature = sigParts.Count > 0 ? string.Join("|", sigParts) : null,
            TurnPrompts = detectedPrompts,
            TurnModules = detectedModules
        };

        // Empirically verified on this host: Antigravity input_tokens EXCLUDES cache_read_tokens
        PricingAndCacheEngine.PopulateNormalizedUsage(
            turn,
            rawInput: inTok,
            rawCacheRead: cacheRead,
            rawCacheWrite5m: 0,
            rawCacheWrite1h: 0,
            rawOutput: outTok,
            rawReasoning: 0,
            inputIncludesCached: false,
            cacheTelemetryPresent: true);

        var agyWorkspace = root.TryGetProperty("workspace", out var wsEl) && wsEl.ValueKind == JsonValueKind.String ? wsEl.GetString() ?? "" :
                           root.TryGetProperty("cwd", out var cwdEl) && cwdEl.ValueKind == JsonValueKind.String ? cwdEl.GetString() ?? "" : "";
        RecordSessionTurn(turn, "main", null, $"Antigravity ({convId[..Math.Min(8, convId.Length)]})", agyWorkspace);
    }

    private static string ExtractSkillFolderName(string argStr)
    {
        var norm = argStr.Replace('\\', '/');
        var idx = norm.IndexOf("/skills/", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            var rest = norm[(idx + 8)..];
            var slash = rest.IndexOf('/');
            if (slash > 0) return rest[..slash];
        }
        return "SKILL.md";
    }

    private void ParseGeminiJsonlLine(string filePath, ReadOnlySpan<byte> line)
    {
        using var doc = ParseSkippingHeavyBlobs(line);
        if (doc is null) return;
        ParseGeminiMessageElement(filePath, doc.RootElement, 0);
    }

    private void ParseGeminiJsonSnapshot(string filePath)
    {
        try
        {
            var mtime = File.GetLastWriteTimeUtc(filePath);
            lock (_stateLock)
            {
                if (_cursors.TryGetValue(filePath, out var c) && c.ByteOffset == mtime.Ticks)
                    return;
                _cursors[filePath] = new TailCursor { ByteOffset = mtime.Ticks };
            }

            var bytes = File.ReadAllBytes(filePath);
            using var doc = JsonDocument.Parse(bytes);
            if (doc.RootElement.TryGetProperty("messages", out var msgs) && msgs.ValueKind == JsonValueKind.Array)
            {
                int idx = 0;
                foreach (var msg in msgs.EnumerateArray())
                {
                    ParseGeminiMessageElement(filePath, msg, idx++);
                }
            }
        }
        catch { }
    }

    private void ParseGeminiMessageElement(string filePath, JsonElement msg, int idx)
    {
        if (!msg.TryGetProperty("usageMetadata", out var um) && !msg.TryGetProperty("tokens", out um))
            return;

        long prompt = um.TryGetProperty("promptTokenCount", out var pt) ? pt.GetInt64() :
                      um.TryGetProperty("input", out var inp) ? inp.GetInt64() : 0;
        long cached = um.TryGetProperty("cachedContentTokenCount", out var cc) ? cc.GetInt64() :
                      um.TryGetProperty("cached", out var ch) ? ch.GetInt64() : 0;
        long cand = um.TryGetProperty("candidatesTokenCount", out var ct) ? ct.GetInt64() :
                    um.TryGetProperty("output", out var outEl) ? outEl.GetInt64() : 0;
        long thoughts = um.TryGetProperty("thoughtsTokenCount", out var th) ? th.GetInt64() :
                        um.TryGetProperty("thoughts", out var th2) ? th2.GetInt64() : 0;

        if (prompt == 0 && cand == 0) return;

        var model = msg.TryGetProperty("model", out var mEl) ? mEl.GetString() ?? "gemini" : "gemini";
        var ts = ParseTimestamp(msg, "timestamp");
        var sid = $"gemini-{Path.GetFileNameWithoutExtension(filePath)}";

        var thSb = new StringBuilder();
        if (msg.TryGetProperty("thoughts", out var thArr) && thArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in thArr.EnumerateArray())
            {
                var subj = item.TryGetProperty("subject", out var s) ? s.GetString() : "";
                var desc = item.TryGetProperty("description", out var d) ? d.GetString() : "";
                if (!string.IsNullOrWhiteSpace(subj) || !string.IsNullOrWhiteSpace(desc))
                    thSb.AppendLine($"[{subj}] {desc}".Trim());
            }
        }

        var cotText = thSb.ToString().Trim();
        var vis = !string.IsNullOrEmpty(cotText)
            ? CoTVisibility.Summary
            : thoughts > 0 ? CoTVisibility.EncryptedOrOmitted : CoTVisibility.Unsupported;

        var msgId = msg.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : null;
        var turn = new TurnUsageRecord
        {
            TurnId = !string.IsNullOrWhiteSpace(msgId) ? $"gemini|{sid}|{msgId}" : $"gemini|{sid}|idx:{idx}",
            SessionId = sid,
            AgentKind = "gemini",
            Model = model,
            TimestampUtc = ts,
            CoTVisibility = vis,
            CoTText = !string.IsNullOrEmpty(cotText) ? SecretRedactor.TruncateCoT(cotText) : null,
            CoTReasonHint = vis == CoTVisibility.EncryptedOrOmitted ? $"includeThoughts disabled · {thoughts:N0} thought tok" : null
        };

        PricingAndCacheEngine.PopulateNormalizedUsage(
            turn,
            rawInput: prompt,
            rawCacheRead: cached,
            rawCacheWrite5m: 0,
            rawCacheWrite1h: 0,
            rawOutput: cand + thoughts,
            rawReasoning: thoughts,
            inputIncludesCached: true,
            cacheTelemetryPresent: true);

        UpsertGeminiTurn(turn, "Gemini", "");
    }

    #endregion

    #region Live Hook, OTLP-HTTP, and Local Proxy Ingestion

    public void IngestClaudeHookJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var eventName = root.TryGetProperty("hook_event_name", out var ev) ? ev.GetString() ?? "" : "";
            var sessionId = root.TryGetProperty("session_id", out var sid) ? sid.GetString() ?? "default" : "default";
            var toolName = root.TryGetProperty("tool_name", out var tn) ? tn.GetString() : null;
            var cwd = root.TryGetProperty("cwd", out var cwdEl) ? cwdEl.GetString() ?? "" : "";
            var now = DateTimeOffset.UtcNow;

            ClaudeDetected = true;

            // Optional rate_limits from statusLine payload
            if (root.TryGetProperty("rate_limits", out var rl) && rl.ValueKind == JsonValueKind.Object)
            {
                bool updatedClaudeQuota = false;
                if (rl.TryGetProperty("five_hour", out var fh) && fh.TryGetProperty("used_percentage", out var fhp) && fhp.ValueKind == JsonValueKind.Number)
                {
                    DateTimeOffset? resets = fh.TryGetProperty("resets_at", out var ra) ? ParseTimestampElement(ra) : null;
                    if (resets == DateTimeOffset.UnixEpoch) resets = null;
                    lock (_stateLock)
                    {
                        double pct5 = Math.Round(Math.Clamp(fhp.GetDouble(), 0, 100), 1);
                        _quotas["claude-5h"] = new QuotaWindowInfo
                        {
                            Provider = "Claude Code",
                            Label = "5h",
                            UsedPercent = pct5,
                            WindowMinutes = 300,
                            ResetsAtUtc = resets,
                            ObservedAtUtc = now,
                            Source = "claude-statusline"
                        };
                        if (pct5 >= 5.0)
                        {
                            var blockReset = resets ?? ComputeRolling5hResetLocked("claude", now);
                            var winStart = blockReset.HasValue ? blockReset.Value - TimeSpan.FromHours(5) : now - TimeSpan.FromHours(5);
                            double winCost = _rollingTurnLedger.Values
                                .Where(x => string.Equals(x.AgentKind, "claude", StringComparison.OrdinalIgnoreCase) && x.Ts >= winStart && x.Ts <= now)
                                .Sum(x => x.CostUsd);
                            if (winCost > 0.05)
                            {
                                double cap = Math.Clamp(winCost / (pct5 / 100.0), 5.0, 2000.0);
                                AddCapSampleLocked("claude-5h", cap);
                            }
                        }
                        updatedClaudeQuota = true;
                    }
                }
                if (rl.TryGetProperty("seven_day", out var sd) && sd.TryGetProperty("used_percentage", out var sdp) && sdp.ValueKind == JsonValueKind.Number)
                {
                    DateTimeOffset? resets = sd.TryGetProperty("resets_at", out var ra) ? ParseTimestampElement(ra) : null;
                    if (resets == DateTimeOffset.UnixEpoch) resets = null;
                    lock (_stateLock)
                    {
                        double pct7 = Math.Round(Math.Clamp(sdp.GetDouble(), 0, 100), 1);
                        _quotas["claude-7d"] = new QuotaWindowInfo
                        {
                            Provider = "Claude Code",
                            Label = "7d",
                            UsedPercent = pct7,
                            WindowMinutes = 10080,
                            ResetsAtUtc = resets,
                            ObservedAtUtc = now,
                            Source = "claude-statusline"
                        };
                        if (resets.HasValue && resets.Value > now.AddDays(-14))
                            _weeklyResetAnchors["claude"] = resets.Value;
                        if (pct7 >= 5.0)
                        {
                            var winStart = resets.HasValue ? resets.Value - TimeSpan.FromDays(7) : now - TimeSpan.FromDays(7);
                            double winCost = _rollingTurnLedger.Values
                                .Where(x => string.Equals(x.AgentKind, "claude", StringComparison.OrdinalIgnoreCase) && x.Ts >= winStart && x.Ts <= now)
                                .Sum(x => x.CostUsd);
                            if (winCost > 0.20)
                            {
                                double cap = Math.Clamp(winCost / (pct7 / 100.0), 20.0, 10000.0);
                                AddCapSampleLocked("claude-7d", cap);
                            }
                        }
                        updatedClaudeQuota = true;
                    }
                }
                if (updatedClaudeQuota)
                {
                    lock (_stateLock) { SaveQuotaCacheLocked(force: true); }
                }
            }

            if (root.TryGetProperty("transcript_path", out var tp) && tp.GetString() is { Length: > 0 } tpStr)
                _dirtyFiles.Enqueue(tpStr);

            if (string.IsNullOrEmpty(sessionId))
                return;

            var key = $"claude-{sessionId}";
            lock (_stateLock)
            {
                bool hasExplicitEvent = !string.IsNullOrEmpty(eventName) || !string.IsNullOrEmpty(toolName);
                if (!hasExplicitEvent)
                    return; // Do not mark idle statusLine polls active without an actual turn/tool event

                if (!_sessions.TryGetValue(key, out var sess))
                {
                    sess = new AgentSessionState
                    {
                        SessionId = key,
                        AgentKind = "claude",
                        DisplayName = "Claude Code",
                        Role = "main",
                        WorkspacePath = cwd,
                        LastActivityUtc = now
                    };
                    _sessions[key] = sess;
                }

                sess.LastActivityUtc = now;
                if (eventName == "Stop")
                    sess.Status = "idle";
                else
                    sess.Status = "active";

                if (!string.IsNullOrEmpty(toolName))
                {
                    if (!sess.ActiveTools.Contains(toolName))
                        sess.ActiveTools.Add(toolName);
                    TrackComponent(toolName, now);
                }

                if (eventName == "SubagentStart")
                {
                    var subId = root.TryGetProperty("agent_id", out var aid) ? aid.GetString() ?? Guid.NewGuid().ToString("N")[..8] : Guid.NewGuid().ToString("N")[..8];
                    var subType = root.TryGetProperty("subagent_name", out var sn) ? sn.GetString() ?? "subagent" : "subagent";
                    var subKey = $"claude-sub-{subId}";
                    _sessions[subKey] = new AgentSessionState
                    {
                        SessionId = subKey,
                        AgentKind = "claude",
                        DisplayName = $"Claude Subagent · {subType}",
                        Role = "subagent",
                        ParentSessionId = key,
                        Status = "active",
                        WorkspacePath = cwd,
                        LastActivityUtc = now
                    };
                }
                else if (eventName == "SubagentStop")
                {
                    var subId = root.TryGetProperty("agent_id", out var aid) ? aid.GetString() : null;
                    if (!string.IsNullOrEmpty(subId) && _sessions.TryGetValue($"claude-sub-{subId}", out var subSess))
                    {
                        subSess.Status = "completed";
                        subSess.LastActivityUtc = now;
                    }
                }
            }
        }
        catch { }
    }

    public void IngestLocalProxyTurn(TurnUsageRecord turn)
    {
        RecordSessionTurn(turn, "main", null, $"{turn.AgentKind.ToUpperInvariant()} · {turn.Model}", "127.0.0.1:17421");
    }

    #endregion

    #region Aggregation & Snapshot Assembly

    private void UpsertClaudeDeduplicatedTurn(TurnUsageRecord turn, string role, string? parentSessionId, string displayName, string workspace)
    {
        bool wasExisting = false;
        lock (_stateLock)
        {
            if (_dedupClaudeTurns.TryGetValue(turn.TurnId, out var existing))
            {
                wasExisting = true;
                long mergedOutput = Math.Max(existing.OutputTokens, turn.OutputTokens);
                long mergedInput = Math.Max(existing.UncachedInputTokens, turn.UncachedInputTokens);
                long mergedCacheRead = Math.Max(existing.CacheReadTokens, turn.CacheReadTokens);
                long mergedWrite5m = Math.Max(existing.CacheWrite5mTokens, turn.CacheWrite5mTokens);
                long mergedWrite1h = Math.Max(existing.CacheWrite1hTokens, turn.CacheWrite1hTokens);

                PricingAndCacheEngine.PopulateNormalizedUsage(
                    turn,
                    rawInput: mergedInput,
                    rawCacheRead: mergedCacheRead,
                    rawCacheWrite5m: mergedWrite5m,
                    rawCacheWrite1h: mergedWrite1h,
                    rawOutput: mergedOutput,
                    rawReasoning: Math.Max(existing.ReasoningTokens, turn.ReasoningTokens),
                    inputIncludesCached: false,
                    cacheTelemetryPresent: true);

                if (string.IsNullOrEmpty(turn.CoTText) && !string.IsNullOrEmpty(existing.CoTText))
                {
                    turn.CoTText = existing.CoTText;
                    turn.CoTVisibility = existing.CoTVisibility;
                    turn.CoTReasonHint = existing.CoTReasonHint;
                }
                turn.ToolCalls = existing.ToolCalls.Union(turn.ToolCalls, StringComparer.Ordinal).ToList();
                if (string.IsNullOrEmpty(turn.ToolSignature))
                    turn.ToolSignature = existing.ToolSignature;
                else if (!string.IsNullOrEmpty(existing.ToolSignature) && !existing.ToolSignature.Contains(turn.ToolSignature, StringComparison.Ordinal))
                    turn.ToolSignature = $"{existing.ToolSignature}|{turn.ToolSignature}";

                _dedupClaudeTurns[turn.TurnId] = turn;
                if (turn.TimestampUtc != DateTimeOffset.UnixEpoch)
                    _rollingTurnLedger[turn.TurnId] = (turn.AgentKind, turn.TimestampUtc, turn.TotalInputTokens + turn.OutputTokens, turn.ActualCostUsd);
                if (_sessionTurns.TryGetValue(turn.SessionId, out var list))
                {
                    int idx = list.FindIndex(t => t.TurnId == turn.TurnId);
                    if (idx >= 0)
                    {
                        var oldTurn = list[idx];
                        list[idx] = turn;
                        if (_accumulators.TryGetValue(turn.SessionId, out var acc))
                            acc.ApplyDelta(oldTurn, turn);
                    }
                }

                // Update or insert CoT entry if newly available
                if (turn.CoTVisibility != CoTVisibility.Unsupported)
                    UpsertCoTRingLocked(turn, displayName);

                RecomputeSessionStats(turn.SessionId);
            }
            else
            {
                _dedupClaudeTurns[turn.TurnId] = turn;
            }
        }

        if (wasExisting)
        {
            _warehouse.RecordTurn(turn, allowUpsert: true);
            return;
        }

        RecordSessionTurn(turn, role, parentSessionId, displayName, workspace);
    }

    private void UpsertGeminiTurn(TurnUsageRecord turn, string displayName, string workspace)
    {
        bool wasExisting = false;
        lock (_stateLock)
        {
            if (_sessionTurns.TryGetValue(turn.SessionId, out var list))
            {
                int idx = list.FindIndex(t => t.TurnId == turn.TurnId);
                if (idx >= 0)
                {
                    wasExisting = true;
                    var oldTurn = list[idx];
                    if (oldTurn.UncachedInputTokens == turn.UncachedInputTokens &&
                        oldTurn.CacheReadTokens == turn.CacheReadTokens &&
                        oldTurn.OutputTokens == turn.OutputTokens &&
                        oldTurn.ReasoningTokens == turn.ReasoningTokens)
                        return;

                    list[idx] = turn;
                    if (turn.TimestampUtc != DateTimeOffset.UnixEpoch)
                        _rollingTurnLedger[turn.TurnId] = (turn.AgentKind, turn.TimestampUtc, turn.TotalInputTokens + turn.OutputTokens, turn.ActualCostUsd);
                    if (_accumulators.TryGetValue(turn.SessionId, out var acc))
                        acc.ApplyDelta(oldTurn, turn);
                    if (turn.CoTVisibility != CoTVisibility.Unsupported)
                        UpsertCoTRingLocked(turn, displayName);
                    RecomputeSessionStats(turn.SessionId);
                }
            }
        }

        if (wasExisting)
        {
            _warehouse.RecordTurn(turn, allowUpsert: true);
            return;
        }

        RecordSessionTurn(turn, "main", null, displayName, workspace);
    }

    private void RecordSessionTurn(TurnUsageRecord turn, string role, string? parentSessionId, string displayName, string workspace)
    {
        bool recorded = false;
        lock (_stateLock)
        {
            if (!_sessions.TryGetValue(turn.SessionId, out var sess))
            {
                var pricing = PricingAndCacheEngine.ResolvePricing(turn.Model, turn.AgentKind);
                sess = new AgentSessionState
                {
                    SessionId = turn.SessionId,
                    AgentKind = turn.AgentKind,
                    DisplayName = displayName,
                    Role = role,
                    ParentSessionId = parentSessionId,
                    Model = turn.Model,
                    WorkspacePath = workspace,
                    ContextWindowLimit = pricing.DefaultContextWindow,
                    CacheTtlSeconds = role == "subagent" ? 300 : 300
                };
                _sessions[turn.SessionId] = sess;
            }

            if (!_accumulators.TryGetValue(turn.SessionId, out var acc))
            {
                acc = new SessionAccumulator();
                _accumulators[turn.SessionId] = acc;
            }

            if (!acc.SeenTurnIds.Add(turn.TurnId))
                return;

            recorded = true;
            if (!_sessionTurns.TryGetValue(turn.SessionId, out var list))
            {
                list = new List<TurnUsageRecord>();
                _sessionTurns[turn.SessionId] = list;
            }

            var prev = list.Count > 0 ? list[^1] : null;
            list.Add(turn);
            if (list.Count > 300) list.RemoveAt(0);
            acc.Add(turn);
            if (turn.TimestampUtc != DateTimeOffset.UnixEpoch)
            {
                _rollingTurnLedger[turn.TurnId] = (turn.AgentKind, turn.TimestampUtc, turn.TotalInputTokens + turn.OutputTokens, turn.ActualCostUsd);
                if (_rollingTurnLedger.Count > 8000)
                {
                    var pruneCut = DateTimeOffset.UtcNow.AddDays(-8);
                    foreach (var k in _rollingTurnLedger.Where(kv => kv.Value.Ts < pruneCut).Select(kv => kv.Key).ToList())
                        _rollingTurnLedger.Remove(k);
                }
            }

            var bust = PricingAndCacheEngine.EvaluateTurnTransition(sess, prev, turn);
            if (bust is not null)
            {
                _cacheBusts.Insert(0, bust);
                if (_cacheBusts.Count > 100) _cacheBusts.RemoveAt(_cacheBusts.Count - 1);
            }

            if (turn.CoTVisibility != CoTVisibility.Unsupported)
                UpsertCoTRingLocked(turn, sess.DisplayName);

            RecomputeSessionStats(turn.SessionId);
        }

        if (recorded)
            _warehouse.RecordTurn(turn, allowUpsert: false);
    }

    private void UpsertCoTRingLocked(TurnUsageRecord turn, string agentName)
    {
        var newEntry = new CoTStreamEntry
        {
            Id = turn.TurnId,
            SessionId = turn.SessionId,
            AgentKind = turn.AgentKind,
            AgentName = agentName,
            Model = turn.Model,
            TimestampUtc = turn.TimestampUtc,
            Visibility = turn.CoTVisibility,
            Text = turn.CoTText ?? "",
            ReasoningTokens = turn.ReasoningTokens,
            DurationSec = turn.ThinkingDurationSec,
            Hint = turn.CoTReasonHint,
            Truncated = turn.CoTText?.Contains("omitted for RAM cap", StringComparison.Ordinal) == true
        };

        int existingIdx = _cotRing.FindIndex(e => e.Id == turn.TurnId);
        if (existingIdx >= 0)
        {
            _totalCoTRamBytes -= Encoding.UTF8.GetByteCount(_cotRing[existingIdx].Text);
            _cotRing[existingIdx] = newEntry;
            _totalCoTRamBytes += Encoding.UTF8.GetByteCount(newEntry.Text);
            return;
        }

        _cotRing.Insert(0, newEntry);
        _totalCoTRamBytes += Encoding.UTF8.GetByteCount(newEntry.Text);

        int sessCount = _cotRing.Count(e => e.SessionId == turn.SessionId);
        if (sessCount > MaxCoTEntriesPerSession)
        {
            int lastIdx = _cotRing.FindLastIndex(e => e.SessionId == turn.SessionId);
            if (lastIdx >= 0)
            {
                _totalCoTRamBytes -= Encoding.UTF8.GetByteCount(_cotRing[lastIdx].Text);
                _cotRing.RemoveAt(lastIdx);
            }
        }
        while (_totalCoTRamBytes > MaxGlobalCoTRamBytes && _cotRing.Count > 0)
        {
            var dropped = _cotRing[^1];
            _totalCoTRamBytes -= Encoding.UTF8.GetByteCount(dropped.Text);
            _cotRing.RemoveAt(_cotRing.Count - 1);
        }
    }

    private void RecomputeSessionStats(string sessionId)
    {
        if (!_sessions.TryGetValue(sessionId, out var sess) || !_sessionTurns.TryGetValue(sessionId, out var turns) || turns.Count == 0)
            return;

        var acc = _accumulators[sessionId];
        var latest = turns[^1];
        sess.Model = latest.Model;
        sess.LastActivityUtc = latest.TimestampUtc;
        sess.TurnCount = acc.TurnCount;
        sess.UncachedInputTokens = acc.UncachedInputTokens;
        sess.CacheReadTokens = acc.CacheReadTokens;
        sess.CacheWrite5mTokens = acc.CacheWrite5mTokens;
        sess.CacheWrite1hTokens = acc.CacheWrite1hTokens;
        sess.TotalInputTokens = acc.TotalInputTokens;
        sess.OutputTokens = acc.OutputTokens;
        sess.ReasoningTokens = acc.ReasoningTokens;
        sess.LatestContextTokens = latest.TotalInputTokens;
        sess.ActualCostUsd = Math.Round(acc.ActualCostUsd, 4);
        sess.NetCacheSavingsUsd = Math.Round(acc.NetCacheSavingsUsd, 4);
        sess.CacheMode = latest.CacheMode;
        sess.WriteCostEstimated = acc.AnyWriteCostEstimated;

        sess.CacheHitRate = acc.EligibleInputTokens > 0
            ? Math.Round(Math.Min(1.0, (double)acc.EligibleCacheReadTokens / acc.EligibleInputTokens), 4)
            : null;

        sess.WarmCacheHitRate = acc.WarmInputTokens > 0
            ? Math.Round(Math.Min(1.0, (double)acc.WarmCacheReadTokens / acc.WarmInputTokens), 4)
            : null;

        sess.LatestCoTVisibility = latest.CoTVisibility;
        sess.LatestCoTPreview = latest.CoTText;
        sess.LatestCoTHint = latest.CoTReasonHint;

        sess.ActiveTools = turns.TakeLast(5).SelectMany(t => t.ToolCalls).Distinct().Take(12).ToList();
        sess.ActiveSkills = sess.ActiveTools.Where(t => t.Contains("Skill", StringComparison.OrdinalIgnoreCase)).ToList();
        sess.ActiveMcps = sess.ActiveTools.Where(t => t.StartsWith("mcp__", StringComparison.Ordinal) || t.Contains("mcp", StringComparison.OrdinalIgnoreCase)).ToList();

        var (family, isDyn) = ContextExtractorService.ResolveFamily(sess.AgentKind, sess.Model);
        sess.Family = family;
        sess.IsDynamicLocalFamily = isDyn;
        sess.AppSurface = ContextExtractorService.ResolveAppSurface(sess.AgentKind);
        var wsName = string.IsNullOrWhiteSpace(sess.WorkspacePath) ? "Global Workspace" : Path.GetFileName(sess.WorkspacePath.TrimEnd('\\', '/'));
        sess.ProjectOrTask = $"{wsName} · Tool: {(sess.ActiveTools.Count > 0 ? sess.ActiveTools[^1] : "standby")}";

        var turnConds = turns.TakeLast(10).SelectMany(t => t.TurnConditions).Distinct().ToList();
        var turnHarns = turns.TakeLast(10).SelectMany(t => t.TurnHarnesses).Distinct().ToList();
        var turnPrompts = turns.TakeLast(10).SelectMany(t => t.TurnPrompts).Distinct().ToList();
        var turnMods = turns.TakeLast(10).SelectMany(t => t.TurnModules).Concat(sess.ActiveMcps).Distinct().ToList();
        sess.ExecutionContext = _contextExtractor.ExtractContext(
            sess.AgentKind,
            sess.WorkspacePath,
            turnConds,
            turnHarns,
            turnPrompts,
            turnMods);

        sess.RecentTurnBars = turns.TakeLast(12).Select(t => new TurnMiniBar
        {
            TimestampUtc = t.TimestampUtc,
            CacheRead = t.CacheReadTokens,
            CacheWrite = t.CacheWrite5mTokens + t.CacheWrite1hTokens,
            Uncached = t.UncachedInputTokens,
            Bust = t.CacheBust
        }).ToList();

        PricingAndCacheEngine.UpdateLoopDetector(sess, turns);
        PricingAndCacheEngine.UpdateTtlState(sess, latest, DateTimeOffset.UtcNow);
    }

    private void TrackComponent(string name, DateTimeOffset ts)
    {
        lock (_stateLock)
        {
            _componentStats.TryGetValue(name, out var cur);
            bool active = (DateTimeOffset.UtcNow - ts).TotalMinutes < 3;
            _componentStats[name] = (cur.Count + 1, ts > cur.LastUsed ? ts : cur.LastUsed, active);
        }
    }

    public (
        List<AgentSessionState> Sessions,
        List<CoTStreamEntry> CoTStream,
        List<CacheBustAlert> CacheBusts,
        List<QuotaWindowInfo> Quotas,
        IReadOnlyDictionary<string, (int Count, DateTimeOffset LastUsed, bool ActiveNow)> ComponentStats,
        IReadOnlyDictionary<string, double> SpendByProvider) GetLiveState(AppSettingsState settings)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_stateLock)
        {
            var sessions = new List<AgentSessionState>();
            foreach (var s in _sessions.Values)
            {
                if (_sessionTurns.TryGetValue(s.SessionId, out var turns) && turns.Count > 0)
                    PricingAndCacheEngine.UpdateTtlState(s, turns[^1], now);

                var ageSec = (now - s.LastActivityUtc).TotalSeconds;
                if (s.LoopSeverity == "critical") { s.Status = "loop_critical"; s.RunState = AgentRunState.Running; }
                else if (s.LoopSeverity == "warn") { s.Status = "loop_warn"; s.RunState = AgentRunState.Running; }
                else if (s.Status != "completed")
                {
                    if (ageSec <= 90) { s.Status = "active"; s.RunState = AgentRunState.Running; }
                    else if (ageSec <= 300) { s.Status = "active"; s.RunState = AgentRunState.Active; }
                    else if (ageSec <= 1800) { s.Status = "idle"; s.RunState = AgentRunState.Idle; }
                    else { s.Status = "stale"; s.RunState = AgentRunState.Standby; }
                }
                else
                {
                    s.RunState = AgentRunState.Standby;
                }
                s.IsCurrentlyActive = s.RunState is AgentRunState.Running or AgentRunState.Active;

                if (string.IsNullOrEmpty(s.Family) || s.Family == "Antigravity" && s.AgentKind != "antigravity" && s.AgentKind != "gemini")
                {
                    var (fam, isDyn) = ContextExtractorService.ResolveFamily(s.AgentKind, s.Model);
                    s.Family = fam;
                    s.IsDynamicLocalFamily = isDyn;
                }
                if (string.IsNullOrEmpty(s.AppSurface))
                    s.AppSurface = ContextExtractorService.ResolveAppSurface(s.AgentKind);
                if (string.IsNullOrEmpty(s.ProjectOrTask))
                    s.ProjectOrTask = string.IsNullOrWhiteSpace(s.WorkspacePath) ? "Workspace Standby" : $"{Path.GetFileName(s.WorkspacePath.TrimEnd('\\', '/'))} · standby";

                var clone = new AgentSessionState
                {
                    SessionId = s.SessionId,
                    AgentKind = s.AgentKind,
                    Family = s.Family,
                    IsDynamicLocalFamily = s.IsDynamicLocalFamily,
                    AppSurface = s.AppSurface,
                    ProjectOrTask = settings.PrivacyMask ? SecretRedactor.Redact(s.ProjectOrTask, settings.RedactSecrets, true) : s.ProjectOrTask,
                    DisplayName = s.DisplayName,
                    Role = s.Role,
                    ParentSessionId = s.ParentSessionId,
                    ParentDisplayName = s.ParentDisplayName,
                    Status = s.Status,
                    RunState = s.RunState,
                    IsCurrentlyActive = s.IsCurrentlyActive,
                    Model = s.Model,
                    WorkspacePath = settings.PrivacyMask ? SecretRedactor.Redact(s.WorkspacePath, settings.RedactSecrets, true) : s.WorkspacePath,
                    LastActivityUtc = s.LastActivityUtc,
                    PrefillAnchorUtc = s.PrefillAnchorUtc,
                    TurnCount = s.TurnCount,
                    TotalInputTokens = s.TotalInputTokens,
                    UncachedInputTokens = s.UncachedInputTokens,
                    CacheReadTokens = s.CacheReadTokens,
                    CacheWrite5mTokens = s.CacheWrite5mTokens,
                    CacheWrite1hTokens = s.CacheWrite1hTokens,
                    OutputTokens = s.OutputTokens,
                    ReasoningTokens = s.ReasoningTokens,
                    LatestContextTokens = s.LatestContextTokens,
                    ContextWindowLimit = s.ContextWindowLimit,
                    CacheHitRate = s.CacheHitRate,
                    WarmCacheHitRate = s.WarmCacheHitRate,
                    CacheMode = s.CacheMode,
                    WriteCostEstimated = s.WriteCostEstimated,
                    ActualCostUsd = s.ActualCostUsd,
                    NetCacheSavingsUsd = s.NetCacheSavingsUsd,
                    CacheTtlSeconds = s.CacheTtlSeconds,
                    TtlRemainingSeconds = s.TtlRemainingSeconds,
                    TtlSeverity = s.TtlSeverity,
                    AtRiskRewriteCostUsd = s.AtRiskRewriteCostUsd,
                    TtlAdvisory = s.TtlAdvisory,
                    ConsecutiveRepeatCount = s.ConsecutiveRepeatCount,
                    RepeatedToolSignature = s.RepeatedToolSignature,
                    LoopSeverity = s.LoopSeverity,
                    ActiveTools = s.ActiveTools.ToList(),
                    ActiveSkills = s.ActiveSkills.ToList(),
                    ActivePlugins = s.ActivePlugins.ToList(),
                    ActiveMcps = s.ActiveMcps.ToList(),
                    ExecutionContext = s.ExecutionContext,
                    RecentTurnBars = s.RecentTurnBars.ToList(),
                    LatestCoTVisibility = s.LatestCoTVisibility,
                    LatestCoTPreview = settings.PrivacyMask ? null : SecretRedactor.Redact(s.LatestCoTPreview, settings.RedactSecrets, settings.PrivacyMask),
                    LatestCoTHint = s.LatestCoTHint
                };
                sessions.Add(clone);
            }

            sessions = sessions
                .OrderByDescending(s => s.LoopSeverity == "critical")
                .ThenByDescending(s => s.Status == "active")
                .ThenByDescending(s => s.AtRiskRewriteCostUsd)
                .ThenByDescending(s => s.LastActivityUtc)
                .Take(30)
                .ToList();

            var cotList = _cotRing.Take(60).Select(c => new CoTStreamEntry
            {
                Id = c.Id,
                SessionId = c.SessionId,
                AgentKind = c.AgentKind,
                AgentName = c.AgentName,
                Model = c.Model,
                TimestampUtc = c.TimestampUtc,
                Visibility = c.Visibility,
                Text = settings.PrivacyMask ? "" : SecretRedactor.Redact(c.Text, settings.RedactSecrets, settings.PrivacyMask),
                ReasoningTokens = c.ReasoningTokens,
                DurationSec = c.DurationSec,
                Hint = c.Hint,
                Truncated = c.Truncated
            }).ToList();

            var spendByProv = sessions
                .GroupBy(s => s.AgentKind)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.ActualCostUsd), StringComparer.OrdinalIgnoreCase);

            return (sessions, cotList, _cacheBusts.Take(25).ToList(), _quotas.Values.ToList(), new Dictionary<string, (int, DateTimeOffset, bool)>(_componentStats), spendByProv);
        }
    }

    public List<AgentQuotaCard> BuildUnifiedAgentQuotas(AppSettingsState settings, IReadOnlyList<AgentSessionState> liveSessions)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff5h = now - TimeSpan.FromHours(5);
        var cutoff7d = now - TimeSpan.FromDays(7);
        var plans = settings.SubscriptionPlans ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var userCaps = settings.EstimatedCapsUsd ?? new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        var tok5hByAgent = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var tok7dByAgent = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var turns5hByAgent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var turns7dByAgent = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var cost5hByAgent = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var cost7dByAgent = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var agentTurns7d = new Dictionary<string, List<(DateTimeOffset Ts, double CostUsd)>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, QuotaWindowInfo> quotaSnapshot;
        Dictionary<string, double> calibratedClaudeCaps = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, DateTimeOffset> weeklyAnchors;
        string? detectedCodexPlan;

        lock (_stateLock)
        {
            quotaSnapshot = new Dictionary<string, QuotaWindowInfo>(_quotas, StringComparer.OrdinalIgnoreCase);
            detectedCodexPlan = _codexDetectedPlanType;
            weeklyAnchors = new Dictionary<string, DateTimeOffset>(_weeklyResetAnchors, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in _claudeCapSamples)
            {
                if (kv.Value.Count >= 1)
                {
                    var sorted = kv.Value.OrderBy(x => x).ToList();
                    calibratedClaudeCaps[kv.Key] = sorted.Count == 1 ? sorted[0] : sorted[sorted.Count / 2];
                }
            }
            foreach (var entry in _rollingTurnLedger.Values)
            {
                if (entry.Ts < cutoff7d || entry.Ts == DateTimeOffset.UnixEpoch)
                    continue;
                if (!agentTurns7d.TryGetValue(entry.AgentKind, out var list))
                {
                    list = new List<(DateTimeOffset, double)>();
                    agentTurns7d[entry.AgentKind] = list;
                }
                list.Add((entry.Ts, entry.CostUsd));
                tok7dByAgent[entry.AgentKind] = tok7dByAgent.GetValueOrDefault(entry.AgentKind) + entry.Tokens;
                turns7dByAgent[entry.AgentKind] = turns7dByAgent.GetValueOrDefault(entry.AgentKind) + 1;
                cost7dByAgent[entry.AgentKind] = cost7dByAgent.GetValueOrDefault(entry.AgentKind) + entry.CostUsd;
                if (entry.Ts >= cutoff5h)
                {
                    tok5hByAgent[entry.AgentKind] = tok5hByAgent.GetValueOrDefault(entry.AgentKind) + entry.Tokens;
                    turns5hByAgent[entry.AgentKind] = turns5hByAgent.GetValueOrDefault(entry.AgentKind) + 1;
                    cost5hByAgent[entry.AgentKind] = cost5hByAgent.GetValueOrDefault(entry.AgentKind) + entry.CostUsd;
                }
            }
        }

        DateTimeOffset? PredictRolling5hReset(string agent)
        {
            if (!agentTurns7d.TryGetValue(agent, out var list) || list.Count == 0)
                return null;
            var recentCutoff = now - TimeSpan.FromHours(10);
            DateTimeOffset? blockEnd = null;
            foreach (var item in list.Where(x => x.Ts >= recentCutoff).OrderBy(x => x.Ts))
            {
                if (!blockEnd.HasValue || item.Ts >= blockEnd.Value)
                    blockEnd = item.Ts + TimeSpan.FromHours(5);
            }
            return blockEnd.HasValue && blockEnd.Value > now ? blockEnd.Value : null;
        }

        DateTimeOffset? Predict7dReset(string agent)
        {
            if (weeklyAnchors.TryGetValue(agent, out var anchor))
            {
                while (anchor <= now) anchor = anchor.AddDays(7);
                return anchor;
            }
            if (agentTurns7d.TryGetValue(agent, out var list) && list.Count > 0)
            {
                var earliest = list.Min(x => x.Ts);
                var reset = earliest + TimeSpan.FromDays(7);
                if (reset > now) return reset;
            }
            return null;
        }

        double WindowCostSince(string agent, DateTimeOffset start)
            => agentTurns7d.TryGetValue(agent, out var list)
                ? list.Where(x => x.Ts >= start && x.Ts <= now).Sum(x => x.CostUsd)
                : 0.0;

        static QuotaWindowDetail MakeWindow(double usedPct, DateTimeOffset? resets, string src, bool isEstimated = false, double? apiEqUsd = null, string? detail = null)
        {
            double safePct = double.IsFinite(usedPct) ? Math.Clamp(usedPct, 0, 100) : 0;
            var rounded = Math.Round(safePct, 1);
            return new QuotaWindowDetail
            {
                State = isEstimated ? "estimated" : "active",
                IsEstimated = isEstimated,
                UsedPercent = rounded,
                RemainingPercent = Math.Round(100.0 - rounded, 1),
                ApiEqUsd = apiEqUsd.HasValue ? Math.Round(apiEqUsd.Value, 2) : null,
                ResetsAtUtc = resets,
                Source = src,
                Detail = detail
            };
        }

        QuotaWindowDetail MakeEstimated(string agent, string windowKey, double capUsd, DateTimeOffset? resets, string srcLabel)
        {
            DateTimeOffset winStart = windowKey.EndsWith("-5h", StringComparison.Ordinal)
                ? (resets.HasValue ? resets.Value - TimeSpan.FromHours(5) : now - TimeSpan.FromHours(5))
                : (resets.HasValue ? resets.Value - TimeSpan.FromDays(7) : now - TimeSpan.FromDays(7));
            double winCost = WindowCostSince(agent, winStart);
            double pct = winCost <= 0 || capUsd <= 0
                ? 0.0
                : Math.Clamp((winCost / capUsd) * 100.0, 1.0, 99.0);
            return MakeWindow(pct, resets, srcLabel, isEstimated: true, apiEqUsd: winCost, detail: $"~${capUsd:F0} cap");
        }

        QuotaWindowDetail FromLiveOrEstimate(string agent, string windowKey, QuotaWindowInfo? q, double capUsd, double? calibratedCap, DateTimeOffset? fallbackReset, string fallbackSrc)
        {
            bool liveValid = q is not null && (!q.ResetsAtUtc.HasValue || q.ResetsAtUtc.Value > now);
            if (liveValid && q is not null)
            {
                double? cal = calibratedCap;
                if (cal is > 0 && q.ObservedAtUtc.HasValue && (now - q.ObservedAtUtc.Value).TotalMinutes >= 10)
                {
                    double deltaCost = WindowCostSince(agent, q.ObservedAtUtc.Value);
                    if (deltaCost > 0.02)
                    {
                        double extrap = Math.Clamp(q.UsedPercent + (deltaCost / cal.Value) * 100.0, 1.0, 99.0);
                        return MakeWindow(extrap, q.ResetsAtUtc, q.Source, isEstimated: true, detail: "calibrated-extrap");
                    }
                }
                return MakeWindow(q.UsedPercent, q.ResetsAtUtc, q.Source, isEstimated: false);
            }

            if (calibratedCap is > 0)
                return MakeEstimated(agent, windowKey, calibratedCap.Value, fallbackReset, "calibrated");
            return MakeEstimated(agent, windowKey, capUsd, fallbackReset, fallbackSrc);
        }

        static QuotaWindowDetail MakeState(string state, string src, string? detail = null) => new()
        {
            State = state,
            IsEstimated = false,
            UsedPercent = null,
            RemainingPercent = null,
            Source = src,
            Detail = detail
        };

        string GetRawPlan(string key)
            => plans.TryGetValue(key, out var p) && !string.IsNullOrWhiteSpace(p) ? p.Trim() : "Auto";

        (string Tier, string Source) ResolveTier(string rawPlan, string? detected)
        {
            if (!string.Equals(rawPlan, "Auto", StringComparison.OrdinalIgnoreCase))
                return (rawPlan, "manual");
            if (!string.IsNullOrWhiteSpace(detected))
                return (detected, "detected");
            return ("", "none");
        }

        bool IsConnectedKind(bool detected, string kind)
            => detected || liveSessions.Any(s => string.Equals(s.AgentKind, kind, StringComparison.OrdinalIgnoreCase));

        bool IsActiveKind(string kind)
            => liveSessions.Any(s => s.IsCurrentlyActive && string.Equals(s.AgentKind, kind, StringComparison.OrdinalIgnoreCase));

        var cards = new List<AgentQuotaCard>();

        // 1. Claude Code (live % via statusLine hook OR self-calibrated / budget-based estimated % + rolling resets)
        {
            var rawPlan = GetRawPlan("claude");
            var (tier, tierSrc) = ResolveTier(rawPlan, null);
            bool connected = IsConnectedKind(ClaudeDetected, "claude");
            long t5 = tok5hByAgent.GetValueOrDefault("claude");
            long t7 = tok7dByAgent.GetValueOrDefault("claude");
            QuotaWindowDetail fh, wk;
            DateTimeOffset? obsAt = null;
            if (!connected)
            {
                fh = MakeState("disconnected", "none");
                wk = MakeState("disconnected", "none");
            }
            else if (string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase))
            {
                fh = MakeState("no_limit", "api-mode", "API PAYG");
                wk = MakeState("no_limit", "api-mode", "API PAYG");
            }
            else
            {
                quotaSnapshot.TryGetValue("claude-5h", out var q5);
                quotaSnapshot.TryGetValue("claude-7d", out var q7);
                if (q5?.ObservedAtUtc is { } o5 && o5 > DateTimeOffset.MinValue) obsAt = o5;
                else if (q7?.ObservedAtUtc is { } o7 && o7 > DateTimeOffset.MinValue) obsAt = o7;

                var (def5, def7) = GetDefaultPlanBudgets("claude", rawPlan);
                double cap5 = userCaps.TryGetValue("claude-5h", out var uc5) && uc5 > 0 ? uc5 : def5;
                double cap7 = userCaps.TryGetValue("claude-7d", out var uc7) && uc7 > 0 ? uc7 : def7;

                fh = FromLiveOrEstimate(
                    "claude", "claude-5h", q5, cap5,
                    calibratedClaudeCaps.TryGetValue("claude-5h", out var c5) ? c5 : null,
                    PredictRolling5hReset("claude"), "claude-jsonl");
                wk = FromLiveOrEstimate(
                    "claude", "claude-7d", q7, cap7,
                    calibratedClaudeCaps.TryGetValue("claude-7d", out var c7) ? c7 : null,
                    Predict7dReset("claude"), "claude-jsonl");
            }

            cards.Add(new AgentQuotaCard
            {
                AgentId = "claude",
                DisplayName = "Claude Code",
                PlanTier = tier,
                TierSource = tierSrc,
                IsConnected = connected,
                IsActiveNow = IsActiveKind("claude"),
                Local5hTokens = t5,
                Local7dTokens = t7,
                Local5hTurns = turns5hByAgent.GetValueOrDefault("claude"),
                Local7dTurns = turns7dByAgent.GetValueOrDefault("claude"),
                Local7dApiEqUsd = Math.Round(cost7dByAgent.GetValueOrDefault("claude"), 3),
                SupportsOneClickHook = connected && !string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase),
                HookConfigured = ClaudeHookInstaller.IsInstalled(_userHome, verifyTargetExists: true),
                QuotaObservedAtUtc = obsAt,
                FiveHour = fh,
                Weekly = wk
            });
        }

        // 2. Codex (strict latest timestamp, WindowMinutes-based 5h vs 7d, uniform estimated fallback if absent)
        {
            var rawPlan = GetRawPlan("codex");
            var (tier, tierSrc) = ResolveTier(rawPlan, detectedCodexPlan);
            bool connected = IsConnectedKind(CodexDetected, "codex");
            long t5 = tok5hByAgent.GetValueOrDefault("codex");
            long t7 = tok7dByAgent.GetValueOrDefault("codex");
            QuotaWindowDetail fh, wk;
            DateTimeOffset? obsAt = null;
            if (!connected)
            {
                fh = MakeState("disconnected", "none");
                wk = MakeState("disconnected", "none");
            }
            else if (string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase))
            {
                fh = MakeState("no_limit", "api-mode", "API PAYG");
                wk = MakeState("no_limit", "api-mode", "API PAYG");
            }
            else
            {
                var codexWins = quotaSnapshot
                    .Where(kv => kv.Key.StartsWith("codex-", StringComparison.OrdinalIgnoreCase))
                    .Select(kv => kv.Value)
                    .ToList();

                var (def5, def7) = GetDefaultPlanBudgets("codex", tier);
                double cap5 = userCaps.TryGetValue("codex-5h", out var uc5) && uc5 > 0 ? uc5 : def5;
                double cap7 = userCaps.TryGetValue("codex-7d", out var uc7) && uc7 > 0 ? uc7 : def7;

                if (codexWins.Count > 0)
                {
                    var q5 = codexWins.FirstOrDefault(q => q.WindowMinutes is > 0 and <= 600);
                    var q7 = codexWins.FirstOrDefault(q => q.WindowMinutes > 600);
                    obsAt = (q7 ?? q5)?.ObservedAtUtc is { Year: > 2000 } dt ? dt : null;
                    bool isProWeeklyOnly = tier.StartsWith("Pro ", StringComparison.OrdinalIgnoreCase) && q5 is null && q7 is not null;

                    fh = q5 is not null
                        ? FromLiveOrEstimate("codex", "codex-5h", q5, cap5, null, PredictRolling5hReset("codex"), "codex-jsonl")
                        : MakeState(isProWeeklyOnly ? "no_limit" : "not_reported", "codex-jsonl");

                    wk = q7 is not null
                        ? FromLiveOrEstimate("codex", "codex-7d", q7, cap7, null, Predict7dReset("codex"), "codex-jsonl")
                        : MakeState("not_reported", "codex-jsonl");
                }
                else
                {
                    fh = MakeEstimated("codex", "codex-5h", cap5, PredictRolling5hReset("codex"), "codex-jsonl");
                    wk = MakeEstimated("codex", "codex-7d", cap7, Predict7dReset("codex"), "codex-jsonl");
                }
            }

            cards.Add(new AgentQuotaCard
            {
                AgentId = "codex",
                DisplayName = "Codex",
                PlanTier = tier,
                TierSource = tierSrc,
                IsConnected = connected,
                IsActiveNow = IsActiveKind("codex"),
                Local5hTokens = t5,
                Local7dTokens = t7,
                Local5hTurns = turns5hByAgent.GetValueOrDefault("codex"),
                Local7dTurns = turns7dByAgent.GetValueOrDefault("codex"),
                Local7dApiEqUsd = Math.Round(cost7dByAgent.GetValueOrDefault("codex"), 3),
                QuotaObservedAtUtc = obsAt,
                FiveHour = fh,
                Weekly = wk
            });
        }

        // 3. Antigravity (estimated % from local API-eq cost + rolling predicted resets + collapsible Gemini CLI drawer)
        {
            var rawPlan = GetRawPlan("antigravity");
            var (tier, tierSrc) = ResolveTier(rawPlan, null);
            bool connected = IsConnectedKind(AntigravityDetected, "antigravity");
            QuotaWindowDetail fh, wk;
            if (!connected)
            {
                fh = MakeState("disconnected", "none");
                wk = MakeState("disconnected", "none");
            }
            else if (string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase))
            {
                fh = MakeState("no_limit", "api-mode", "API PAYG");
                wk = MakeState("no_limit", "api-mode", "API PAYG");
            }
            else
            {
                var (def5, def7) = GetDefaultPlanBudgets("antigravity", rawPlan);
                double cap5 = userCaps.TryGetValue("antigravity-5h", out var uc5) && uc5 > 0 ? uc5 : def5;
                double cap7 = userCaps.TryGetValue("antigravity-7d", out var uc7) && uc7 > 0 ? uc7 : def7;
                fh = MakeEstimated("antigravity", "antigravity-5h", cap5, PredictRolling5hReset("antigravity"), "local-logs");
                wk = MakeEstimated("antigravity", "antigravity-7d", cap7, Predict7dReset("antigravity"), "local-logs");
            }

            cards.Add(new AgentQuotaCard
            {
                AgentId = "antigravity",
                DisplayName = "Antigravity",
                PlanTier = tier,
                TierSource = tierSrc,
                IsConnected = connected,
                IsActiveNow = IsActiveKind("antigravity"),
                Local5hTokens = tok5hByAgent.GetValueOrDefault("antigravity"),
                Local7dTokens = tok7dByAgent.GetValueOrDefault("antigravity"),
                Local5hTurns = turns5hByAgent.GetValueOrDefault("antigravity"),
                Local7dTurns = turns7dByAgent.GetValueOrDefault("antigravity"),
                Local7dApiEqUsd = Math.Round(cost7dByAgent.GetValueOrDefault("antigravity"), 3),
                FiveHour = fh,
                Weekly = wk
            });
        }

        // 4. Grok (xAI 4th Frontier Parallel Card: estimated % + rolling predicted resets when connected)
        {
            var rawPlan = GetRawPlan("grok");
            var (tier, tierSrc) = ResolveTier(rawPlan, null);
            bool connected = IsConnectedKind(GrokDetected, "grok");
            QuotaWindowDetail fh, wk;
            if (!connected)
            {
                fh = MakeState("disconnected", "none");
                wk = MakeState("disconnected", "none");
            }
            else if (string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase))
            {
                fh = MakeState("no_limit", "api-mode", "API PAYG");
                wk = MakeState("no_limit", "api-mode", "API PAYG");
            }
            else
            {
                var (def5, def7) = GetDefaultPlanBudgets("grok", rawPlan);
                double cap5 = userCaps.TryGetValue("grok-5h", out var uc5) && uc5 > 0 ? uc5 : def5;
                double cap7 = userCaps.TryGetValue("grok-7d", out var uc7) && uc7 > 0 ? uc7 : def7;
                fh = MakeEstimated("grok", "grok-5h", cap5, PredictRolling5hReset("grok"), "local-logs");
                wk = MakeEstimated("grok", "grok-7d", cap7, Predict7dReset("grok"), "local-logs");
            }

            cards.Add(new AgentQuotaCard
            {
                AgentId = "grok",
                DisplayName = "Grok",
                PlanTier = tier,
                TierSource = tierSrc,
                IsConnected = connected,
                IsActiveNow = IsActiveKind("grok"),
                Local5hTokens = tok5hByAgent.GetValueOrDefault("grok"),
                Local7dTokens = tok7dByAgent.GetValueOrDefault("grok"),
                Local5hTurns = turns5hByAgent.GetValueOrDefault("grok"),
                Local7dTurns = turns7dByAgent.GetValueOrDefault("grok"),
                Local7dApiEqUsd = Math.Round(cost7dByAgent.GetValueOrDefault("grok"), 3),
                FiveHour = fh,
                Weekly = wk
            });
        }

        return cards;
    }

    public AgentQuotaCard BuildGeminiSubQuota(AppSettingsState settings, IReadOnlyList<AgentSessionState> liveSessions)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff5h = now - TimeSpan.FromHours(5);
        var cutoff7d = now - TimeSpan.FromDays(7);
        var plans = settings.SubscriptionPlans ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rawPlan = plans.TryGetValue("gemini", out var p) && !string.IsNullOrWhiteSpace(p) ? p.Trim() : "Auto";
        var tier = string.Equals(rawPlan, "Auto", StringComparison.OrdinalIgnoreCase) ? "" : rawPlan;
        var tierSrc = string.IsNullOrEmpty(tier) ? "none" : "manual";

        long t5 = 0, t7 = 0;
        int n5 = 0, n7 = 0;
        double c5 = 0, c7 = 0;
        DateTimeOffset? min7 = null, block5End = null;
        var fiveHours = new List<DateTimeOffset>();
        lock (_stateLock)
        {
            foreach (var entry in _rollingTurnLedger.Values)
            {
                if (!string.Equals(entry.AgentKind, "gemini", StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.Ts < cutoff7d || entry.Ts == DateTimeOffset.UnixEpoch) continue;
                t7 += entry.Tokens; n7++; c7 += entry.CostUsd;
                if (!min7.HasValue || entry.Ts < min7.Value) min7 = entry.Ts;
                if (entry.Ts >= cutoff5h) { t5 += entry.Tokens; n5++; c5 += entry.CostUsd; }
                if (entry.Ts >= now - TimeSpan.FromHours(10)) fiveHours.Add(entry.Ts);
            }
        }
        foreach (var ts in fiveHours.OrderBy(x => x))
        {
            if (!block5End.HasValue || ts >= block5End.Value) block5End = ts + TimeSpan.FromHours(5);
        }
        DateTimeOffset? res5 = block5End.HasValue && block5End.Value > now ? block5End : null;
        DateTimeOffset? res7 = min7.HasValue ? min7.Value.AddDays(7) : null;

        bool connected = GeminiCliDetected || liveSessions.Any(s => string.Equals(s.AgentKind, "gemini", StringComparison.OrdinalIgnoreCase));
        bool active = liveSessions.Any(s => s.IsCurrentlyActive && string.Equals(s.AgentKind, "gemini", StringComparison.OrdinalIgnoreCase));
        var (def5, def7) = GetDefaultPlanBudgets("gemini", rawPlan);
        QuotaWindowDetail MakeGemEst(double cost, double cap, DateTimeOffset? res)
        {
            double pct = cost <= 0 || cap <= 0 ? 0.0 : Math.Clamp((cost / cap) * 100.0, 1.0, 99.0);
            var r = Math.Round(pct, 1);
            return new QuotaWindowDetail { State = "estimated", IsEstimated = true, UsedPercent = r, RemainingPercent = Math.Round(100.0 - r, 1), ApiEqUsd = Math.Round(cost, 2), ResetsAtUtc = res, Source = "local-logs", Detail = $"~${cap:F0} cap" };
        }
        QuotaWindowDetail MakeSt(string st, string src) => new() { State = st, Source = src };

        var fh = !connected ? MakeSt("disconnected", "none") : string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase) ? MakeSt("no_limit", "api-mode") : MakeGemEst(c5, def5, res5);
        var wk = !connected ? MakeSt("disconnected", "none") : string.Equals(rawPlan, "API", StringComparison.OrdinalIgnoreCase) ? MakeSt("no_limit", "api-mode") : MakeGemEst(c7, def7, res7);

        return new AgentQuotaCard
        {
            AgentId = "gemini",
            DisplayName = "Gemini CLI",
            PlanTier = tier,
            TierSource = tierSrc,
            IsConnected = connected,
            IsActiveNow = active,
            Local5hTokens = t5,
            Local7dTokens = t7,
            Local5hTurns = n5,
            Local7dTurns = n7,
            Local7dApiEqUsd = Math.Round(c7, 3),
            FiveHour = fh,
            Weekly = wk
        };
    }

    private void PollOfflineClaudeStatusLineFile()
    {
        if (string.IsNullOrWhiteSpace(_claudeStatusLinePath) || !File.Exists(_claudeStatusLinePath))
            return;
        try
        {
            var mtime = File.GetLastWriteTimeUtc(_claudeStatusLinePath);
            if (mtime <= _lastClaudeStatusLineWriteUtc)
                return;
            var rawJson = File.ReadAllText(_claudeStatusLinePath, Encoding.UTF8);
            _lastClaudeStatusLineWriteUtc = mtime;
            if (!string.IsNullOrWhiteSpace(rawJson))
                IngestClaudeHookJson(rawJson);
        }
        catch { }
    }

    private static (double Cap5hUsd, double Cap7dUsd) GetDefaultPlanBudgets(string agent, string rawPlan)
    {
        var p = (rawPlan ?? "").ToLowerInvariant();
        return agent switch
        {
            "claude" => p.Contains("20x") ? (350.0, 2400.0) : (p.Contains("max") || p.Contains("5x")) ? (100.0, 700.0) : (22.0, 160.0),
            "codex" => p.Contains("200") || p.Contains("500") ? (120.0, 900.0) : p.Contains("plus") ? (30.0, 210.0) : (60.0, 420.0),
            "antigravity" => p.Contains("ultra") ? (250.0, 1800.0) : (80.0, 560.0),
            "grok" => p.Contains("heavy") ? (150.0, 1050.0) : (50.0, 350.0),
            _ => (60.0, 420.0)
        };
    }

    private void AddCapSampleLocked(string key, double cap)
    {
        if (!_claudeCapSamples.TryGetValue(key, out var list))
        {
            list = new List<double>();
            _claudeCapSamples[key] = list;
        }
        list.Add(cap);
        if (list.Count > 20) list.RemoveAt(0);
    }

    private DateTimeOffset? ComputeRolling5hResetLocked(string agent, DateTimeOffset now)
    {
        var recentCutoff = now - TimeSpan.FromHours(10);
        DateTimeOffset? blockEnd = null;
        foreach (var entry in _rollingTurnLedger.Values
            .Where(x => string.Equals(x.AgentKind, agent, StringComparison.OrdinalIgnoreCase) && x.Ts >= recentCutoff)
            .OrderBy(x => x.Ts))
        {
            if (!blockEnd.HasValue || entry.Ts >= blockEnd.Value)
                blockEnd = entry.Ts + TimeSpan.FromHours(5);
        }
        return blockEnd.HasValue && blockEnd.Value > now ? blockEnd : null;
    }

    private sealed class QuotaCacheDto
    {
        public Dictionary<string, QuotaWindowInfo> Quotas { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<double>> ClaudeCapSamples { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, DateTimeOffset> WeeklyResetAnchors { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public string? CodexDetectedPlan { get; set; }
        public DateTimeOffset CodexLatestTs { get; set; }
    }

    private void LoadQuotaCache()
    {
        if (string.IsNullOrWhiteSpace(_quotaCachePath) || !File.Exists(_quotaCachePath))
            return;
        try
        {
            var json = File.ReadAllText(_quotaCachePath, Encoding.UTF8);
            var dto = JsonSerializer.Deserialize<QuotaCacheDto>(json);
            if (dto is null) return;
            lock (_stateLock)
            {
                if (dto.Quotas is not null)
                {
                    foreach (var kv in dto.Quotas)
                        _quotas[kv.Key] = kv.Value;
                }
                if (dto.ClaudeCapSamples is not null)
                {
                    foreach (var kv in dto.ClaudeCapSamples)
                        _claudeCapSamples[kv.Key] = kv.Value.TakeLast(20).ToList();
                }
                if (dto.WeeklyResetAnchors is not null)
                {
                    foreach (var kv in dto.WeeklyResetAnchors)
                        _weeklyResetAnchors[kv.Key] = kv.Value;
                }
                if (!string.IsNullOrEmpty(dto.CodexDetectedPlan))
                    _codexDetectedPlanType = dto.CodexDetectedPlan;
                if (dto.CodexLatestTs > _codexLatestRateLimitTs)
                    _codexLatestRateLimitTs = dto.CodexLatestTs;
            }
        }
        catch { }
    }

    private void SaveQuotaCacheLocked(bool force)
    {
        if (string.IsNullOrWhiteSpace(_quotaCachePath)) return;
        var now = DateTimeOffset.UtcNow;
        if (!force && (now - _lastQuotaCacheWriteUtc).TotalSeconds < 5) return;
        _lastQuotaCacheWriteUtc = now;

        try
        {
            var dto = new QuotaCacheDto
            {
                Quotas = new Dictionary<string, QuotaWindowInfo>(_quotas, StringComparer.OrdinalIgnoreCase),
                ClaudeCapSamples = _claudeCapSamples.ToDictionary(kv => kv.Key, kv => kv.Value.ToList(), StringComparer.OrdinalIgnoreCase),
                WeeklyResetAnchors = new Dictionary<string, DateTimeOffset>(_weeklyResetAnchors, StringComparer.OrdinalIgnoreCase),
                CodexDetectedPlan = _codexDetectedPlanType,
                CodexLatestTs = _codexLatestRateLimitTs
            };
            var tmp = _quotaCachePath + $".{Guid.NewGuid():N}.tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(dto), Encoding.UTF8);
            File.Move(tmp, _quotaCachePath, overwrite: true);
        }
        catch { }
    }

    public List<RecentWorkspaceActivity> BuildRecentWorkspaces(IReadOnlyList<AgentSessionState> sessions, AppSettingsState settings)
    {
        var list = new List<RecentWorkspaceActivity>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var s in sessions.OrderByDescending(x => x.LastActivityUtc))
        {
            var raw = (s.WorkspacePath ?? "").Trim();
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                continue;
            if (raw is "Ollama" or "LM Studio" or "llama.cpp" or "vLLM")
                continue;

            // Always strip Windows/Linux home profile prefix before extracting folder leaf
            var stripped = raw;
            if (!string.IsNullOrEmpty(_userHome) && stripped.StartsWith(_userHome, StringComparison.OrdinalIgnoreCase))
                stripped = "~" + stripped[_userHome.Length..];
            stripped = System.Text.RegularExpressions.Regex.Replace(stripped, @"^(/home/|/Users/)[^/]+", "~");

            var cleanPath = settings.PrivacyMask ? SecretRedactor.Redact(stripped, true, true) : stripped;
            var parts = cleanPath.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;

            var leaf = parts[^1];
            var folderDisplay = parts.Length >= 2 ? $"{parts[^2]}/{leaf}" : leaf;
            if (!seen.Add(folderDisplay)) continue;

            list.Add(new RecentWorkspaceActivity
            {
                ProjectName = leaf,
                RoomOrFolder = folderDisplay,
                AgentName = s.DisplayName,
                Family = s.Family,
                AppSurface = s.AppSurface,
                LastTouchedUtc = s.LastActivityUtc
            });

            if (list.Count >= 8) break;
        }

        return list;
    }

    #endregion

    private static DateTimeOffset ParseTimestamp(JsonElement root, string prop)
        => root.TryGetProperty(prop, out var el) ? ParseTimestampElement(el) : DateTimeOffset.UnixEpoch;

    private static DateTimeOffset ParseTimestampElement(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(el.GetString(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var dt))
            return dt.ToUniversalTime();
        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var unix))
        {
            try
            {
                return unix > 100_000_000_000L
                    ? DateTimeOffset.FromUnixTimeMilliseconds(unix)
                    : DateTimeOffset.FromUnixTimeSeconds(unix);
            }
            catch { }
        }
        return DateTimeOffset.UnixEpoch;
    }

    private static JsonDocument? ParseSkippingHeavyBlobs(ReadOnlySpan<byte> utf8Line)
    {
        try
        {
            // Match the 4 MB TailSingleFile read cap so multimodal/base64 lines aren't dropped
            if (utf8Line.Length > 4 * 1024 * 1024)
                return null;
            return JsonDocument.Parse(utf8Line.ToArray());
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        lock (_stateLock) { SaveQuotaCacheLocked(force: true); }
        foreach (var w in _watchers)
        {
            try { w.Dispose(); } catch { }
        }
        _watchers.Clear();
        _warehouse.Flush();
    }

    private sealed class TailCursor
    {
        public long ByteOffset { get; set; }
    }

    private sealed class SessionAccumulator
    {
        public HashSet<string> SeenTurnIds { get; } = new(StringComparer.Ordinal);
        public int TurnCount { get; private set; }
        public long UncachedInputTokens { get; private set; }
        public long CacheReadTokens { get; private set; }
        public long CacheWrite5mTokens { get; private set; }
        public long CacheWrite1hTokens { get; private set; }
        public long TotalInputTokens => UncachedInputTokens + CacheReadTokens + CacheWrite5mTokens + CacheWrite1hTokens;
        public long OutputTokens { get; private set; }
        public long ReasoningTokens { get; private set; }
        public double ActualCostUsd { get; private set; }
        public double NetCacheSavingsUsd { get; private set; }
        public long EligibleInputTokens { get; private set; }
        public long EligibleCacheReadTokens { get; private set; }
        public long WarmInputTokens { get; private set; }
        public long WarmCacheReadTokens { get; private set; }
        public bool AnyWriteCostEstimated { get; private set; }

        public void Add(TurnUsageRecord t)
        {
            TurnCount++;
            UncachedInputTokens += t.UncachedInputTokens;
            CacheReadTokens += t.CacheReadTokens;
            CacheWrite5mTokens += t.CacheWrite5mTokens;
            CacheWrite1hTokens += t.CacheWrite1hTokens;
            OutputTokens += t.OutputTokens;
            ReasoningTokens += t.ReasoningTokens;
            ActualCostUsd += t.ActualCostUsd;
            NetCacheSavingsUsd += t.NetCacheSavingsUsd;
            AnyWriteCostEstimated |= t.WriteCostEstimated;
            if (t.CacheMode != CacheAccountingMode.TelemetryAbsent)
            {
                EligibleInputTokens += t.TotalInputTokens;
                EligibleCacheReadTokens += t.CacheReadTokens;
                if (TurnCount > 1)
                {
                    WarmInputTokens += t.TotalInputTokens;
                    WarmCacheReadTokens += t.CacheReadTokens;
                }
            }
        }

        public void ApplyDelta(TurnUsageRecord oldT, TurnUsageRecord newT)
        {
            UncachedInputTokens += newT.UncachedInputTokens - oldT.UncachedInputTokens;
            CacheReadTokens += newT.CacheReadTokens - oldT.CacheReadTokens;
            CacheWrite5mTokens += newT.CacheWrite5mTokens - oldT.CacheWrite5mTokens;
            CacheWrite1hTokens += newT.CacheWrite1hTokens - oldT.CacheWrite1hTokens;
            OutputTokens += newT.OutputTokens - oldT.OutputTokens;
            ReasoningTokens += newT.ReasoningTokens - oldT.ReasoningTokens;
            ActualCostUsd += newT.ActualCostUsd - oldT.ActualCostUsd;
            NetCacheSavingsUsd += newT.NetCacheSavingsUsd - oldT.NetCacheSavingsUsd;
            if (newT.CacheMode != CacheAccountingMode.TelemetryAbsent)
            {
                EligibleInputTokens += newT.TotalInputTokens - oldT.TotalInputTokens;
                EligibleCacheReadTokens += newT.CacheReadTokens - oldT.CacheReadTokens;
            }
        }
    }
}
