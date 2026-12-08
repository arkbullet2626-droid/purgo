using System.Text.Json.Nodes;

namespace Purgo.Core.Journal;

public enum EntryStatus
{
    /// <summary>Changed successfully.</summary>
    Applied,
    /// <summary>Was already in the wanted state, so nothing was changed (and there's nothing to undo).</summary>
    AlreadySet,
    /// <summary>Dry run: logged only, nothing changed.</summary>
    DryRun,
    /// <summary>The change failed; Purgo tried to leave it as it was.</summary>
    Failed,
    /// <summary>Refused because it would touch something protected.</summary>
    Blocked,
    /// <summary>Put back to how it was before.</summary>
    Undone,
}

public enum SessionStatus
{
    InProgress,
    Completed,
    CompletedWithErrors,
    /// <summary>Purgo closed or crashed mid-session. Entries already written are still undoable.</summary>
    Interrupted,
}

/// <summary>What happened with the restore point at the start of a session.</summary>
public sealed class RestorePointRecord
{
    public bool Attempted { get; set; }
    public bool Created { get; set; }
    public long? SequenceNumber { get; set; }
    public string Description { get; set; } = "";
    /// <summary>Plain-English explanation when it wasn't created.</summary>
    public string? Message { get; set; }
}

/// <summary>One change Purgo made (or tried to make), with everything needed to undo it later.</summary>
public sealed class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset Timestamp { get; set; }
    public string Kind { get; set; } = "";
    public string Group { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string TargetText { get; set; } = "";
    public JsonObject Target { get; set; } = new();
    public JsonObject? Before { get; set; }
    public JsonObject? Desired { get; set; }
    public JsonObject? After { get; set; }
    public bool CanUndo { get; set; } = true;
    public string? CannotUndoReason { get; set; }
    public EntryStatus Status { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset? UndoneAt { get; set; }
    public string? UndoError { get; set; }

    /// <summary>True when Undo is possible right now.</summary>
    public bool IsUndoable => Status == EntryStatus.Applied && CanUndo && Before is not null;
}

/// <summary>One apply session: everything confirmed from a single preview.</summary>
public sealed class ChangeSession
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Label { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public bool DryRun { get; set; }
    public int WindowsBuild { get; set; }
    public string AppVersion { get; set; } = "";
    public SessionStatus Status { get; set; }
    public RestorePointRecord RestorePoint { get; set; } = new();
    public List<JournalEntry> Entries { get; set; } = [];

    public bool HasUndoableEntries => Entries.Any(e => e.IsUndoable);
}
