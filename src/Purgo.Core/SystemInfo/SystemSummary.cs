using Purgo.Core.Logging;
using Purgo.Core.Settings;

namespace Purgo.Core.SystemInfo;

/// <summary>Everything the Home page shows about this PC.</summary>
public sealed record SystemSummary(
    WindowsVersionInfo Windows,
    DiskSpace SystemDrive,
    ElevationInfo Elevation,
    DateTimeOffset? LastSessionUtc,
    bool BuildChangedSinceLastSession);

public sealed class SystemSummaryService
{
    private readonly WindowsVersionReader _versionReader;
    private readonly IDiskSpaceProvider _disk;
    private readonly IElevationInfoProvider _elevation;
    private readonly ILog _log;

    public SystemSummaryService(
        WindowsVersionReader versionReader,
        IDiskSpaceProvider disk,
        IElevationInfoProvider elevation,
        ILog? log = null)
    {
        _versionReader = versionReader;
        _disk = disk;
        _elevation = elevation;
        _log = log ?? NullLog.Instance;
    }

    /// <summary>Gathers the summary. Each part fails independently so one broken source doesn't blank the page.</summary>
    public SystemSummary Get(PurgoSettings settings)
    {
        WindowsVersionInfo windows;
        try
        {
            windows = _versionReader.Read();
        }
        catch (Exception ex)
        {
            _log.Error("Could not read the Windows version.", ex);
            windows = new WindowsVersionInfo("Windows", WindowsEdition.Unknown, "", "", 0, 0);
        }

        DiskSpace disk;
        try
        {
            disk = _disk.GetSystemDrive();
        }
        catch (Exception ex)
        {
            _log.Error("Could not read free disk space.", ex);
            disk = DiskSpace.Unknown;
        }

        ElevationInfo elevation;
        try
        {
            elevation = _elevation.Get();
        }
        catch (Exception ex)
        {
            _log.Error("Could not check admin rights.", ex);
            elevation = ElevationInfo.Unknown;
        }

        var buildChanged = settings.LastSeenBuild is int last && windows.Build > 0 && last != windows.Build;
        return new SystemSummary(windows, disk, elevation, settings.LastSessionUtc, buildChanged);
    }
}
