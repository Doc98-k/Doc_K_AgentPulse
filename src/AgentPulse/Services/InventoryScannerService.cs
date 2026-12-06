using System.Text.Json;
using System.Text.RegularExpressions;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Auto-discovers installed plugins, skills, subagents, and MCP servers across
/// Claude Code, Codex CLI, Antigravity IDE, Gemini CLI, and configured workspaces.
/// </summary>
public sealed class InventoryScannerService
{
    private readonly string _userHome;
    private readonly List<string> _extraRoots;

    public InventoryScannerService(string? userHome = null, IEnumerable<string>? extraRoots = null)
    {
        _userHome = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _extraRoots = extraRoots?.ToList() ?? new List<string>();
    }

    public List<InventoryItem> Scan(IReadOnlyDictionary<string, (int Count, DateTimeOffset LastUsed, bool ActiveNow)> liveUsage)
    {
        var items = new List<InventoryItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddItem(string kind, string ecosystem, string name, string sourcePath)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var key = $"{kind}|{ecosystem}|{name}";
            if (!seen.Add(key)) return;

            liveUsage.TryGetValue(name, out var stats);
            items.Add(new InventoryItem
            {
                Kind = kind,
                Ecosystem = ecosystem,
                Name = name,
                SourcePath = sourcePath,
                InvocationCount = stats.Count,
                LastUsedUtc = stats.LastUsed == default ? null : stats.LastUsed,
                IsActiveNow = stats.ActiveNow
            });
        }

        // 1. Claude Code (~/.claude, ~/.claude.json)
        var claudeDir = Path.Combine(_userHome, ".claude");
        if (Directory.Exists(claudeDir))
        {
            ScanSkillDirs(Path.Combine(claudeDir, "skills"), "ClaudeCode", AddItem);
            ScanAgentFiles(Path.Combine(claudeDir, "agents"), "*.md", "ClaudeCode", AddItem);
            ScanClaudePlugins(Path.Combine(claudeDir, "plugins"), AddItem);
        }
        ScanMcpJson(Path.Combine(_userHome, ".claude.json"), "ClaudeCode", AddItem);

        // 2. Codex CLI (~/.codex, ~/.agents/skills)
        var codexDir = Path.Combine(_userHome, ".codex");
        if (Directory.Exists(codexDir))
        {
            ScanSkillDirs(Path.Combine(codexDir, "skills"), "Codex", AddItem);
            ScanAgentFiles(Path.Combine(codexDir, "agents"), "*.toml", "Codex", AddItem);
            ScanCodexConfigToml(Path.Combine(codexDir, "config.toml"), AddItem);
        }
        ScanSkillDirs(Path.Combine(_userHome, ".agents", "skills"), "SharedAgents", AddItem);

        // 3. Antigravity & Gemini CLI (~/.gemini)
        var geminiDir = Path.Combine(_userHome, ".gemini");
        if (Directory.Exists(geminiDir))
        {
            ScanSkillDirs(Path.Combine(geminiDir, "antigravity", "builtin", "skills"), "Antigravity", AddItem);
            ScanGeminiPlugins(Path.Combine(geminiDir, "config", "plugins"), AddItem);
            ScanMcpJson(Path.Combine(geminiDir, "config", "mcp_config.json"), "Antigravity", AddItem);
            ScanMcpJson(Path.Combine(geminiDir, "settings.json"), "GeminiCLI", AddItem);
        }

        // 4. Configured extra workspace roots (skipping Environment.CurrentDirectory to avoid scanning install dir)
        foreach (var root in _extraRoots.Where(r => !string.IsNullOrWhiteSpace(r) && Directory.Exists(r)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ScanSkillDirs(Path.Combine(root, ".agents", "skills"), "Workspace", AddItem);
            ScanSkillDirs(Path.Combine(root, ".claude", "skills"), "Workspace", AddItem);
            ScanMcpJson(Path.Combine(root, ".mcp.json"), "Workspace", AddItem);
        }

        return items
            .OrderByDescending(i => i.IsActiveNow)
            .ThenByDescending(i => i.InvocationCount)
            .ThenBy(i => i.Kind, StringComparer.Ordinal)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void ScanSkillDirs(string dir, string ecosystem, Action<string, string, string, string> add)
    {
        if (!Directory.Exists(dir)) return;
        try
        {
            foreach (var sub in Directory.EnumerateDirectories(dir))
            {
                var skillMd = Path.Combine(sub, "SKILL.md");
                if (File.Exists(skillMd))
                {
                    add("Skill", ecosystem, Path.GetFileName(sub), skillMd);
                }
            }
        }
        catch { }
    }

    private static void ScanAgentFiles(string dir, string pattern, string ecosystem, Action<string, string, string, string> add)
    {
        if (!Directory.Exists(dir)) return;
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir, pattern))
            {
                add("Subagent", ecosystem, Path.GetFileNameWithoutExtension(f), f);
            }
        }
        catch { }
    }

    private static void ScanClaudePlugins(string pluginsDir, Action<string, string, string, string> add)
    {
        if (!Directory.Exists(pluginsDir)) return;
        try
        {
            var installed = Path.Combine(pluginsDir, "installed_plugins.json");
            if (File.Exists(installed))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(installed));
                if (doc.RootElement.TryGetProperty("plugins", out var pObj) && pObj.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in pObj.EnumerateObject())
                        add("Plugin", "ClaudeCode", prop.Name, installed);
                }
            }
        }
        catch { }
    }

    private static void ScanGeminiPlugins(string pluginsDir, Action<string, string, string, string> add)
    {
        if (!Directory.Exists(pluginsDir)) return;
        try
        {
            foreach (var pluginDir in Directory.EnumerateDirectories(pluginsDir))
            {
                var pName = Path.GetFileName(pluginDir);
                add("Plugin", "Antigravity", pName, pluginDir);
                ScanSkillDirs(Path.Combine(pluginDir, "skills"), $"Plugin:{pName}", add);
            }
        }
        catch { }
    }

    private static void ScanMcpJson(string jsonPath, string ecosystem, Action<string, string, string, string> add)
    {
        if (!File.Exists(jsonPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
            if (doc.RootElement.TryGetProperty("mcpServers", out var mcpObj) && mcpObj.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in mcpObj.EnumerateObject())
                    add("McpServer", ecosystem, prop.Name, jsonPath);
            }
        }
        catch { }
    }

    private static void ScanCodexConfigToml(string tomlPath, Action<string, string, string, string> add)
    {
        if (!File.Exists(tomlPath)) return;
        try
        {
            var text = File.ReadAllText(tomlPath);
            foreach (Match m in Regex.Matches(text, @"^\s*\[mcp_servers\.([^\]]+)\]", RegexOptions.Multiline))
            {
                add("McpServer", "Codex", m.Groups[1].Value.Trim('"', '\'', ' '), tomlPath);
            }
        }
        catch { }
    }
}
