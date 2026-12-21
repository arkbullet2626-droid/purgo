using Purgo.Core.Apps;
using Purgo.Core.Changes;
using Purgo.Core.FreshPc;
using Purgo.Core.Journal;
using Purgo.Core.Platform;
using Purgo.Tests.Fakes;

namespace Purgo.Tests.FreshPc;

public class FreshPcTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly FakeProcessRunner _runner = new();
    private readonly HashSet<string> _installed = new(StringComparer.OrdinalIgnoreCase);
    private readonly Winget _winget;

    public FreshPcTests()
    {
        var exe = Path.Combine(_dir.Path, "winget.exe");
        File.WriteAllText(exe, "");
        _winget = new Winget(_runner, exe);
        // A tiny fake winget: list/install/uninstall against a set.
        _runner.OnRun = (_, a) =>
        {
            var id = a[2];
            switch (a[0])
            {
                case "list": return _installed.Contains(id) ? new ProcessResult(0, $"Name Id\nX {id} 1.0", false) : new ProcessResult(unchecked((int)0x8A150014), "No installed package found", false);
                case "install": _installed.Add(id); return new ProcessResult(0, "", false);
                case "uninstall": _installed.Remove(id); return new ProcessResult(0, "", false);
                default: return new ProcessResult(1, "", false);
            }
        };
    }

    public void Dispose() => _dir.Dispose();

    private ChangeEngine Engine() => new(new ChangeHandlerSet([new WingetPackageHandler(_winget)]),
        new ChangeJournal(Path.Combine(_dir.Path, "journal")));

    private static FreshApp Vlc => new() { Id = "vlc", Name = "VLC", Category = "Music", Description = "Plays video.", WingetId = "VideoLAN.VLC" };
    private static FreshApp WhatsApp => new() { Id = "wa", Name = "WhatsApp", Category = "Chat", Description = "Chat.", StoreId = "9NKSQGP7F2NH" };
    private static ApplyOptions Opts => new("Install apps", false, 26100, "0.7.0");

    [Fact]
    public void Embedded_list_is_valid_and_has_no_duplicates()
    {
        var c = FreshPcCatalog.LoadEmbedded();
        Assert.True(c.Apps.Count >= 30);
        Assert.Equal(c.Apps.Count, c.Apps.Select(a => a.PackageId.ToLowerInvariant()).Distinct().Count());
        Assert.All(c.Apps, a => Assert.False(string.IsNullOrWhiteSpace(a.Description), a.Id));
    }

    [Theory]
    [InlineData("""{ "apps": [ { "id": "x", "name": "X" } ] }""")]
    [InlineData("""{ "apps": [ { "id": "x", "name": "X", "wingetId": "A.B", "storeId": "9ABC" } ] }""")]
    [InlineData("""{ "apps": [ { "id": "x", "name": "X", "wingetId": "A.B & calc" } ] }""")]
    public void Bad_entries_are_refused(string json) =>
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => FreshPcCatalog.Parse(json));

    [Fact]
    public void Install_then_undo_uninstalls_with_fixed_arguments()
    {
        var engine = Engine();
        var s = engine.Apply([Vlc.Plan()], Opts, new RestorePointRecord());

        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        Assert.Contains("VideoLAN.VLC", _installed);
        var install = _runner.Runs.Single(r => r.Args[0] == "install");
        Assert.Equal(["install", "--id", "VideoLAN.VLC", "--source", "winget", "--exact",
            "--accept-source-agreements", "--accept-package-agreements", "--silent", "--disable-interactivity"], install.Args);

        Assert.True(engine.UndoSession(s.Id).AllOk);
        Assert.DoesNotContain("VideoLAN.VLC", _installed);
        Assert.Contains(_runner.Runs, r => r.Args[0] == "uninstall" && r.Args[4] == "winget");
    }

    [Fact]
    public void Store_apps_use_the_msstore_source()
    {
        Engine().Apply([WhatsApp.Plan()], Opts, new RestorePointRecord());
        Assert.Contains(_runner.Runs, r => r.Args[0] == "install" && r.Args[2] == "9NKSQGP7F2NH" && r.Args[4] == "msstore");
    }

    [Fact]
    public void Already_installed_apps_are_skipped_and_never_uninstalled_on_undo()
    {
        _installed.Add("VideoLAN.VLC");
        var engine = Engine();
        var s = engine.Apply([Vlc.Plan()], Opts, new RestorePointRecord());

        Assert.Equal(EntryStatus.AlreadySet, s.Entries.Single().Status);
        engine.UndoSession(s.Id);
        Assert.Contains("VideoLAN.VLC", _installed);
        Assert.DoesNotContain(_runner.Runs, r => r.Args[0] is "install" or "uninstall");
    }

    [Fact]
    public void Failed_install_is_reported_and_not_rolled_back()
    {
        _runner.OnRun = (_, a) => a[0] == "list" ? new ProcessResult(1, "", false) : new ProcessResult(unchecked((int)0x8A150011), "", false);
        var s = Engine().Apply([Vlc.Plan()], Opts, new RestorePointRecord());

        Assert.Equal(EntryStatus.Failed, s.Entries.Single().Status);
        Assert.Contains("0x8A150011", s.Entries.Single().Error);
        Assert.DoesNotContain(_runner.Runs, r => r.Args[0] == "uninstall");
    }

    [Fact]
    public void Export_parsing_reads_every_package_id()
    {
        var ids = Winget.ParseExport("""
            { "Sources": [
              { "SourceDetails": { "Name": "winget" }, "Packages": [ { "PackageIdentifier": "Mozilla.Firefox" }, { "PackageIdentifier": "7zip.7zip" } ] },
              { "SourceDetails": { "Name": "msstore" }, "Packages": [ { "PackageIdentifier": "9NKSQGP7F2NH" } ] }
            ] }
            """);
        Assert.Equal(3, ids.Count);
        Assert.Contains("mozilla.firefox", ids);
    }
}
