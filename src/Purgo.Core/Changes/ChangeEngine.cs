using Purgo.Core.Journal;
using Purgo.Core.Logging;

namespace Purgo.Core.Changes;

public sealed record ApplyOptions(string Label, bool DryRun, int WindowsBuild, string AppVersion);

/// <summary>Result of an undo request, in plain English for the UI.</summary>
public sealed record UndoResult(int Undone, int Failed, int Skipped, IReadOnlyList<string> Problems)
{
    public bool AllOk => Failed == 0;
}

/// <summary>
/// Applies a confirmed plan and undoes it later, writing every step to the <see cref="ChangeJournal"/>.
/// The restore point is created by the caller beforehand (it may need to ask the person questions) and passed in.
/// </summary>
public sealed class ChangeEngine
{
    private readonly ChangeHandlerSet _handlers;
    private readonly ChangeJournal _journal;
    private readonly IChangeGuard _guard;
    private readonly ILog _log;
    private readonly Func<DateTimeOffset> _clock;

    public ChangeEngine(ChangeHandlerSet handlers, ChangeJournal journal, IChangeGuard? guard = null,
        ILog? log = null, Func<DateTimeOffset>? clock = null)
    {
        _handlers = handlers;
        _journal = journal;
        _guard = guard ?? AllowAllGuard.Instance;
        _log = log ?? NullLog.Instance;
        _clock = clock ?? (() => DateTimeOffset.Now);
    }

