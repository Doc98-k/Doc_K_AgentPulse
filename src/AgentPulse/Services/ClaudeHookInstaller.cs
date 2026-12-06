using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AgentPulse.Services;

/// <summary>
/// Safely merges or uninstalls AgentPulse statusLine forwarding in ~/.claude/settings.json
/// preserving all unknown keys, creating timestamped backups, and chaining any pre-existing statusLine command.
/// </summary>
public static class ClaudeHookInstaller
{
    public sealed record InstallResult(bool Ok, string Message, bool Chained, string? BackupPath);

    public static string? ExtractHookExecutablePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var idx = command.IndexOf("--statusline-forward", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        var head = command[..idx].Trim();
        if (head.Length >= 2 && head.StartsWith('"') && head.EndsWith('"'))
            head = head[1..^1];
        else if (head.StartsWith('"'))
        {
            int endQuote = head.IndexOf('"', 1);
            if (endQuote > 1) head = head[1..endQuote];
        }
        return string.IsNullOrWhiteSpace(head) ? null : head;
    }

    public static bool IsInstalled(string? userHome = null, bool verifyTargetExists = false)
    {
        var home = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var path = Path.Combine(home, ".claude", "settings.json");
        if (!File.Exists(path)) return false;
        try
        {
            var node = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8));
            var cmd = node?["statusLine"]?["command"]?.GetValue<string>() ?? "";
            if (!cmd.Contains("--statusline-forward", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!verifyTargetExists)
                return true;
            var exePath = ExtractHookExecutablePath(cmd);
            return !string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath);
        }
        catch
        {
            return false;
        }
    }

    public static InstallResult? RepairStaleHookIfNeeded(string? currentExePath, string? userHome = null)
    {
        if (string.IsNullOrWhiteSpace(currentExePath) || !File.Exists(currentExePath))
            return null;
        if (Path.GetFileName(currentExePath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            return null;

        var home = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var path = Path.Combine(home, ".claude", "settings.json");
        if (!File.Exists(path)) return null;
        try
        {
            var node = JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8));
            var cmd = node?["statusLine"]?["command"]?.GetValue<string>() ?? "";
            if (!cmd.Contains("--statusline-forward", StringComparison.OrdinalIgnoreCase))
                return null;

            var targetExe = ExtractHookExecutablePath(cmd);
            bool staleMissing = string.IsNullOrWhiteSpace(targetExe) || !File.Exists(targetExe);
            bool legacyName = !string.IsNullOrWhiteSpace(targetExe) && targetExe.Contains("[Doc_K]", StringComparison.OrdinalIgnoreCase);
            if (!staleMissing && !legacyName)
                return null;

            return Install(currentExePath, home);
        }
        catch
        {
            return null;
        }
    }

    public static InstallResult Install(string exePath, string? userHome = null)
    {
        if (string.IsNullOrWhiteSpace(exePath))
            return new InstallResult(false, "Executable path unavailable", false, null);

        var home = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var claudeDir = Path.Combine(home, ".claude");
        var settingsPath = Path.Combine(claudeDir, "settings.json");
        Directory.CreateDirectory(claudeDir);

        JsonObject rootObj;
        string? backupPath = null;

        if (File.Exists(settingsPath))
        {
            try
            {
                var raw = File.ReadAllText(settingsPath, Encoding.UTF8);
                var parsed = string.IsNullOrWhiteSpace(raw) ? new JsonObject() : JsonNode.Parse(raw);
                if (parsed is not JsonObject obj)
                    return new InstallResult(false, "~/.claude/settings.json must be a JSON object", false, null);

                rootObj = obj;
                backupPath = $"{settingsPath}.agentpulse-bak-{DateTime.UtcNow:yyyyMMddHHmmss}";
                File.WriteAllText(backupPath, raw, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                return new InstallResult(false, $"Invalid JSON in ~/.claude/settings.json: {ex.Message}", false, null);
            }
        }
        else
        {
            rootObj = new JsonObject();
        }

        string quotedExe = $"\"{exePath}\"";
        string? existingCmd = null;
        bool chained = false;

        if (rootObj["statusLine"] is JsonObject slObj && slObj["command"] is JsonValue cmdVal)
        {
            existingCmd = cmdVal.GetValue<string>();
        }

        string finalCmd;
        if (!string.IsNullOrWhiteSpace(existingCmd) && !existingCmd.Contains("--statusline-forward", StringComparison.OrdinalIgnoreCase))
        {
            var encodedOrig = Convert.ToBase64String(Encoding.UTF8.GetBytes(existingCmd));
            finalCmd = $"{quotedExe} --statusline-forward --then-b64 {encodedOrig}";
            chained = true;
        }
        else if (!string.IsNullOrWhiteSpace(existingCmd) && existingCmd.Contains("--then-b64 ", StringComparison.OrdinalIgnoreCase))
        {
            var idx = existingCmd.IndexOf("--then-b64 ", StringComparison.OrdinalIgnoreCase);
            var tail = existingCmd[idx..].Trim();
            finalCmd = $"{quotedExe} --statusline-forward {tail}";
            chained = true;
        }
        else
        {
            finalCmd = $"{quotedExe} --statusline-forward";
        }

        rootObj["statusLine"] = new JsonObject
        {
            ["type"] = "command",
            ["command"] = finalCmd
        };

        var tmp = settingsPath + $".{Guid.NewGuid():N}.tmp";
        var formatted = rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(tmp, formatted, Encoding.UTF8);
        File.Move(tmp, settingsPath, overwrite: true);

        return new InstallResult(true, chained ? "Installed (chained with existing statusLine)" : "Installed Claude Code statusLine hook", chained, backupPath);
    }

    public static bool Uninstall(string? userHome = null)
    {
        var home = userHome ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var settingsPath = Path.Combine(home, ".claude", "settings.json");
        if (!File.Exists(settingsPath)) return false;

        try
        {
            var raw = File.ReadAllText(settingsPath, Encoding.UTF8);
            if (JsonNode.Parse(raw) is not JsonObject rootObj) return false;

            var cmd = rootObj["statusLine"]?["command"]?.GetValue<string>() ?? "";
            if (!cmd.Contains("--statusline-forward", StringComparison.OrdinalIgnoreCase))
                return false;

            var marker = "--then-b64 ";
            int mIdx = cmd.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (mIdx >= 0)
            {
                var b64 = cmd[(mIdx + marker.Length)..].Trim().Split(' ')[0];
                var origCmd = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                rootObj["statusLine"] = new JsonObject
                {
                    ["type"] = "command",
                    ["command"] = origCmd
                };
            }
            else
            {
                rootObj.Remove("statusLine");
            }

            var tmp = settingsPath + $".{Guid.NewGuid():N}.tmp";
            File.WriteAllText(tmp, rootObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
            File.Move(tmp, settingsPath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
