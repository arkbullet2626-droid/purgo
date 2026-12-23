using System.Globalization;
using System.Text;
using Purgo.Core.Apps;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Privacy;
using Purgo.Core.Settings;
using Purgo.Core.Startup;

namespace Purgo.Core.OneClick;

public sealed record OneClickPlan(IReadOnlyList<PlannedChange> Changes, int Apps, int Settings, int StartupApps)
{
    public bool IsEmpty => Changes.Count == 0;

    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (Apps > 0) parts.Add(Apps == 1 ? "1 app to remove" : $"{Apps} apps to remove");
            if (Settings > 0) parts.Add(Settings == 1 ? "1 privacy setting" : $"{Settings} privacy settings");
            if (StartupApps > 0) parts.Add(StartupApps == 1 ? "1 startup app to turn off" : $"{StartupApps} startup apps to turn off");
            return parts.Count == 0 ? "Nothing to do. This PC is already clean." : string.Join(", ", parts);
        }
    }
}

/// <summary>
/// Builds "Clean my PC": the same suggestions each page makes for this kind of PC, in one plan.
/// Only silent changes are included. Regular programs (which open their own uninstallers) are left for the Apps page.
/// </summary>
public static class OneClickPlanner
{
    public static OneClickPlan Plan(PcPreset preset, IEnumerable<ScannedApp> apps, IEnumerable<TweakState> tweaks,
        IEnumerable<StartupEntry> startup, StartupHints hints)
    {
        var used = preset == PcPreset.UsedPc;

        var pickedApps = apps
            .Where(a => a.Risk != RiskLevel.Protected && a.App.Source == AppSource.Store)
            .Where(a => used ? a.SelectForUsedPc : a.SelectForNewPc)
            .ToList();

        var pickedTweaks = tweaks.Where(t => !t.IsDone && (used ? t.Tweak.SelectUsed : t.Tweak.SelectNew)).ToList();

        var pickedStartup = startup
            .Where(e => e.Enabled)
            .Select(e => (Entry: e, Hint: hints.Find(e)))
            .Where(x => x.Hint is not null && (used ? x.Hint.SuggestUsed : x.Hint.SuggestNew))
            .ToList();

        var changes = new List<PlannedChange>();
        changes.AddRange(AppRemovalPlanner.Plan(pickedApps));
        changes.AddRange(pickedTweaks.SelectMany(t => t.Tweak.Plan()));
        changes.AddRange(pickedStartup.Select(x => new PlannedChange(
            StartupApprovedHandler.KindName,
            StartupApprovedHandler.TargetFor(x.Entry),
            StartupApprovedHandler.Off(),
            "Stop starting with Windows: " + x.Entry.DisplayName,
            $"{x.Hint!.Hint} The app stays installed; you can open it any time.",
            Group: "Startup")));

        return new OneClickPlan(changes, pickedApps.Count, pickedTweaks.Count, pickedStartup.Count);
    }
}

/// <summary>A plain-text report of everything Purgo has done. Names and settings only; no personal data.</summary>
public static class ReportWriter
{
    public static string Write(IEnumerable<ChangeSession> sessions, string appVersion, string windowsText, DateTimeOffset now)
    {
        var sb = new StringBuilder();
        var list = sessions.OrderBy(s => s.StartedAt).ToList();
        sb.AppendLine("Purgo report");
        sb.AppendLine($"Made {now.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} with Purgo {appVersion} on {windowsText}");
        sb.AppendLine($"{list.Count} session(s), {list.Sum(s => s.Entries.Count(e => e.Status == EntryStatus.Applied))} change(s) still in place, "
                      + $"{list.Sum(s => s.Entries.Count(e => e.Status == EntryStatus.Undone))} undone.");
        sb.AppendLine();
        if (list.Count == 0)
        {
            sb.AppendLine("Purgo hasn't changed anything on this PC.");
            return sb.ToString();
        }
        foreach (var s in list)
        {
            sb.AppendLine(new string('=', 60));
            sb.AppendLine($"{s.Label}  ({s.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}){(s.DryRun ? "  [dry run, nothing changed]" : "")}");
            sb.AppendLine($"Windows build {s.WindowsBuild}, Purgo {s.AppVersion}, restore point: {RestorePointText(s.RestorePoint)}");
            foreach (var g in s.Entries.GroupBy(e => string.IsNullOrEmpty(e.Group) ? "Other" : e.Group))
            {
                sb.AppendLine($"  {g.Key}");
                foreach (var e in g)
                {
                    sb.AppendLine($"    [{StatusText(e)}] {e.Title}");
                    if (!string.IsNullOrEmpty(e.TargetText)) sb.AppendLine($"        {e.TargetText}");
                    if (!string.IsNullOrEmpty(e.Error)) sb.AppendLine($"        Problem: {e.Error}");
                }
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>"yes", or "no" plus the plain reason (System Protection off, you chose not to, or Windows' error).</summary>
    public static string RestorePointText(RestorePointRecord r)
    {
        if (r.Created) return "yes";
        return string.IsNullOrWhiteSpace(r.Message) ? "no" : $"no ({r.Message.TrimEnd('.')})";
    }

    private static string StatusText(JournalEntry e) => e.Status switch
    {
        EntryStatus.Applied => "done",
        EntryStatus.AlreadySet => "already set",
        EntryStatus.DryRun => "dry run",
        EntryStatus.Failed => "failed",
        EntryStatus.Blocked => "blocked",
        EntryStatus.Undone => "undone",
        _ => e.Status.ToString().ToLowerInvariant(),
    };
}
