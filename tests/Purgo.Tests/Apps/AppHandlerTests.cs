using Purgo.Core.Apps;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Platform;
using Purgo.Tests.Fakes;

namespace Purgo.Tests.Apps;

public class AppHandlerTests : IDisposable
{
    private const string Key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Bloat";

    private readonly TempDir _dir = new();
    private readonly FakeStorePackageApi _store = new();
    private readonly FakeRegistry _reg = new();
    private readonly FakeProcessRunner _runner = new();
    private readonly string _wingetPath;
    private readonly ChangeEngine _engine;

    public AppHandlerTests()
    {
        _wingetPath = Path.Combine(_dir.Path, "winget.exe");
        File.WriteAllText(_wingetPath, "");
        var winget = new Winget(_runner, _wingetPath);
        _engine = new ChangeEngine(
            new ChangeHandlerSet([new StorePackageHandler(_store, winget), new ProgramHandler(_reg, _runner, winget)]),
            new ChangeJournal(Path.Combine(_dir.Path, "journal")),
            guard: new ProtectedAppsGuard());
    }

    public void Dispose() => _dir.Dispose();

    private static ApplyOptions Options(bool dryRun = false) => new("Remove apps", dryRun, 26100, "0.4.0");

    private ScannedApp StoreApp(string id, string? storeId = "9WZDNCRFHVFW")
    {
        var app = _store.Find(id + "_8wekyb3d8bbwe")!;
        var entry = new CatalogEntry { Id = id, Name = id, Risk = RiskLevel.Safe, Reinstall = storeId is null ? null : new ReinstallInfo { StoreId = storeId } };
        return new ScannedApp(app, entry, RiskLevel.Safe, true, true, null);
    }

    private ScannedApp ProgramApp(string uninstall, string? wingetId = null)
    {
        _reg.With(RegistryRoot.LocalMachine, Key, "DisplayName", "Bloat Suite")
            .With(RegistryRoot.LocalMachine, Key, "UninstallString", uninstall);
        var app = new UninstallRegistryReader(_reg).List().Single();
        var entry = new CatalogEntry { Id = "bloat", Name = "Bloat Suite", Risk = RiskLevel.ProbablyJunk,
            Reinstall = wingetId is null ? null : new ReinstallInfo { WingetId = wingetId } };
        return new ScannedApp(app, entry, RiskLevel.ProbablyJunk, true, false, null);
    }

