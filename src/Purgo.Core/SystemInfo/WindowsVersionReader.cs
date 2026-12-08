using Purgo.Core.Platform;

namespace Purgo.Core.SystemInfo;

/// <summary>
/// Reads the Windows version from HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion.
/// Note: on Windows 11 the ProductName value still says "Windows 10 ..." (Microsoft never updated it),
/// so we work the real name out from the build number.
/// </summary>
public sealed class WindowsVersionReader
{
    internal const string CurrentVersionKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    private readonly IRegistry _registry;

    public WindowsVersionReader(IRegistry registry) => _registry = registry;

    public WindowsVersionInfo Read()
    {
        var editionId = _registry.GetString(RegistryRoot.LocalMachine, CurrentVersionKey, "EditionID") ?? "";
        var rawProduct = _registry.GetString(RegistryRoot.LocalMachine, CurrentVersionKey, "ProductName") ?? "";
        var display = _registry.GetString(RegistryRoot.LocalMachine, CurrentVersionKey, "DisplayVersion")
                      ?? _registry.GetString(RegistryRoot.LocalMachine, CurrentVersionKey, "ReleaseId")
                      ?? "";
        var build = _registry.GetInt(RegistryRoot.LocalMachine, CurrentVersionKey, "CurrentBuildNumber")
                    ?? _registry.GetInt(RegistryRoot.LocalMachine, CurrentVersionKey, "CurrentBuild")
                    ?? 0;
        var ubr = _registry.GetInt(RegistryRoot.LocalMachine, CurrentVersionKey, "UBR") ?? 0;

        var edition = MapEdition(editionId);
        return new WindowsVersionInfo(
            FriendlyProductName(rawProduct, build, edition),
            edition,
            editionId,
            display,
            build,
            ubr);
    }

    /// <summary>Maps the registry's EditionID to an edition family.</summary>
    public static WindowsEdition MapEdition(string editionId)
    {
        if (string.IsNullOrWhiteSpace(editionId)) return WindowsEdition.Unknown;
        var id = editionId.Trim();

        // Home: Core, CoreN, CoreSingleLanguage, CoreCountrySpecific
        if (id.StartsWith("Core", StringComparison.OrdinalIgnoreCase)) return WindowsEdition.Home;
        // Pro: Professional, ProfessionalN, ProfessionalWorkstation, ProfessionalEducation, ...
        if (id.StartsWith("Professional", StringComparison.OrdinalIgnoreCase)) return WindowsEdition.Pro;
        if (id.StartsWith("Education", StringComparison.OrdinalIgnoreCase)) return WindowsEdition.Education;
        if (id.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase)
            || id.Equals("ServerRdsh", StringComparison.OrdinalIgnoreCase))
            return WindowsEdition.Enterprise;
        return WindowsEdition.Other;
    }

    /// <summary>Fixes the Windows 10/11 naming and fills in a name if the registry had none.</summary>
    public static string FriendlyProductName(string rawProductName, int build, WindowsEdition edition)
    {
        var name = rawProductName?.Trim() ?? "";
        var isWin11 = build >= WindowsBuilds.Windows11First;

        if (name.Length == 0)
        {
            var family = isWin11 ? "Windows 11" : build > 0 ? "Windows 10" : "Windows";
            return edition switch
            {
                WindowsEdition.Home => family + " Home",
                WindowsEdition.Pro => family + " Pro",
                WindowsEdition.Enterprise => family + " Enterprise",
                WindowsEdition.Education => family + " Education",
                _ => family,
            };
        }

        if (isWin11 && name.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase))
            return "Windows 11" + name["Windows 10".Length..];

        return name;
    }
}
