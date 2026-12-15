using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Platform;
using Purgo.Tests.Fakes;

namespace Purgo.Tests;

public class ChangeEngineTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly FakeRegistry _reg = new();
    private readonly ChangeJournal _journal;
    private readonly ChangeEngine _engine;

    public ChangeEngineTests()
    {
        _journal = new ChangeJournal(Path.Combine(_dir.Path, "journal"));
        _engine = new ChangeEngine(new ChangeHandlerSet([new RegistryValueHandler(_reg)]), _journal);
    }

    public void Dispose() => _dir.Dispose();

    private static ApplyOptions Options(bool dryRun = false) => new("Test", dryRun, 26100, "0.2.0");
    private static RestorePointRecord Rp() => new() { Attempted = true, Created = true, SequenceNumber = 11 };

    private static PlannedChange Set(string name, int value, RegistryRoot root = RegistryRoot.CurrentUser) =>
        RegistryValueHandler.Plan(root, @"Software\T", name, RegistryValueHandler.DWord(value), "Set " + name, "desc");

    private int? Read(string name) => _reg.GetInt(RegistryRoot.CurrentUser, @"Software\T", name);

    [Fact]
    public void Apply_records_before_and_after_and_journals_it()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 0);

        var s = _engine.Apply([Set("A", 1), Set("B", 2)], Options(), Rp());

        Assert.Equal(SessionStatus.Completed, s.Status);
        Assert.Equal(1, Read("A"));
        Assert.Equal(2, Read("B"));
        Assert.All(s.Entries, e => Assert.Equal(EntryStatus.Applied, e.Status));
        Assert.Equal(0, s.Entries[0].Before!["data"]!.GetValue<int>());
        Assert.False(s.Entries[1].Before!["exists"]!.GetValue<bool>());

        var reloaded = _journal.Load(s.Id)!;
        Assert.Equal(2, reloaded.Entries.Count);
        Assert.True(reloaded.RestorePoint.Created);
        Assert.Equal(26100, reloaded.WindowsBuild);
    }

    [Fact]
    public void Already_set_values_are_left_alone_and_not_undoable()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 1);
        var s = _engine.Apply([Set("A", 1)], Options(), Rp());
        Assert.Equal(EntryStatus.AlreadySet, s.Entries[0].Status);
        Assert.False(s.Entries[0].IsUndoable);
    }

    [Fact]
    public void Dry_run_changes_nothing_but_logs_the_plan()
    {
        var s = _engine.Apply([Set("A", 1)], Options(dryRun: true), new RestorePointRecord());

        Assert.Null(Read("A"));
        Assert.True(s.DryRun);
        Assert.Equal(EntryStatus.DryRun, s.Entries[0].Status);
        Assert.False(s.HasUndoableEntries);
    }

    [Fact]
    public void A_failing_change_is_recorded_and_the_rest_continue()
    {
        _reg.FailWritesTo = "Bad";
        var s = _engine.Apply([Set("Bad", 1), Set("Good", 1)], Options(), Rp());

        Assert.Equal(SessionStatus.CompletedWithErrors, s.Status);
        Assert.Equal(EntryStatus.Failed, s.Entries[0].Status);
        Assert.NotNull(s.Entries[0].Error);
        Assert.Equal(EntryStatus.Applied, s.Entries[1].Status);
    }

    [Fact]
    public void A_change_windows_does_not_keep_is_reported_as_failed()
    {
        _reg.IgnoreWritesTo = "Sticky";
        var s = _engine.Apply([Set("Sticky", 1)], Options(), Rp());
        Assert.Equal(EntryStatus.Failed, s.Entries[0].Status);
        Assert.Contains("didn't stick", s.Entries[0].Error);
    }

    [Fact]
    public void Guard_blocks_protected_changes()
    {
        var engine = new ChangeEngine(new ChangeHandlerSet([new RegistryValueHandler(_reg)]), _journal, new BlockName("A"));
        var s = engine.Apply([Set("A", 1), Set("B", 1)], Options(), Rp());

        Assert.Equal(EntryStatus.Blocked, s.Entries[0].Status);
        Assert.Null(Read("A"));
        Assert.Equal(1, Read("B"));
    }

    private sealed class BlockName(string name) : IChangeGuard
    {
        public string? Check(PlannedChange change) =>
            change.Target["name"]?.GetValue<string>() == name ? "Protected" : null;
    }

    [Fact]
    public void Undo_one_entry_restores_exactly_that_one()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 0);
        var s = _engine.Apply([Set("A", 1), Set("B", 1)], Options(), Rp());

        var r = _engine.UndoEntry(s.Id, s.Entries[0].Id);

        Assert.True(r.AllOk);
        Assert.Equal(0, Read("A"));
        Assert.Equal(1, Read("B"));
        var reloaded = _journal.Load(s.Id)!;
        Assert.Equal(EntryStatus.Undone, reloaded.Entries[0].Status);
        Assert.NotNull(reloaded.Entries[0].UndoneAt);
        Assert.Equal(EntryStatus.Applied, reloaded.Entries[1].Status);
    }

    [Fact]
    public void Undo_session_restores_everything_including_deleting_new_values()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 0);
        var s = _engine.Apply([Set("A", 1), Set("B", 1)], Options(), Rp());

        var r = _engine.UndoSession(s.Id);

        Assert.Equal(2, r.Undone);
        Assert.Equal(0, Read("A"));
        Assert.Null(Read("B"));
    }

    [Fact]
    public void Undoing_twice_is_harmless()
    {
        var s = _engine.Apply([Set("A", 1)], Options(), Rp());
        _engine.UndoSession(s.Id);
        var second = _engine.UndoSession(s.Id);
        Assert.Equal(0, second.Undone);
        Assert.Equal(1, second.Skipped);
    }

    [Fact]
    public void Two_sessions_on_the_same_value_undo_back_to_the_very_first_state()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 0);
        _engine.Apply([Set("A", 1)], Options(), Rp());
        _engine.Apply([Set("A", 2)], Options(), Rp());

        var r = _engine.UndoEverything();

        Assert.Equal(2, r.Undone);
        Assert.Equal(0, Read("A"));
    }

    [Fact]
    public void Undo_still_restores_when_something_else_changed_the_value_since()
    {
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 0);
        var s = _engine.Apply([Set("A", 1)], Options(), Rp());
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 7); // changed by someone else

        var r = _engine.UndoSession(s.Id);

        Assert.True(r.AllOk);
        Assert.Equal(0, Read("A"));
    }

    [Fact]
    public void Undo_failure_is_reported_and_entry_stays_undoable()
    {
        var s = _engine.Apply([Set("A", 1)], Options(), Rp());
        _reg.FailWritesTo = "A";

        var r = _engine.UndoSession(s.Id);

        Assert.Equal(1, r.Failed);
        Assert.Single(r.Problems);
        var e = _journal.Load(s.Id)!.Entries[0];
        Assert.True(e.IsUndoable);
        Assert.NotNull(e.UndoError);
    }

    [Fact]
    public void Changes_marked_not_undoable_are_explained_on_undo()
    {
        var change = Set("A", 1) with { CanUndo = false, CannotUndoReason = "Reinstall it from the Store." };
        var s = _engine.Apply([change], Options(), Rp());

        var r = _engine.UndoSession(s.Id);

        Assert.Equal(0, r.Undone);
        Assert.Contains("Reinstall it from the Store.", r.Problems.Single());
        Assert.Equal(1, Read("A"));
    }

    [Fact]
    public void Interrupted_sessions_are_marked_and_still_undoable()
    {
        var s = new ChangeSession { StartedAt = DateTimeOffset.Now, Status = SessionStatus.InProgress };
        s.Entries.Add(new JournalEntry
        {
            Timestamp = DateTimeOffset.Now,
            Kind = RegistryValueHandler.KindName,
            Target = RegistryValueHandler.TargetFor(RegistryRoot.CurrentUser, @"Software\T", "A"),
            Before = RegistryValueHandler.Deleted(),
            After = RegistryValueHandler.DWord(1),
            Status = EntryStatus.Applied,
        });
        _reg.With(RegistryRoot.CurrentUser, @"Software\T", "A", 1);
        _journal.Save(s);

        Assert.Equal(1, _journal.MarkInterruptedSessions());
        Assert.Equal(SessionStatus.Interrupted, _journal.Load(s.Id)!.Status);
        Assert.True(_engine.UndoSession(s.Id).AllOk);
        Assert.Null(Read("A"));
    }

    [Fact]
    public void Corrupt_journal_file_is_skipped_not_deleted()
    {
        _engine.Apply([Set("A", 1)], Options(), Rp());
        var bad = Path.Combine(_dir.Path, "journal", "session-deadbeef.json");
        File.WriteAllText(bad, "{ nope");

        var all = _journal.LoadAll();

        Assert.Single(all);
        Assert.True(File.Exists(bad));
    }

    [Fact]
    public void Sessions_list_newest_first()
    {
        var clockTimes = new Queue<DateTimeOffset>(Enumerable.Range(0, 20).Select(i => new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).AddHours(i)));
        var engine = new ChangeEngine(new ChangeHandlerSet([new RegistryValueHandler(_reg)]), _journal, clock: () => clockTimes.Dequeue());
        var first = engine.Apply([Set("A", 1)], Options(), Rp());
        var second = engine.Apply([Set("B", 1)], Options(), Rp());

        var all = _journal.LoadAll();
        Assert.Equal(second.Id, all[0].Id);
        Assert.Equal(first.Id, all[1].Id);
    }

    [Fact]
    public void Safety_test_plan_applies_and_undoes_cleanly()
    {
        var s = _engine.Apply(SafetyTest.Plan(), Options(), Rp());
        Assert.All(s.Entries, e => Assert.Equal(EntryStatus.Applied, e.Status));
        Assert.True(_reg.KeyExists(RegistryRoot.LocalMachine, SafetyTest.MachineKey));

        _engine.UndoSession(s.Id);

        Assert.False(_reg.KeyExists(RegistryRoot.CurrentUser, SafetyTest.UserKey));
        Assert.False(_reg.KeyExists(RegistryRoot.LocalMachine, SafetyTest.MachineKey));
    }
}
