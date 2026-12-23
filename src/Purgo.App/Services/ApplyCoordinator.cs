using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Views;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Logging;

namespace Purgo.App.Services;

/// <summary>
/// The one path every change in Purgo goes through:
/// preview (with the restore point choice) → restore point if chosen → apply → summary.
/// Each step that can go wrong explains itself and lets the person stop.
/// </summary>
public static class ApplyCoordinator
{
    /// <param name="canPick">Show a tick box on every change so the person can leave some out.</param>
    public static async Task<ChangeSession?> RunAsync(XamlRoot root, string label, IReadOnlyList<PlannedChange> plan, bool canPick = false)
    {
        var services = App.Services;
        var log = services.Log;
        var dryRun = services.Settings.DryRun;
        if (plan.Count == 0) return null;

        // 1. Preview. Purgo never turns System Protection on; if it's already on, the person chooses
        //    whether to make a restore point (ticked by default).
        var rps = services.RestorePoints;
        var protectionOn = false;
        if (!dryRun)
        {
            try { protectionOn = await Task.Run(rps.IsProtectionEnabled); }
            catch (Exception ex) { log.Warn("Couldn't check System Protection: " + ex.Message); }
        }

        var preview = new PreviewDialog(plan, dryRun, protectionOn, canPick) { XamlRoot = root };
        if (await preview.ShowAsync() != ContentDialogResult.Primary)
        {
            log.Info($"Preview for '{label}' cancelled.");
            return null;
        }
        var chosen = preview.SelectedPlan;
        if (chosen.Count == 0) return null;
        if (chosen.Count < plan.Count)
            log.Info($"'{label}': {plan.Count - chosen.Count} of {plan.Count} change(s) unticked in the preview.");
        plan = chosen;

        // 2. Restore point, only if the person left it ticked.
        var restorePoint = new RestorePointRecord { Description = "Purgo: " + label };
        if (!dryRun)
        {
            if (!protectionOn)
            {
                restorePoint.Message = "System Protection is off on this PC.";
                log.Info("System Protection is off; no restore point.");
            }
            else if (!preview.MakeRestorePoint)
            {
                restorePoint.Message = "you chose not to make one.";
                log.Info("Restore point unticked in the preview.");
            }
            else
            {
                var busy = new BusyDialog(root, "Getting ready");
                busy.Show("Saving a Windows restore point first. This can take a minute…");
                restorePoint = await Task.Run(() => rps.Create("Purgo: " + label));
                await busy.CloseAsync();
                if (!restorePoint.Created)
                    log.Warn("No restore point this session: " + restorePoint.Message);
            }
        }

        // 3. Apply
        var build = 0;
        try { build = services.VersionReader.Read().Build; } catch { /* informational only */ }

        var applying = new BusyDialog(root, dryRun ? "Running dry run" : "Making changes");
        applying.Show("Starting…");
        var progress = new Progress<(int Done, int Total, string Title)>(p =>
            applying.Update(p.Done < p.Total ? $"{p.Done + 1} of {p.Total}: {p.Title}" : "Finishing…"));
        ChangeSession session;
        try
        {
            session = await Task.Run(() => services.Engine.Apply(plan,
                new ApplyOptions(label, dryRun, build, AppInfo.Version), restorePoint, progress));
        }
        catch (Exception ex)
        {
            await applying.CloseAsync();
            log.Error("Apply session failed unexpectedly.", ex);
            await Dialogs.TellAsync(root, "Something went wrong",
                "Purgo hit an unexpected problem. Anything it changed before the problem is listed in the Undo Center. Details are in the log file.");
            return null;
        }
        await applying.CloseAsync();

        if (!dryRun)
        {
            services.Settings.LastSessionUtc = DateTimeOffset.UtcNow;
            if (build > 0) services.Settings.LastSeenBuild = build;
            services.SaveSettings();
        }

        // 4. Summary
        await Dialogs.TellAsync(root, dryRun ? "Dry run finished" : "Done", Summarise(session));
        return session;
    }

    public static string Summarise(ChangeSession s)
    {
        int Count(EntryStatus st) => s.Entries.Count(e => e.Status == st);
        var lines = new List<string>();
        if (s.DryRun)
        {
            lines.Add($"{Count(EntryStatus.DryRun)} change(s) would have been made. Nothing was changed.");
        }
        else
        {
            lines.Add($"{Count(EntryStatus.Applied)} change(s) made.");
        }
        if (Count(EntryStatus.AlreadySet) > 0) lines.Add($"{Count(EntryStatus.AlreadySet)} were already set the way you wanted, so they were left alone.");
        if (Count(EntryStatus.Failed) > 0) lines.Add($"{Count(EntryStatus.Failed)} didn't work. Purgo left those as they were.");
        if (Count(EntryStatus.Blocked) > 0) lines.Add($"{Count(EntryStatus.Blocked)} were skipped because they're protected.");
        if (!s.DryRun) lines.Add("\nYou can undo any of this from the Undo Center.");
        return string.Join("\n", lines);
    }
}
