using Purgo.Core;
using Purgo.Core.Apps;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Logging;
using Purgo.Core.Platform;
using Purgo.Core.Privacy;
using Purgo.Core.Startup;
using Purgo.Core.FreshPc;
using Purgo.Core.RestorePoints;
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
        VersionReader = new WindowsVersionReader(Registry);
        SystemSummary = new SystemSummaryService(
            VersionReader,
            new SystemDriveSpaceProvider(),
            new WindowsElevationInfoProvider(),
            log);

        Journal = new ChangeJournal(paths.JournalDirectory, log);
        ProcessRunner = new ProcessRunner();
        Winget = new Winget(ProcessRunner);
        StoreApi = new WindowsStorePackageApi();
        Engine = new ChangeEngine(
            new ChangeHandlerSet([
                new RegistryValueHandler(Registry),
                new StorePackageHandler(StoreApi, Winget),
                new ProgramHandler(Registry, ProcessRunner, Winget),
                new StartupApprovedHandler(Registry),
                new WingetPackageHandler(Winget),
            ]),
            Journal,
            guard: new ProtectedAppsGuard(),
            log: log);
        AppCatalog catalog;
        try { catalog = AppCatalog.LoadEmbedded(); }
        catch (Exception ex)
        {
            log.Error("The app list inside Purgo couldn't be read.", ex);
            catalog = AppCatalog.Empty;
        }
        AppScanner = new AppScanner(StoreApi, new UninstallRegistryReader(Registry), catalog, log);
        TweakCatalog tweaks;
        try { tweaks = TweakCatalog.LoadEmbedded(); }
        catch (Exception ex)
        {
            log.Error("The privacy list inside Purgo couldn't be read.", ex);
            tweaks = TweakCatalog.Empty;
        }
        TweakScanner = new TweakScanner(Registry, tweaks);
        StartupScanner = new StartupScanner(Registry, new StartupFolders());
        try { FreshPc = FreshPcCatalog.LoadEmbedded(); }
        catch (Exception ex)
        {
            log.Error("The Fresh PC list inside Purgo couldn't be read.", ex);
            FreshPc = FreshPcCatalog.Empty;
        }
        try { StartupHints = StartupHints.LoadEmbedded(); }
        catch (Exception ex)
        {
            log.Error("The startup list inside Purgo couldn't be read.", ex);
            StartupHints = StartupHints.Empty;
        }
        RestorePoints = new RestorePointService(
            new WindowsSystemRestoreApi(Registry),
            Registry,
            Path.Combine(paths.Root, "restorepoint-pending.json"),
            log);

        // Tidy up after a crash or power cut during a previous run.
        try
        {
            RestorePoints.RecoverAfterCrash();
            Journal.MarkInterruptedSessions();
        }
        catch (Exception ex)
        {
            log.Error("Startup recovery failed.", ex);
        }
    }

    public AppPaths Paths { get; }
    public RollingFileLog Log { get; }
    public SettingsStore SettingsStore { get; }
    public PurgoSettings Settings { get; }
    public IRegistry Registry { get; }
    public WindowsVersionReader VersionReader { get; }
    public SystemSummaryService SystemSummary { get; }
    public ChangeJournal Journal { get; }
    public ChangeEngine Engine { get; }
    public RestorePointService RestorePoints { get; }
    public IProcessRunner ProcessRunner { get; }
    public Winget Winget { get; }
    public IStorePackageApi StoreApi { get; }
    public AppScanner AppScanner { get; }
    public TweakScanner TweakScanner { get; }
    public StartupScanner StartupScanner { get; }
    public StartupHints StartupHints { get; }
    public FreshPcCatalog FreshPc { get; }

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
