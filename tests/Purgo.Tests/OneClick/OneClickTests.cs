using Purgo.Core.Apps;
using Purgo.Core.Journal;
using Purgo.Core.OneClick;
using Purgo.Core.Platform;
using Purgo.Core.Privacy;
using Purgo.Core.Settings;
using Purgo.Core.Startup;

namespace Purgo.Tests.OneClick;

public class OneClickTests
{
    private static ScannedApp App(string id, RiskLevel risk, bool n, bool u, AppSource src = AppSource.Store) =>
        new(new InstalledApp { Source = src, Id = id, DisplayName = id, FamilyName = id + "_x", FullName = id + "_1_x" },
            new CatalogEntry { Id = id, Name = id, Risk = risk }, risk, n, u, risk == RiskLevel.Protected ? "kept" : null);

    private static TweakState Tweak(string id, TweakLevel level, bool done = false) =>
        new(new Tweak { Id = id, Name = id, Category = "C", IfChanged = "i", Level = level,
            Values = [new TweakValue { Root = RegistryRoot.CurrentUser, Key = @"Software\" + id, Name = "V", Data = 0 }] }, done, done ? 1 : 0);

    private static StartupEntry Startup(string name, bool enabled = true) => new()
    {
        Source = StartupSource.RunKey, Name = name, DisplayName = name, ForAllUsers = false,
        ApprovedRoot = RegistryRoot.CurrentUser, ApprovedKey = StartupScanner.Approved + @"\Run", Enabled = enabled,
    };

    private static readonly ScannedApp[] Apps =
    [
        App("Safe", RiskLevel.Safe, true, true),
        App("Junk", RiskLevel.ProbablyJunk, true, false),
        App("Mine", RiskLevel.YourCall, false, false),
        App("Store", RiskLevel.Protected, false, false),
        App("McAfee", RiskLevel.ProbablyJunk, true, false, AppSource.Program),
    ];

    private static readonly TweakState[] Tweaks =
    [
        Tweak("rec", TweakLevel.Recommended), Tweak("opt", TweakLevel.Optional), Tweak("yc", TweakLevel.YourCall),
        Tweak("done", TweakLevel.Recommended, done: true),
    ];

    private static readonly StartupEntry[] StartupList =
        [Startup("Spotify"), Startup("Discord"), Startup("OneDrive"), Startup("SecurityHealth"), Startup("MicrosoftEdgeAutoLaunch_1", enabled: false)];

    [Fact]
    public void New_pc_takes_safe_and_probably_junk_but_never_programs_your_call_or_protected()
    {
        var p = OneClickPlanner.Plan(PcPreset.NewPc, Apps, Tweaks, StartupList, StartupHints.LoadEmbedded());

        Assert.Equal(2, p.Apps);          // Safe + Junk store apps; McAfee is a program → Apps page only
        Assert.Equal(2, p.Settings);      // rec + opt; done skipped
        Assert.Equal(2, p.StartupApps);   // Spotify (safe) + Discord (optional)
        Assert.DoesNotContain(p.Changes, c => c.Title.Contains("Mine") || c.Title.Contains("Store") || c.Title.Contains("McAfee"));
        Assert.DoesNotContain(p.Changes, c => c.Title.Contains("OneDrive") || c.Title.Contains("SecurityHealth") || c.Title.Contains("Edge"));
    }

    [Fact]
    public void Used_pc_takes_only_the_safe_suggestions()
    {
        var p = OneClickPlanner.Plan(PcPreset.UsedPc, Apps, Tweaks, StartupList, StartupHints.LoadEmbedded());

        Assert.Equal(1, p.Apps);
        Assert.Equal(1, p.Settings);
        Assert.Equal(1, p.StartupApps);
        Assert.Contains(p.Changes, c => c.Title.Contains("Spotify"));
        Assert.DoesNotContain(p.Changes, c => c.Title.Contains("Discord"));
        Assert.Equal("1 app to remove, 1 privacy setting, 1 startup app to turn off", p.Summary);
    }

    [Fact]
    public void Nothing_to_do_says_so()
    {
        var p = OneClickPlanner.Plan(PcPreset.UsedPc, [], [Tweak("done", TweakLevel.Recommended, true)], [], StartupHints.Empty);
        Assert.True(p.IsEmpty);
        Assert.Contains("already clean", p.Summary);
    }

    [Fact]
    public void Report_lists_sessions_and_entries_with_status()
    {
        var s = new ChangeSession
        {
            Label = "Clean my PC", StartedAt = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero), WindowsBuild = 26100, AppVersion = "0.8.0-m6",
            Entries =
            [
                new JournalEntry { Group = "Apps", Title = "Remove Microsoft News", Status = EntryStatus.Applied, TargetText = "Store app Microsoft.BingNews" },
                new JournalEntry { Group = "Startup", Title = "Stop starting with Windows: Spotify", Status = EntryStatus.Undone },
                new JournalEntry { Group = "Apps", Title = "Remove Solitaire", Status = EntryStatus.Failed, Error = "Removal failed." },
            ],
        };
        var text = ReportWriter.Write([s], "0.8.0-m6", "Windows 11 Pro (build 26100)", s.StartedAt);

        Assert.Contains("Purgo report", text);
        Assert.Contains("1 change(s) still in place, 1 undone", text);
        Assert.Contains("[done] Remove Microsoft News", text);
        Assert.Contains("[undone] Stop starting with Windows: Spotify", text);
        Assert.Contains("Problem: Removal failed.", text);
    }

    [Fact]
    public void Empty_report_says_nothing_changed() =>
        Assert.Contains("hasn't changed anything", ReportWriter.Write([], "x", "Windows", DateTimeOffset.Now));
}

public class RestorePointTextTests
{
    [Fact]
    public void Yes_when_created() =>
        Assert.Equal("yes", Purgo.Core.OneClick.ReportWriter.RestorePointText(new Purgo.Core.Journal.RestorePointRecord { Created = true }));

    [Fact]
    public void No_gives_the_reason() =>
        Assert.Equal("no (System Protection is off on this PC)",
            Purgo.Core.OneClick.ReportWriter.RestorePointText(new Purgo.Core.Journal.RestorePointRecord { Message = "System Protection is off on this PC." }));

    [Fact]
    public void No_without_reason() =>
        Assert.Equal("no", Purgo.Core.OneClick.ReportWriter.RestorePointText(new Purgo.Core.Journal.RestorePointRecord()));
}
