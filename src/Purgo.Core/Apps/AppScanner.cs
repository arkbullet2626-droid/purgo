using Purgo.Core.Logging;

namespace Purgo.Core.Apps;

public sealed record ScanResult(IReadOnlyList<ScannedApp> Apps, IReadOnlyList<string> Problems);

/// <summary>Finds what's installed and labels each app with the catalog and the protected list.</summary>
public sealed class AppScanner
{
    private readonly IStorePackageApi _store;
    private readonly UninstallRegistryReader _programs;
    private readonly AppCatalog _catalog;
    private readonly ILog _log;

    public AppScanner(IStorePackageApi store, UninstallRegistryReader programs, AppCatalog catalog, ILog? log = null)
    {
        _store = store;
        _programs = programs;
        _catalog = catalog;
        _log = log ?? NullLog.Instance;
    }

    public ScanResult Scan()
    {
        var problems = new List<string>();
        var installed = new List<InstalledApp>();
        try { installed.AddRange(_store.List()); }
        catch (Exception ex)
        {
            _log.Error("Scanning Store apps failed.", ex);
            problems.Add("Purgo couldn't list Microsoft Store apps.");
        }
        try { installed.AddRange(_programs.List()); }
        catch (Exception ex)
        {
            _log.Error("Scanning programs failed.", ex);
            problems.Add("Purgo couldn't list installed programs.");
        }

        var apps = installed.Select(Label)
            .OrderBy(a => a.Risk)
            .ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        _log.Info($"Scan found {apps.Count} apps ({apps.Count(a => a.IsKnown)} known, {apps.Count(a => a.Risk == RiskLevel.Protected)} protected).");
        return new ScanResult(apps, problems);
    }

    public ScannedApp Label(InstalledApp app)
    {
        var entry = _catalog.Find(app);
        var protectedReason = ProtectedApps.ReasonFor(app);
        if (protectedReason is null && entry?.Risk == RiskLevel.Protected)
            protectedReason = "Purgo keeps this one.";
        if (protectedReason is not null)
            return new ScannedApp(app, entry, RiskLevel.Protected, false, false, protectedReason);
        if (entry is null)
            return new ScannedApp(app, null, RiskLevel.YourCall, false, false, null); // unknown: never pre-selected
        return new ScannedApp(app, entry, entry.Risk, entry.SelectNew, entry.SelectUsed, null);
    }
}
