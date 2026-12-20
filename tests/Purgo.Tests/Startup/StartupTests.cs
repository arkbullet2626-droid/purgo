using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Platform;
using Purgo.Core.Startup;
using Purgo.Tests.Fakes;

namespace Purgo.Tests.Startup;

public class StartupTests : IDisposable
{
    private const string UserRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string MachineRun = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

    private readonly TempDir _dir = new();
    private readonly FakeRegistry _reg = new();
    private readonly FakeFolders _folders = new();
    public void Dispose() => _dir.Dispose();

    private sealed class FakeFolders : IStartupFolders
    {
        public List<string> User { get; } = [];
        public List<string> Common { get; } = [];
        public IReadOnlyList<string> UserFiles() => User;
        public IReadOnlyList<string> CommonFiles() => Common;
    }

    private StartupScanner Scanner => new(_reg, _folders);

    private ChangeEngine Engine() => new(new ChangeHandlerSet([new StartupApprovedHandler(_reg, () => new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero))]),
        new ChangeJournal(Path.Combine(_dir.Path, "journal")));

    private static readonly byte[] OffFlag = [3, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8];

    [Fact]
    public void Scanner_reads_all_run_keys_and_startup_folders_with_their_flags()
    {
        _reg.With(RegistryRoot.CurrentUser, UserRun, "Spotify", @"""C:\Users\x\Spotify.exe"" /minimized")
            .With(RegistryRoot.LocalMachine, MachineRun, "SecurityHealth", @"%windir%\system32\SecurityHealthSystray.exe")
            .With(RegistryRoot.LocalMachine, Run32, "OldThing", @"C:\old.exe")
            .With(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Spotify", OffFlag, RegValueKind.Binary);
        _folders.User.Add("Discord.lnk");
        _folders.Common.Add("Helper.lnk");

        var list = Scanner.Scan();

        Assert.Equal(5, list.Count);
        Assert.False(list.Single(e => e.Name == "Spotify").Enabled);
        Assert.True(list.Single(e => e.Name == "SecurityHealth").Enabled);
        Assert.Equal(StartupScanner.Approved + @"\Run32", list.Single(e => e.Name == "OldThing").ApprovedKey);
        var discord = list.Single(e => e.Name == "Discord.lnk");
        Assert.Equal("Discord", discord.DisplayName);
        Assert.Equal(StartupScanner.Approved + @"\StartupFolder", discord.ApprovedKey);
        Assert.Equal(RegistryRoot.CurrentUser, discord.ApprovedRoot);
        Assert.Equal(RegistryRoot.LocalMachine, list.Single(e => e.Name == "Helper.lnk").ApprovedRoot);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(new byte[] { 2, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 3, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 7, 0, 0, 0 }, false)]
    public void Flag_meaning_matches_task_manager(byte[]? flag, bool enabled) =>
        Assert.Equal(enabled, StartupApprovedHandler.IsEnabled(flag));

    [Fact]
    public void Turning_off_writes_a_flag_and_never_touches_the_run_entry_and_undo_removes_the_flag()
    {
        _reg.With(RegistryRoot.CurrentUser, UserRun, "Teams", @"C:\teams.exe");
        var entry = Scanner.Scan().Single();
        var engine = Engine();

        var s = engine.Apply([new PlannedChange(StartupApprovedHandler.KindName, StartupApprovedHandler.TargetFor(entry),
            StartupApprovedHandler.Off(), "off", "")], new ApplyOptions("Startup apps", false, 26100, "0.6.0"), new RestorePointRecord());

        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        var flag = (byte[])_reg.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Teams").Data!;
        Assert.Equal(12, flag.Length);
        Assert.Equal(3, flag[0]);
        Assert.NotEqual(0L, BitConverter.ToInt64(flag, 4));
        Assert.Equal(@"C:\teams.exe", _reg.GetString(RegistryRoot.CurrentUser, UserRun, "Teams"));
        Assert.False(Scanner.Scan().Single().Enabled);

        Assert.True(engine.UndoSession(s.Id).AllOk);
        Assert.False(_reg.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Teams").Exists);
        Assert.True(Scanner.Scan().Single().Enabled);
    }

    [Fact]
    public void Turning_on_something_task_manager_turned_off_and_undo_restores_the_exact_old_flag()
    {
        _reg.With(RegistryRoot.CurrentUser, UserRun, "Steam", @"C:\steam.exe")
            .With(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Steam", OffFlag, RegValueKind.Binary);
        var entry = Scanner.Scan().Single();
        var engine = Engine();

        var s = engine.Apply([new PlannedChange(StartupApprovedHandler.KindName, StartupApprovedHandler.TargetFor(entry),
            StartupApprovedHandler.On(), "on", "")], new ApplyOptions("Startup apps", false, 26100, "0.6.0"), new RestorePointRecord());
        Assert.Equal(EntryStatus.Applied, s.Entries.Single().Status);
        Assert.Equal(2, ((byte[])_reg.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Steam").Data!)[0]);

        Assert.True(engine.UndoSession(s.Id).AllOk);
        Assert.Equal(OffFlag, (byte[])_reg.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Steam").Data!);
    }

    [Fact]
    public void Something_already_off_is_left_alone()
    {
        _reg.With(RegistryRoot.CurrentUser, UserRun, "Zoom", @"C:\zoom.exe")
            .With(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Zoom", OffFlag, RegValueKind.Binary);
        var s = Engine().Apply([new PlannedChange(StartupApprovedHandler.KindName, StartupApprovedHandler.TargetFor(Scanner.Scan().Single()),
            StartupApprovedHandler.Off(), "off", "")], new ApplyOptions("x", false, 0, "0.6.0"), new RestorePointRecord());
        Assert.Equal(EntryStatus.AlreadySet, s.Entries.Single().Status);
        Assert.Equal(OffFlag, (byte[])_reg.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", "Zoom").Data!);
    }

    private static StartupEntry Entry(string name, string cmd = "") => new()
    {
        Source = StartupSource.RunKey, Name = name, DisplayName = name, Command = cmd, ForAllUsers = false,
        ApprovedRoot = RegistryRoot.CurrentUser, ApprovedKey = "k", Enabled = true,
    };

    [Theory]
    [InlineData("SecurityHealth", "", StartupLevel.Keep)]
    [InlineData("RtkAudUService", "", StartupLevel.Keep)]
    [InlineData("ctfmon", "", StartupLevel.Keep)]
    [InlineData("MicrosoftEdgeAutoLaunch_ABC123", "", StartupLevel.Safe)]
    [InlineData("Spotify", "", StartupLevel.Safe)]
    [InlineData("Discord", "", StartupLevel.Optional)]
    [InlineData("Steam", "", StartupLevel.Optional)]
    [InlineData("OneDrive", "", StartupLevel.YourCall)]
    [InlineData("Some Helper", @"C:\Program Files\McAfee\mc.exe", StartupLevel.Keep)]
    public void Hints_match_by_name_or_command(string name, string cmd, StartupLevel level) =>
        Assert.Equal(level, StartupHints.LoadEmbedded().Find(Entry(name, cmd))?.Level);

    [Theory]
    [InlineData("TimeSync")]
    [InlineData("Melanie's app")]
    [InlineData("Unknown Thing")]
    public void Ordinary_words_dont_trip_the_keep_list(string name) =>
        Assert.NotEqual(StartupLevel.Keep, StartupHints.LoadEmbedded().Find(Entry(name))?.Level ?? StartupLevel.YourCall);

    [Fact]
    public void Suggestions_follow_the_new_and_used_rules()
    {
        foreach (var h in StartupHints.LoadEmbedded().Hints)
        {
            if (h.SuggestUsed) Assert.Equal(StartupLevel.Safe, h.Level);
            if (h.Level is StartupLevel.Keep or StartupLevel.YourCall) Assert.False(h.SuggestNew, h.Id);
        }
    }
}
