using Purgo.Core;
using Purgo.Core.Logging;
using Purgo.Core.Platform;
using Purgo.Core.Settings;
using Purgo.Core.SystemInfo;

namespace Purgo.App.Services;

/// <summary>
/// The app's composition root: builds the Core services once at startup.
/// Kept as plain code (no DI container) because the graph is small.
/// </summary>
public sealed class AppServices
{
    private AppServices(AppPaths paths, RollingFileLog log, SettingsStore settingsStore, bool usingFallbackFolder)
    {
        Paths = paths;
        Log = log;
        SettingsStore = settingsStore;
        UsingFallbackDataFolder = usingFallbackFolder;
        Settings = settingsStore.Load();
        Registry = new WindowsRegistry();
        SystemSummary = new SystemSummaryService(
            new WindowsVersionReader(Registry),
            new SystemDriveSpaceProvider(),
            new WindowsElevationInfoProvider(),
            log);
    }

    public AppPaths Paths { get; }
    public RollingFileLog Log { get; }
    public SettingsStore SettingsStore { get; }
    public PurgoSettings Settings { get; }
    public IRegistry Registry { get; }
    public SystemSummaryService SystemSummary { get; }

    /// <summary>True if %AppData%\Opifex\Purgo couldn't be created and we fell back to a temp folder.</summary>
    public bool UsingFallbackDataFolder { get; }

    public static AppServices Create()
    {
        var paths = AppPaths.ForCurrentUser();
        var fallback = false;
        try
        {
            paths.EnsureCreated();
        }
        catch (Exception)
        {
            // Very rare (broken folder redirection, disk full). Keep running so the person can still look around.
            paths = new AppPaths(Path.Combine(Path.GetTempPath(), "Opifex", "Purgo"));
            paths.EnsureCreated();
            fallback = true;
        }

        var log = new RollingFileLog(paths.LogsDirectory);
        log.PruneOldFiles();
        if (fallback)
            log.Warn("Could not create the normal data folder; using a temporary one.");

        return new AppServices(paths, log, new SettingsStore(paths.SettingsFile, log), fallback);
    }

    public void SaveSettings()
    {
        try
        {
            SettingsStore.Save(Settings);
        }
        catch (Exception ex)
        {
            Log.Error("Could not save settings.", ex);
        }
    }
}
