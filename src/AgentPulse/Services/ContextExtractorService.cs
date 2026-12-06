using System.Text.Json;
using System.Text.RegularExpressions;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Resolves top-level agent family (Antigravity, Claude, Codex, Gemma, Qwen, or dynamic local LLM)
/// and extracts real Conditions, Harnesses, Prompts, and Modules per agent &amp; workspace.
/// </summary>
public sealed class ContextExtractorService
{
    private readonly string _userHome;
    private readonly object _cacheLock = new();
    private readonly Dictionary<string, (DateTimeOffset CachedAt, AgentExecutionContext Ctx)> _workspaceCache = new(StringComparer.OrdinalIgnoreCase);

    public ContextExtractorService(string? userHome = null)
    {
        _userHome = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    }

    public static (string Family, bool IsDynamicLocal) ResolveFamily(string? agentKind, string? model)
    {
        var kind = (agentKind ?? "").ToLowerInvariant();
        var m = (model ?? "").ToLowerInvariant();
        bool isLocalRuntime = kind is "ollama" or "lmstudio" or "llamacpp" or "vllm";

        // Explicit local-model families first
        if (m.Contains("gemma", StringComparison.Ordinal)) return ("Gemma", isLocalRuntime);
        if (m.Contains("qwen", StringComparison.Ordinal)) return ("Qwen", isLocalRuntime);

        if (kind is "antigravity" or "gemini") return ("Antigravity", false);
        if (kind == "claude" || m.Contains("claude", StringComparison.Ordinal)) return ("Claude", false);
        if (kind == "grok" || m.Contains("grok", StringComparison.Ordinal)) return ("Grok", false);
        // Never misclassify local gpt-oss:* models as Codex!
        if (kind == "codex" || m.Contains("codex", StringComparison.Ordinal) ||
            (!isLocalRuntime && m.StartsWith("gpt-", StringComparison.Ordinal) && !m.StartsWith("gpt-oss", StringComparison.Ordinal)))
            return ("Codex", false);

        // Dynamic local LLM family extraction only for actual local inference runtimes
        if (isLocalRuntime && !string.IsNullOrWhiteSpace(model))
        {
            if (m.Contains("deepseek", StringComparison.Ordinal)) return ("DeepSeek", true);
            if (m.Contains("llama", StringComparison.Ordinal)) return ("Llama", true);
            if (m.Contains("mistral", StringComparison.Ordinal)) return ("Mistral", true);
            if (Regex.IsMatch(m, @"(?:^|[/\-_])phi(?:\d|[-:]|$)")) return ("Phi", true);
            if (m.Contains("gpt-oss", StringComparison.Ordinal)) return ("GPT-OSS", true);

            var repoStripped = model.Trim().Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? model;
            var tagStripped = repoStripped.Split(':', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? repoStripped;
            var basePart = tagStripped.Split('-').FirstOrDefault()?.Trim();
            if (!string.IsNullOrWhiteSpace(basePart))
            {
                var titled = char.ToUpperInvariant(basePart[0]) + (basePart.Length > 1 ? basePart[1..] : "");
                return (titled, true);
            }
        }

        return ("LocalLLM", true);
    }

    public static string ResolveAppSurface(string? agentKind) => (agentKind ?? "").ToLowerInvariant() switch
    {
        "antigravity" => "Antigravity",
        "gemini" => "Gemini",
        "claude" => "Claude Code",
        "codex" => "Codex",
        "grok" => "Grok",
        "cursor" => "Cursor",
        "windsurf" => "Windsurf",
        "vscode" or "code" => "VS Code",
        "aider" => "Aider",
        "opencode" => "OpenCode",
        "ollama" => "Ollama",
        "lmstudio" => "LM Studio",
        "llamacpp" => "llama.cpp",
        "vllm" => "vLLM",
        "anythingllm" => "AnythingLLM",
        "cherrystudio" => "Cherry Studio",
        _ => "Custom Runtime"
    };

    public AgentExecutionContext ExtractContext(
        string agentKind,
        string? workspacePath,
        IEnumerable<string>? sessionConditions = null,
        IEnumerable<string>? sessionHarnesses = null,
        IEnumerable<string>? sessionPrompts = null,
        IEnumerable<string>? sessionModules = null)
    {
        var baseCtx = GetOrScanBaseContext(agentKind, workspacePath);
        var merged = new AgentExecutionContext
        {
            Conditions = new List<string>(baseCtx.Conditions),
            Harnesses = new List<string>(baseCtx.Harnesses),
            Prompts = new List<string>(baseCtx.Prompts),
            Modules = new List<string>(baseCtx.Modules)
        };

        void MergeInto(List<string> target, IEnumerable<string>? extras)
        {
            if (extras is null) return;
            foreach (var item in extras)
            {
                if (!string.IsNullOrWhiteSpace(item) && !target.Contains(item, StringComparer.OrdinalIgnoreCase))
                    target.Add(item);
            }
        }

        MergeInto(merged.Conditions, sessionConditions);
        MergeInto(merged.Harnesses, sessionHarnesses);
        MergeInto(merged.Prompts, sessionPrompts);
        MergeInto(merged.Modules, sessionModules);

        return merged;
    }

    private AgentExecutionContext GetOrScanBaseContext(string agentKind, string? workspacePath)
    {
        var ws = string.IsNullOrWhiteSpace(workspacePath) ? "" : workspacePath.Trim();
        var cacheKey = $"{agentKind}|{ws}";

        lock (_cacheLock)
        {
            if (_workspaceCache.TryGetValue(cacheKey, out var cached) &&
                (DateTimeOffset.UtcNow - cached.CachedAt).TotalSeconds < 30)
            {
                return cached.Ctx;
            }
        }

        var ctx = ScanDiskContext(agentKind, ws);
        lock (_cacheLock)
        {
            _workspaceCache[cacheKey] = (DateTimeOffset.UtcNow, ctx);
        }
        return ctx;
    }

    private AgentExecutionContext ScanDiskContext(string agentKind, string workspacePath)
    {
        var ctx = new AgentExecutionContext();
        var kind = (agentKind ?? "").ToLowerInvariant();

        if (kind == "claude")
        {
            var settingsPath = Path.Combine(_userHome, ".claude", "settings.json");
            if (File.Exists(settingsPath))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(settingsPath));
                    if (doc.RootElement.TryGetProperty("hooks", out var h) && h.ValueKind == JsonValueKind.Object && h.EnumerateObject().Any())
                        ctx.Harnesses.Add("Claude HTTP/Cmd Hooks");
                    if (doc.RootElement.TryGetProperty("permissions", out var perms) && perms.ValueKind == JsonValueKind.Object)
                    {
                        if (perms.TryGetProperty("defaultMode", out var dm) && dm.ValueKind == JsonValueKind.String && dm.GetString() is { Length: > 0 } dmStr)
                            ctx.Conditions.Add($"permission:{dmStr}");
                    }
                    if (doc.RootElement.TryGetProperty("env", out var env) && env.ValueKind == JsonValueKind.Object)
                    {
                        if (env.TryGetProperty("CLAUDE_CODE_ENABLE_TELEMETRY", out var ot) && ot.ToString() == "1")
                            ctx.Harnesses.Add("Claude OTel");
                    }
                }
                catch { }
            }
            if (File.Exists(Path.Combine(_userHome, ".claude", "CLAUDE.md")))
                ctx.Prompts.Add("~/.claude/CLAUDE.md");
        }
        else if (kind == "codex")
        {
            var cfgPath = Path.Combine(_userHome, ".codex", "config.toml");
            if (File.Exists(cfgPath))
            {
                try
                {
                    var text = File.ReadAllText(cfgPath);
                    var activeLines = string.Join("\n", text.Split('\n').Where(l => !l.TrimStart().StartsWith('#')));
                    if (Regex.IsMatch(activeLines, @"^\s*\[otel\]", RegexOptions.Multiline))
                        ctx.Harnesses.Add("Codex OTel");
                    var mSandbox = Regex.Match(activeLines, @"^\s*sandbox_mode\s*=\s*""([^""]+)""", RegexOptions.Multiline);
                    if (mSandbox.Success) ctx.Conditions.Add($"sandbox:{mSandbox.Groups[1].Value}");
                    var mApproval = Regex.Match(activeLines, @"^\s*approval_policy\s*=\s*""([^""]+)""", RegexOptions.Multiline);
                    if (mApproval.Success) ctx.Conditions.Add($"approval:{mApproval.Groups[1].Value}");
                    var mEffort = Regex.Match(activeLines, @"^\s*model_reasoning_effort\s*=\s*""([^""]+)""", RegexOptions.Multiline);
                    if (mEffort.Success) ctx.Conditions.Add($"reasoning:{mEffort.Groups[1].Value}");
                }
                catch { }
            }
            if (File.Exists(Path.Combine(_userHome, ".codex", "AGENTS.md")))
                ctx.Prompts.Add("~/.codex/AGENTS.md");
        }
        else if (kind is "antigravity" or "gemini")
        {
            ctx.Harnesses.Add("Antigravity Workspace");
            var mcpCfg = Path.Combine(_userHome, ".gemini", "config", "mcp_config.json");
            if (File.Exists(mcpCfg))
                ctx.Harnesses.Add("Gemini MCP Host");
        }
        else if (kind is "ollama" or "lmstudio" or "llamacpp" or "vllm")
        {
            ctx.Harnesses.Add($"Local Inference ({ResolveAppSurface(kind)})");
            ctx.Conditions.Add("local-only:no-cloud");
        }

        if (!string.IsNullOrWhiteSpace(workspacePath) &&
            !workspacePath.StartsWith(@"\\", StringComparison.Ordinal) &&
            Directory.Exists(workspacePath))
        {
            try
            {
                if (File.Exists(Path.Combine(workspacePath, "AGENTS.md")))
                    ctx.Prompts.Add("AGENTS.md");
                if (File.Exists(Path.Combine(workspacePath, "CLAUDE.md")))
                    ctx.Prompts.Add("CLAUDE.md");
                if (File.Exists(Path.Combine(workspacePath, "GEMINI.md")))
                    ctx.Prompts.Add("GEMINI.md");
                if (File.Exists(Path.Combine(workspacePath, ".cursorrules")))
                    ctx.Prompts.Add(".cursorrules");
                if (File.Exists(Path.Combine(workspacePath, ".github", "copilot-instructions.md")))
                    ctx.Prompts.Add(".github/copilot-instructions.md");

                var cursorRulesDir = Path.Combine(workspacePath, ".cursor", "rules");
                if (Directory.Exists(cursorRulesDir))
                {
                    foreach (var crf in Directory.EnumerateFiles(cursorRulesDir, "*.mdc").Take(4))
                        ctx.Prompts.Add($".cursor/rules/{Path.GetFileName(crf)}");
                }

                var rulesDir = Path.Combine(workspacePath, ".agents", "rules");
                if (Directory.Exists(rulesDir))
                {
                    foreach (var rf in Directory.EnumerateFiles(rulesDir, "*.md").Take(4))
                        ctx.Prompts.Add($".agents/rules/{Path.GetFileName(rf)}");
                }
            }
            catch { }
        }

        return ctx;
    }
}
