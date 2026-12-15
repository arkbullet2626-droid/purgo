using System.Globalization;
using Purgo.Core.Platform;

namespace Purgo.Core.Apps;

/// <summary>Lists regular desktop programs from the same registry keys Settings > Apps uses.</summary>
public sealed class UninstallRegistryReader
{
    private static readonly (RegistryRoot Root, string Path)[] Locations =
    [
        (RegistryRoot.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryRoot.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryRoot.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall"),
    ];

    private readonly IRegistry _registry;

    public UninstallRegistryReader(IRegistry registry) => _registry = registry;

    public IReadOnlyList<InstalledApp> List()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var apps = new List<InstalledApp>();
        foreach (var (root, path) in Locations)
        {
            IReadOnlyList<string> keys;
            try { keys = _registry.GetSubKeyNames(root, path); }
            catch { continue; }

            foreach (var keyName in keys)
            {
                var key = path + "\\" + keyName;
                try
                {
                    var name = _registry.GetString(root, key, "DisplayName")?.Trim();
                    var uninstall = _registry.GetString(root, key, "UninstallString")?.Trim();
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(uninstall)) continue;
                    if (_registry.GetInt(root, key, "SystemComponent") == 1) continue;
                    if (!string.IsNullOrEmpty(_registry.GetString(root, key, "ParentKeyName"))) continue;
                    var release = _registry.GetString(root, key, "ReleaseType") ?? "";
                    if (release.Contains("Update", StringComparison.OrdinalIgnoreCase) || release.Contains("Hotfix", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seen.Add(name)) continue;

                    var sizeKb = _registry.GetInt(root, key, "EstimatedSize");
                    apps.Add(new InstalledApp
                    {
                        Source = AppSource.Program,
                        Id = keyName,
                        DisplayName = name,
                        Publisher = _registry.GetString(root, key, "Publisher")?.Trim() ?? "",
                        Version = _registry.GetString(root, key, "DisplayVersion")?.Trim() ?? "",
                        InstallDate = ParseDate(_registry.GetString(root, key, "InstallDate")),
                        SizeBytes = sizeKb is > 0 ? sizeKb * 1024L : null,
                        RegistryRoot = root.ToString(),
                        RegistryKey = key,
                        UninstallString = uninstall,
                        InstalledForUser = true,
                    });
                }
                catch
                {
                    // One broken entry shouldn't hide the rest.
                }
            }
        }
        return apps;
    }

    internal static DateTimeOffset? ParseDate(string? s) =>
        DateTime.TryParseExact(s?.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? new DateTimeOffset(d, TimeSpan.Zero)
            : null;
}
