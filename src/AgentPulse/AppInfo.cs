using System.Reflection;

namespace AgentPulse;

public static class AppInfo
{
    public const string Title = "AgentPulse";
    public static string Version { get; } = ResolveVersion();

    private static string ResolveVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "1.1.0" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
    }
}
