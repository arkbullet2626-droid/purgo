using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Views;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Logging;

namespace Purgo.App.Services;

/// <summary>
/// The one path every change in Purgo goes through:
/// preview → (turn on System Protection?) → restore point → apply → summary.
/// Each step that can go wrong explains itself and lets the person stop.
/// </summary>
public static class ApplyCoordinator
{
    public static async Task<ChangeSession?> RunAsync(XamlRoot root, string label, IReadOnlyList<PlannedChange> plan)
    {
        var services = App.Services;
        var log = services.Log;
        var dryRun = services.Settings.DryRun;
        if (plan.Count == 0) return null;

        // 1. Preview
        var preview = new PreviewDialog(plan, dryRun) { XamlRoot = root };
        if (await preview.ShowAsync() != ContentDialogResult.Primary)
        {
            log.Info($"Preview for '{label}' cancelled.");
            return null;
        }

        // 2. Restore point
        var restorePoint = new RestorePointRecord { Description = "Purgo: " + label };
        if (!dryRun)
        {
            var rps = services.RestorePoints;
            var protectionOn = await Task.Run(rps.IsProtectionEnabled);
            if (!protectionOn)
            {
                var choice = await Dialogs.AskAsync(root,
                    "System Protection is turned off",
                    "System Protection is the Windows feature that saves restore points: snapshots of your system settings you can go back to if something goes wrong. " +
                    $"It's off for drive {rps.SystemDrive}, so Windows can't make one right now.\n\n" +
                    $"Purgo recommends turning it on. It uses up to {Core.RestorePoints.RestorePointService.DefaultMaxSizePercent}% of the drive and doesn't touch your personal files.\n\n" +
                    "Without it, Purgo can still undo each change itself from the Undo Center.",
                    primary: "Turn on and continue",
                    secondary: "Continue without a restore point",
                    close: "Cancel",
                    defaultButton: ContentDialogButton.Primary);

                if (choice == ContentDialogResult.None) return null;
                if (choice == ContentDialogResult.Primary)
                {
                    var busyEnable = new BusyDialog(root, "Turning on System Protection");
                    busyEnable.Show("This usually takes a few seconds…");
                    var error = await Task.Run(() => rps.EnableProtection());
                    await busyEnable.CloseAsync();
                    if (error is not null)
                    {
                        var go = await Dialogs.AskAsync(root, "Couldn't turn on System Protection",
                            error + "\n\nYou can still continue. Purgo will undo each change itself if you need it to.",
                            primary: "Continue anyway", close: "Cancel");
                        if (go != ContentDialogResult.Primary) return null;
                        restorePoint.Message = error;
                    }
                    else
                    {
                        protectionOn = true;
                    }
                }
                else
                {
                    restorePoint.Message = "You chose to continue without a restore point.";
                }
            }

            if (protectionOn)
            {
                var busy = new BusyDialog(root, "Creating a restore point");
                busy.Show("Windows is saving a restore point. This can take a minute…");
                restorePoint = await Task.Run(() => rps.Create("Purgo: " + label));
                await busy.CloseAsync();

                if (!restorePoint.Created)
                {
                    var go = await Dialogs.AskAsync(root, "No restore point was made",
                        (restorePoint.Message ?? "Windows couldn't create a restore point.") +
                        "\n\nYou can still continue: Purgo records every change and can put each one back from the Undo Center.",
                        primary: "Continue anyway", close: "Cancel");
                    if (go != ContentDialogResult.Primary) return null;
                }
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
            if (s.RestorePoint.Created) lines.Add("A restore point was created first.");
        }
        if (Count(EntryStatus.AlreadySet) > 0) lines.Add($"{Count(EntryStatus.AlreadySet)} were already set the way you wanted, so they were left alone.");
        if (Count(EntryStatus.Failed) > 0) lines.Add($"{Count(EntryStatus.Failed)} didn't work. Purgo left those as they were.");
        if (Count(EntryStatus.Blocked) > 0) lines.Add($"{Count(EntryStatus.Blocked)} were skipped because they're protected.");
        if (!s.DryRun) lines.Add("\nYou can undo any of this from the Undo Center.");
        return string.Join("\n", lines);
    }
}
