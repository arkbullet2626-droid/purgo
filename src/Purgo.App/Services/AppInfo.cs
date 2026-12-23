using System.Reflection;

namespace Purgo.App.Services;

public static class AppInfo
{
    public const string DiscordUrl = "https://discord.gg/u6D34HzhQx";
    public const string PrivacyPolicyUrl = "https://opifexstudios.ca/privacy/";
    public const string Milestone = "";

    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0]
        ?? typeof(AppInfo).Assembly.GetName().Version?.ToString(3)
        ?? "0.0.0";

    /// <summary>e.g. "v0.1.0-m0 · M0 preview"</summary>
    public static string DisplayVersion => Milestone.Length == 0 ? $"v{Version}" : $"v{Version} · {Milestone}";
}