    public ChangeSession Apply(IReadOnlyList<PlannedChange> plan, ApplyOptions options, RestorePointRecord restorePoint,
        IProgress<(int Done, int Total, string Title)>? progress = null, CancellationToken cancellationToken = default)
    {
        var session = new ChangeSession
        {
            Label = options.Label,
            StartedAt = _clock(),
            DryRun = options.DryRun,
            WindowsBuild = options.WindowsBuild,
            AppVersion = options.AppVersion,
            Status = SessionStatus.InProgress,
            RestorePoint = restorePoint,
        };
        _journal.Save(session);
        _log.Info($"Session {session.Id} started: {plan.Count} change(s), dryRun={options.DryRun}, restorePoint={restorePoint.Created}.");

        var done = 0;
        foreach (var change in plan)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                _log.Warn("Session stopped before all changes were applied.");
                break;
            }
            progress?.Report((done, plan.Count, change.Title));
            session.Entries.Add(ApplyOne(change, options.DryRun));
            _journal.Save(session); // after every change, so a crash never loses a record
            done++;
        }
        progress?.Report((done, plan.Count, ""));

        session.FinishedAt = _clock();
        session.Status = session.Entries.Any(e => e.Status is EntryStatus.Failed or EntryStatus.Blocked)
            || done < plan.Count
            ? SessionStatus.CompletedWithErrors
            : SessionStatus.Completed;
        _journal.Save(session);
        _log.Info($"Session {session.Id} finished: {session.Status}.");
        return session;
    }

    private JournalEntry ApplyOne(PlannedChange change, bool dryRun)
    {
        var entry = new JournalEntry
        {
            Timestamp = _clock(),
            Kind = change.Kind,
            Group = change.Group,
            Title = change.Title,
            Description = change.Description,
            Target = change.Target.DeepClone().AsObject(),
            Desired = change.Desired.DeepClone().AsObject(),
            CanUndo = change.CanUndo,
            CannotUndoReason = change.CannotUndoReason,
        };

        var blocked = _guard.Check(change);
        if (blocked is not null)
        {
            entry.Status = EntryStatus.Blocked;
            entry.Error = blocked;
            _log.Warn($"Blocked a protected change ({change.Kind}): {blocked}");
            return entry;
        }

        IChangeHandler handler;
        try
        {
            handler = _handlers.Get(change.Kind);
            entry.TargetText = handler.DescribeTarget(change.Target);
            entry.Before = handler.Detect(change.Target);
        }
        catch (Exception ex)
        {
            entry.Status = EntryStatus.Failed;
            entry.Error = "Purgo couldn't read the current setting, so it didn't change anything.";
            _log.Error($"Detect failed for {change.Kind}.", ex);
            return entry;
        }

        if (handler.StatesMatch(change.Desired, entry.Before))
        {
            entry.Status = EntryStatus.AlreadySet;
            entry.After = entry.Before.DeepClone().AsObject();
            _log.Info($"Already set: {entry.TargetText}");
            return entry;
        }

        if (dryRun)
        {
            entry.Status = EntryStatus.DryRun;
            _log.Info($"[dry run] Would change {entry.TargetText}: {entry.Before.ToJsonString()} -> {change.Desired.ToJsonString()}");
            return entry;
        }

        try
        {
            handler.Write(change.Target, change.Desired);
            entry.After = handler.Detect(change.Target);
            if (handler.StatesMatch(change.Desired, entry.After))
            {
                entry.Status = EntryStatus.Applied;
                _log.Info($"Changed {entry.TargetText}");
            }
            else
            {
                // Something (Windows, policy, another app) didn't let the change stick.
                entry.Status = EntryStatus.Failed;
                entry.Error = "The change didn't stick. If an uninstaller opened, it may have been cancelled; otherwise Windows or another app may be controlling this.";
                TryRestore(handler, entry);
            }
        }
        catch (Exception ex)
        {
            entry.Status = EntryStatus.Failed;
            entry.Error = "This change didn't work: " + ex.Message;
            _log.Error($"Apply failed for {entry.TargetText}.", ex);
            TryRestore(handler, entry);
        }
        return entry;
    }

    /// <summary>After a failed apply, put back the before-state so nothing is left half-changed.</summary>
    private void TryRestore(IChangeHandler handler, JournalEntry entry)
    {
        if (entry.Before is null || !handler.RestoreAfterFailedApply) return;
        try
        {
            handler.Write(entry.Target, entry.Before);
            entry.After = handler.Detect(entry.Target);
        }
        catch (Exception ex)
        {
            _log.Error($"Could not restore {entry.TargetText} after a failed change.", ex);
        }
    }

    // ------------------------------------------------------------------ Undo

    /// <summary>Undoes one change.</summary>
    public UndoResult UndoEntry(Guid sessionId, Guid entryId)
    {
        var session = _journal.Load(sessionId) ?? throw new InvalidOperationException("That session is no longer in the journal.");
        var entry = session.Entries.FirstOrDefault(e => e.Id == entryId) ?? throw new InvalidOperationException("That change is no longer in the journal.");
        var result = UndoEntries(session, [entry]);
        return result;
    }

    /// <summary>Undoes every change in a session, newest first.</summary>
    public UndoResult UndoSession(Guid sessionId)
    {
        var session = _journal.Load(sessionId) ?? throw new InvalidOperationException("That session is no longer in the journal.");
        return UndoEntries(session, session.Entries.AsEnumerable().Reverse().ToList());
    }

    /// <summary>"Undo everything Purgo did": every session, newest first.</summary>
    public UndoResult UndoEverything()
    {
        int undone = 0, failed = 0, skipped = 0;
        var problems = new List<string>();
        foreach (var session in _journal.LoadAll()) // newest first
        {
            var r = UndoEntries(session, session.Entries.AsEnumerable().Reverse().ToList());
            undone += r.Undone; failed += r.Failed; skipped += r.Skipped;
            problems.AddRange(r.Problems);
        }
        return new UndoResult(undone, failed, skipped, problems);
    }

    private UndoResult UndoEntries(ChangeSession session, IReadOnlyList<JournalEntry> entries)
    {
        int undone = 0, failed = 0, skipped = 0;
        var problems = new List<string>();

        foreach (var entry in entries)
        {
            if (!entry.IsUndoable)
            {
                if (entry.Status == EntryStatus.Applied && !entry.CanUndo)
                    problems.Add($"\"{entry.Title}\" can't be undone automatically. {entry.CannotUndoReason}".Trim());
                skipped++;
                continue;
            }

            try
            {
                var handler = _handlers.Get(entry.Kind);
                var current = handler.Detect(entry.Target);
                if (entry.After is not null && !handler.StatesMatch(entry.After, current) && !handler.StatesMatch(entry.Before!, current))
                {
                    // Changed again since Purgo touched it (by Windows, the person or another app).
                    // Putting back the original is still what "undo" means, so go ahead, but log it.
                    _log.Warn($"{entry.TargetText} was changed by something else since Purgo changed it; restoring Purgo's before-state anyway.");
                }

                handler.Write(entry.Target, entry.Before!);
                var after = handler.Detect(entry.Target);
                if (!handler.StatesMatch(entry.Before!, after))
                    throw new InvalidOperationException("Windows didn't keep the original setting.");

                entry.Status = EntryStatus.Undone;
                entry.UndoneAt = _clock();
                entry.UndoError = null;
                undone++;
                _log.Info($"Undid {entry.TargetText}");
            }
            catch (Exception ex)
            {
                entry.UndoError = ex.Message;
                failed++;
                problems.Add($"\"{entry.Title}\" couldn't be undone: {ex.Message}");
                _log.Error($"Undo failed for {entry.TargetText}.", ex);
            }
            _journal.Save(session);
        }

        return new UndoResult(undone, failed, skipped, problems);
    }
}
