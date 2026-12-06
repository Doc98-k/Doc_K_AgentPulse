using System.Text.RegularExpressions;

namespace AgentPulse.Services;

/// <summary>
/// ReDoS-safe secret and path scrubber using .NET 8 NonBacktracking regex engine.
/// </summary>
public static class SecretRedactor
{
    private static readonly (Regex Pattern, string Replacement)[] SecretRules =
    [
        (new Regex(@"-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----[\s\S]*?-----END [A-Z0-9 ]*PRIVATE KEY-----", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:PEM_KEY]"),
        (new Regex(@"\bsk-ant-[A-Za-z0-9_-]{16,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:ANTHROPIC_KEY]"),
        (new Regex(@"\bsk-proj-[A-Za-z0-9_-]{16,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:OPENAI_KEY]"),
        (new Regex(@"\bsk-admin-[A-Za-z0-9_-]{16,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:ADMIN_KEY]"),
        (new Regex(@"\bsk-[A-Za-z0-9_-]{20,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:API_KEY]"),
        (new Regex(@"\bAIza[0-9A-Za-z_-]{30,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:GOOGLE_KEY]"),
        (new Regex(@"\b(?:ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{20,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:GITHUB_TOKEN]"),
        (new Regex(@"\bgithub_pat_[A-Za-z0-9_]{20,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:GITHUB_PAT]"),
        (new Regex(@"\bxox[baprs]-[0-9A-Za-z-]{10,}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:SLACK_TOKEN]"),
        (new Regex(@"\bAKIA[0-9A-Z]{16}\b", RegexOptions.Compiled | RegexOptions.NonBacktracking), "[REDACTED:AWS_KEY]"),
        (new Regex(@"\bBearer\s+[A-Za-z0-9._~+/-]{16,}=*", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking), "Bearer [REDACTED:TOKEN]"),
        (new Regex(@"\bBasic\s+[A-Za-z0-9+/]{16,}={0,2}", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking), "Basic [REDACTED:CREDS]"),
        (new Regex(@"://[^/\s:@]+:[^/\s@]+@", RegexOptions.Compiled | RegexOptions.NonBacktracking), "://[REDACTED:CREDS]@"),
        (new Regex(@"\b(?:API_KEY|SECRET_KEY|ACCESS_TOKEN|AUTH_TOKEN|PASSWORD|PRIVATE_KEY)\s*[:=]\s*[^\s""']{8,}", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking), "[REDACTED:ENV_SECRET]")
    ];

    private static readonly Regex UserPathRegex = new(
        @"([A-Za-z]:\\Users\\)[^\\/\s""']+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

    public static string Redact(string? input, bool redactSecrets = true, bool redactPaths = false)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var result = input;
        if (redactSecrets)
        {
            foreach (var (pattern, replacement) in SecretRules)
            {
                result = pattern.Replace(result, replacement);
            }
        }

        if (redactPaths)
        {
            result = UserPathRegex.Replace(result, "$1<user>");
        }

        return result;
    }

    public static string TruncateCoT(string text, int maxUtf8Bytes = 16 * 1024)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var bytes = System.Text.Encoding.UTF8.GetByteCount(text);
        if (bytes <= maxUtf8Bytes)
            return text;

        // Keep 25% head + 75% tail so initial goal and final conclusion are both preserved
        int headChars = Math.Min(text.Length / 4, 1400);
        int tailChars = Math.Min(text.Length / 2, 4200);
        if (headChars + tailChars >= text.Length)
            return text;

        int omitted = text.Length - headChars - tailChars;
        return $"{text[..headChars]}\n\n[… +{omitted:N0} chars omitted for RAM cap …]\n\n{text[^tailChars..]}";
    }
}
