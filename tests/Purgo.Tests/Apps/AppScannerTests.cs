using Purgo.Core.Apps;
using Purgo.Core.Platform;
using Purgo.Tests.Fakes;

namespace Purgo.Tests.Apps;

public class AppScannerTests
{
    private const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private static readonly AppCatalog Catalog = AppCatalog.Parse("""
        { "apps": [
          { "id": "news", "match": { "store": "Microsoft.BingNews" }, "name": "Microsoft News", "description": "d", "ifRemoved": "i",
            "risk": "safe", "selectNew": true, "selectUsed": true, "reinstall": { "storeId": "9WZDNCRFHVFW" } },
          { "id": "solitaire", "match": { "store": "Microsoft.MicrosoftSolitaireCollection" }, "name": "Solitaire", "description": "d", "ifRemoved": "i",
            "risk": "probablyJunk", "selectNew": true },
          { "id": "mcafee", "match": { "program": "^McAfee" }, "name": "McAfee", "description": "d", "ifRemoved": "i",
            "risk": "probablyJunk", "selectNew": true },
          { "id": "store", "match": { "store": "Microsoft.WindowsStore" }, "name": "Store", "description": "d", "ifRemoved": "i",
            "risk": "safe", "selectNew": true, "selectUsed": true }
        ] }
        """);

    private static (AppScanner Scanner, FakeStorePackageApi Store, FakeRegistry Reg) Make()
    {
        var store = new FakeStorePackageApi()
            .Add("Microsoft.BingNews")
            .Add("Microsoft.MicrosoftSolitaireCollection")
            .Add("Microsoft.WindowsStore")
            .Add("Contoso.Unknown");
        var reg = new FakeRegistry()
            .With(RegistryRoot.LocalMachine, Uninstall + @"\McAfee", "DisplayName", "McAfee LiveSafe")
            .With(RegistryRoot.LocalMachine, Uninstall + @"\McAfee", "UninstallString", @"""C:\Program Files\McAfee\uninstall.exe""")
            .With(RegistryRoot.LocalMachine, Uninstall + @"\McAfee", "EstimatedSize", 2048)
            .With(RegistryRoot.LocalMachine, Uninstall + @"\McAfee", "InstallDate", "20250314")
            .With(RegistryRoot.LocalMachine, Uninstall + @"\Hidden", "DisplayName", "Hidden part")
            .With(RegistryRoot.LocalMachine, Uninstall + @"\Hidden", "UninstallString", "x.exe")
            .With(RegistryRoot.LocalMachine, Uninstall + @"\Hidden", "SystemComponent", 1)
            .With(RegistryRoot.LocalMachine, Uninstall + @"\NoUninstall", "DisplayName", "No uninstaller")
            .With(RegistryRoot.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Vc", "DisplayName", "Microsoft Visual C++ 2015-2022 Redistributable (x64)")
            .With(RegistryRoot.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Vc", "UninstallString", @"C:\vc.exe /uninstall");
        return (new AppScanner(store, new UninstallRegistryReader(reg), Catalog), store, reg);
    }

    [Fact]
    public void Labels_known_unknown_and_protected_apps()
    {
        var result = Make().Scanner.Scan();
        ScannedApp Get(string id) => result.Apps.Single(a => a.App.Id == id);

        Assert.Empty(result.Problems);
        Assert.Equal(RiskLevel.Safe, Get("Microsoft.BingNews").Risk);
        Assert.Equal(RiskLevel.ProbablyJunk, Get("Microsoft.MicrosoftSolitaireCollection").Risk);
        Assert.Equal(RiskLevel.ProbablyJunk, Get("McAfee").Risk);
        Assert.Equal(RiskLevel.YourCall, Get("Contoso.Unknown").Risk);
        Assert.False(Get("Contoso.Unknown").SelectForNewPc);
        Assert.False(Get("Contoso.Unknown").IsKnown);
        // The hard-coded list wins over a catalog entry that says "safe".
        Assert.Equal(RiskLevel.Protected, Get("Microsoft.WindowsStore").Risk);
        Assert.False(Get("Microsoft.WindowsStore").SelectForNewPc);
        Assert.Equal(RiskLevel.Protected, Get("Vc").Risk);
    }

    [Fact]
    public void Skips_hidden_programs_and_ones_without_an_uninstaller()
    {
        var names = Make().Scanner.Scan().Apps.Select(a => a.App.DisplayName).ToList();
        Assert.DoesNotContain("Hidden part", names);
        Assert.DoesNotContain("No uninstaller", names);
    }

    [Fact]
    public void Reads_program_size_and_date()
    {
        var mcafee = Make().Scanner.Scan().Apps.Single(a => a.App.Id == "McAfee").App;
        Assert.Equal(2048 * 1024L, mcafee.SizeBytes);
        Assert.Equal(new DateTime(2025, 3, 14), mcafee.InstallDate!.Value.Date);
        Assert.Equal("LocalMachine", mcafee.RegistryRoot);
    }

    [Fact]
    public void Results_are_ordered_safe_first()
    {
        var risks = Make().Scanner.Scan().Apps.Select(a => a.Risk).ToList();
        Assert.Equal(risks.OrderBy(r => r), risks);
    }

    [Fact]
    public void A_failing_store_list_is_reported_and_programs_still_show()
    {
        var (_, _, reg) = Make();
        var scanner = new AppScanner(new ThrowingStore(), new UninstallRegistryReader(reg), Catalog);
        var result = scanner.Scan();
        Assert.NotEmpty(result.Problems);
        Assert.Contains(result.Apps, a => a.App.Id == "McAfee");
    }

    [Fact]
    public void Planner_skips_protected_puts_store_apps_first_and_explains_undo()
    {
        var apps = Make().Scanner.Scan().Apps;
        var plan = AppRemovalPlanner.Plan(apps);

        Assert.DoesNotContain(plan, p => p.Title.Contains("Store", StringComparison.Ordinal) && p.Title != "Remove Microsoft News");
        Assert.DoesNotContain(plan, p => p.Title.Contains("Visual C++"));
        Assert.Equal(ProgramHandler.KindName, plan[^1].Kind);
        var news = plan.Single(p => p.Title == "Remove Microsoft News");
        Assert.True(news.CanUndo);
        var solitaire = plan.Single(p => p.Title == "Remove Solitaire");
        Assert.False(solitaire.CanUndo);
        Assert.NotNull(solitaire.CannotUndoReason);
    }

    private sealed class ThrowingStore : IStorePackageApi
    {
        public IReadOnlyList<InstalledApp> List() => throw new UnauthorizedAccessException();
        public InstalledApp? Find(string familyName) => null;
        public void RemoveForCurrentUser(string fullName) { }
        public void Deprovision(string familyName) { }
    }
}
