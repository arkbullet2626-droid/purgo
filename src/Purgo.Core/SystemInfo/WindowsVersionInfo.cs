namespace Purgo.Core.SystemInfo;

/// <summary>The broad edition families Purgo cares about (Home can't use Group Policy, for example).</summary>
public enum WindowsEdition
{
    Unknown,
    Home,
    Pro,
    Enterprise,
    Education,
    Other,
}

/// <summary>What Windows this is, read from the registry.</summary>
/// <param name="ProductName">Friendly name, e.g. "Windows 11 Pro".</param>
/// <param name="EditionId">Raw EditionID from the registry, e.g. "Professional" or "Core".</param>
/// <param name="DisplayVersion">Feature update name, e.g. "24H2". May be empty on very old builds.</param>
/// <param name="Build">Major build, e.g. 26100.</param>
/// <param name="Revision">Update build revision (UBR), e.g. 2605.</param>
public sealed record WindowsVersionInfo(
    string ProductName,
    WindowsEdition Edition,
    string EditionId,
    string DisplayVersion,
    int Build,
    int Revision)
{
    /// <summary>Windows 11 starts at build 22000.</summary>
    public bool IsWindows11 => Build >= WindowsBuilds.Windows11First;

    /// <summary>Windows 11 (any build) or Windows 10 22H2 (19045).</summary>
    public bool IsSupported => Build == WindowsBuilds.Windows10_22H2 || Build >= WindowsBuilds.Windows11First;

    public bool IsHome => Edition == WindowsEdition.Home;

    /// <summary>e.g. "26100.2605".</summary>
    public string FullBuild => Revision > 0 ? $"{Build}.{Revision}" : Build.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>A plain-English reason when <see cref="IsSupported"/> is false, otherwise null.</summary>
    public string? UnsupportedReason =>
        IsSupported ? null
        : Build is > 0 and < WindowsBuilds.Windows10_22H2
            ? "This version of Windows 10 is older than 22H2, the last Windows 10 update. Purgo is built for Windows 10 22H2 and Windows 11, so some things may not work. Run Windows Update first if you can."
            : "Purgo couldn't confirm which Windows version this is, so some things may not work as expected.";
}

public static class WindowsBuilds
{
    public const int Windows10_22H2 = 19045;
    public const int Windows11First = 22000;
}
