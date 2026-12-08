using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Journal;
using Purgo.Core.Logging;

namespace Purgo.App.ViewModels;

public sealed class EntryItem
{
    public required Guid SessionId { get; init; }
    public required Guid EntryId { get; init; }
    public required string Title { get; init; }
    public required string Detail { get; init; }
    public required string StatusText { get; init; }
    public required bool CanUndo { get; init; }
    public string? Problem { get; init; }
    public bool HasProblem => !string.IsNullOrEmpty(Problem);
}

public sealed class SessionItem
{
    public required Guid SessionId { get; init; }
    public required string Title { get; init; }
    public required string WhenText { get; init; }
    public required string SummaryText { get; init; }
    public required string RestorePointText { get; init; }
    public required bool CanUndo { get; init; }
    public required IReadOnlyList<EntryItem> Entries { get; init; }
}

public sealed partial class UndoCenterViewModel : ObservableObject
{
    private readonly AppServices _services;

    public UndoCenterViewModel(AppServices services) => _services = services;

    public ObservableCollection<SessionItem> Sessions { get; } = [];

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; set; }
    [ObservableProperty] public partial bool HasSessions { get; set; }
    [ObservableProperty] public partial bool CanUndoEverything { get; set; }
    [ObservableProperty] public partial bool ProtectionOn { get; set; }
    [ObservableProperty] public partial bool ProtectionOff { get; set; }
    [ObservableProperty] public partial string ProtectionText { get; set; } = "Checking…";

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var (sessions, protection) = await Task.Run(() =>
                (_services.Journal.LoadAll(), _services.RestorePoints.IsProtectionEnabled()));

            ProtectionOn = protection;
            ProtectionOff = !protection;
            ProtectionText = protection
                ? $"On for drive {_services.RestorePoints.SystemDrive}. Purgo creates a restore point before every set of changes."
                : $"Off for drive {_services.RestorePoints.SystemDrive}. Windows can't make restore points until it's turned on. Purgo can still undo its own changes below.";

            Sessions.Clear();
            foreach (var s in sessions)
                Sessions.Add(ToItem(s));

            HasSessions = Sessions.Count > 0;
            IsEmpty = !HasSessions;
            CanUndoEverything = sessions.Any(s => s.HasUndoableEntries);
        }
        catch (Exception ex)
        {
            _services.Log.Error("Could not load the Undo Center.", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static SessionItem ToItem(ChangeSession s)
    {
        var applied = s.Entries.Count(e => e.Status is EntryStatus.Applied);
        var undone = s.Entries.Count(e => e.Status is EntryStatus.Undone);
        var parts = new List<string>();
        if (s.DryRun) parts.Add($"Dry run: {s.Entries.Count} change(s) checked, nothing changed");
        else
        {
            if (applied > 0) parts.Add($"{applied} active");
            if (undone > 0) parts.Add($"{undone} undone");
            var failed = s.Entries.Count(e => e.Status is EntryStatus.Failed or EntryStatus.Blocked);
            if (failed > 0) parts.Add($"{failed} didn't work");
            var already = s.Entries.Count(e => e.Status is EntryStatus.AlreadySet);
            if (already > 0) parts.Add($"{already} already set");
        }
        if (s.Status == SessionStatus.Interrupted) parts.Add("interrupted (Purgo closed part-way)");

        var rp = s.DryRun ? "No restore point (dry run)"
            : s.RestorePoint.Created ? "Restore point created"
            : "No restore point" + (string.IsNullOrEmpty(s.RestorePoint.Message) ? "" : ": " + s.RestorePoint.Message);

        return new SessionItem
        {
            SessionId = s.Id,
            Title = string.IsNullOrWhiteSpace(s.Label) ? "Changes" : s.Label,
            WhenText = s.StartedAt.ToLocalTime().ToString("dddd, MMMM d, yyyy 'at' h:mm tt", CultureInfo.CurrentCulture),
            SummaryText = parts.Count == 0 ? "No changes" : string.Join(" · ", parts),
            RestorePointText = rp,
            CanUndo = s.HasUndoableEntries,
            Entries = s.Entries.Select(e => new EntryItem
            {
                SessionId = s.Id,
                EntryId = e.Id,
                Title = e.Title,
                Detail = e.TargetText,
                StatusText = e.Status switch
                {
                    EntryStatus.Applied when !e.CanUndo => "Changed (can't be undone automatically)",
                    EntryStatus.Applied => "Changed",
                    EntryStatus.AlreadySet => "Already set",
                    EntryStatus.DryRun => "Dry run only",
                    EntryStatus.Failed => "Didn't work",
                    EntryStatus.Blocked => "Skipped (protected)",
                    EntryStatus.Undone => "Undone " + e.UndoneAt?.ToLocalTime().ToString("MMM d, h:mm tt", CultureInfo.CurrentCulture),
                    _ => e.Status.ToString(),
                },
                CanUndo = e.IsUndoable,
                Problem = e.UndoError is not null ? "Last undo failed: " + e.UndoError
                    : e.Status is EntryStatus.Failed or EntryStatus.Blocked ? e.Error
                    : null,
            }).ToList(),
        };
    }
}