    [Fact]
    public void Store_app_is_removed_and_deprovisioned_then_undo_reinstalls_with_winget()
    {
        _store.Add("Microsoft.BingNews");
        var s = _engine.Apply(AppRemovalPlanner.Plan([StoreApp("Microsoft.BingNews")]), Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        Assert.Empty(_store.Packages);
        Assert.Equal(["remove Microsoft.BingNews_1.0.0.0_x64__8wekyb3d8bbwe", "deprovision Microsoft.BingNews_8wekyb3d8bbwe"], _store.Calls);

        // Undo: winget installs it again (simulated by the fake runner putting it back).
        _runner.OnRun = (_, args) =>
        {
            _store.Add("Microsoft.BingNews", provisioned: false);
            return new ProcessResult(0, "", false);
        };
        var undo = _engine.UndoSession(s.Id);

        Assert.True(undo.AllOk, string.Join(" ", undo.Problems));
        var run = Assert.Single(_runner.Runs);
        Assert.Equal(_wingetPath, run.File);
        Assert.Equal(["install", "--id", "9WZDNCRFHVFW", "--source", "msstore", "--exact",
            "--accept-source-agreements", "--accept-package-agreements", "--silent", "--disable-interactivity"], run.Args);
    }

    [Fact]
    public void Store_app_only_provisioned_is_just_deprovisioned()
    {
        _store.Add("Microsoft.BingNews", forUser: false, provisioned: true);
        var s = _engine.Apply(AppRemovalPlanner.Plan([StoreApp("Microsoft.BingNews")]), Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        Assert.Equal(["deprovision Microsoft.BingNews_8wekyb3d8bbwe"], _store.Calls);
    }

    [Fact]
    public void Failed_store_removal_does_not_trigger_a_reinstall()
    {
        _store.Add("Microsoft.BingNews");
        _store.FailRemove = true;
        var s = _engine.Apply(AppRemovalPlanner.Plan([StoreApp("Microsoft.BingNews")]), Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Failed, s.Entries.Single().Status);
        Assert.Contains("0x80073CFA", s.Entries.Single().Error);
        Assert.Empty(_runner.Runs);
    }

    [Fact]
    public void Dry_run_changes_nothing()
    {
        _store.Add("Microsoft.BingNews");
        var s = _engine.Apply(AppRemovalPlanner.Plan([StoreApp("Microsoft.BingNews")]), Options(dryRun: true), new RestorePointRecord());

        Assert.Equal(EntryStatus.DryRun, s.Entries.Single().Status);
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public void Protected_store_app_is_blocked_even_if_planned_directly()
    {
        _store.Add("Microsoft.WindowsStore");
        var app = _store.Find("Microsoft.WindowsStore_8wekyb3d8bbwe")!;
        var change = new PlannedChange(StorePackageHandler.KindName, StorePackageHandler.TargetFor(app, null),
            StorePackageHandler.Removed(), "Remove Store", "");

        var s = _engine.Apply([change], Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Blocked, s.Entries.Single().Status);
        Assert.Empty(_store.Calls);
    }

    [Fact]
    public void Program_uninstaller_runs_visibly_and_success_is_checked_in_the_registry()
    {
        var app = ProgramApp(@"MsiExec.exe /I{12345678-1234-1234-1234-123456789ABC}");
        _runner.OnRun = (_, _) =>
        {
            _reg.DeleteValue(RegistryRoot.LocalMachine, Key, "DisplayName");
            _reg.DeleteValue(RegistryRoot.LocalMachine, Key, "UninstallString");
            _reg.DeleteKeyIfEmpty(RegistryRoot.LocalMachine, Key);
            return new ProcessResult(0, "", false);
        };

        var s = _engine.Apply(AppRemovalPlanner.Plan([app]), Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        var run = Assert.Single(_runner.Runs);
        Assert.True(run.Shown);
        Assert.EndsWith("msiexec.exe", run.File, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["/x", "{12345678-1234-1234-1234-123456789ABC}"], run.Args);
        Assert.False(s.Entries.Single().CanUndo);
    }

    [Fact]
    public void Cancelled_uninstaller_is_reported_and_nothing_is_reinstalled()
    {
        var app = ProgramApp(@"MsiExec.exe /X{12345678-1234-1234-1234-123456789ABC}", wingetId: "Bloat.Suite");
        _runner.OnRun = (_, _) => new ProcessResult(1602, "", false); // user cancelled, still installed

        var s = _engine.Apply(AppRemovalPlanner.Plan([app]), Options(), new RestorePointRecord());

        Assert.Equal(EntryStatus.Failed, s.Entries.Single().Status);
        Assert.Contains("cancelled", s.Entries.Single().Error);
        Assert.Single(_runner.Runs); // only the uninstaller, no winget
    }

    [Theory]
    [InlineData("MsiExec.exe /I{12345678-1234-1234-1234-123456789ABC}", "/x")]
    [InlineData("\"C:\\Windows\\System32\\msiexec.exe\" /X {12345678-1234-1234-1234-123456789ABC} /qn", "/x")]
    public void Msi_uninstall_strings_always_become_interactive_uninstalls(string raw, string first)
    {
        var cmd = UninstallCommand.Parse(raw)!;
        Assert.EndsWith("msiexec.exe", cmd.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([first, "{12345678-1234-1234-1234-123456789ABC}"], cmd.Arguments);
    }

    [Fact]
    public void Quoted_and_unquoted_exe_paths_are_split_without_a_shell()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows path rules");
        var quoted = UninstallCommand.Parse("\"C:\\Program Files\\Bloat\\uninst.exe\" /S --mode \"full clean\"")!;
        Assert.Equal(@"C:\Program Files\Bloat\uninst.exe", quoted.FileName);
        Assert.Equal(["/S", "--mode", "full clean"], quoted.Arguments);

        var bare = UninstallCommand.Parse(@"C:\Program Files\Bloat\uninst.exe /S")!;
        Assert.Equal(@"C:\Program Files\Bloat\uninst.exe", bare.FileName);
        Assert.Equal(["/S"], bare.Arguments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("rundll32 something")]
    [InlineData("uninst.exe /S")] // relative path: refused
    [InlineData("\"C:\\unterminated.exe /S")]
    public void Odd_uninstall_strings_are_refused(string raw) =>
        Assert.Null(UninstallCommand.Parse(raw));

    [Fact]
    public void Split_args_handles_quotes_and_extra_spaces() =>
        Assert.Equal(["/a", "b c", "d"], UninstallCommand.SplitArgs("  /a   \"b c\"  d "));

    [Theory]
    [InlineData("9WZDNCRFHVFW", true)]
    [InlineData("Microsoft.PowerToys", true)]
    [InlineData("x & calc", false)]
    [InlineData("a;b", false)]
    [InlineData("", false)]
    public void Winget_ids_are_checked_before_use(string id, bool ok) =>
        Assert.Equal(ok, Winget.LooksLikeId(id));
}
