using Microsoft.UI.Xaml;
using Purgo.Core.Logging;
using Purgo.Core.OneClick;
using Purgo.Core.Settings;

namespace Purgo.App.Services;

/// <summary>"Clean my PC": looks at everything, then sends one combined plan through the usual preview.</summary>
public static class OneClickRunner
{
    /// <summary>Reads apps, privacy settings and startup apps (read-only) and builds the plan.</summary>
    public static OneClickPlan BuildPlan(AppServices s, PcPreset preset)
    {
        var build = 0;
        try { build = s.VersionReader.Read().Build; } catch { /* version-specific tweaks are then skipped */ }
        var apps = s.AppScanner.Scan().Apps;
        var tweaks = s.TweakScanner.Scan(build);
        var startup = s.StartupScanner.Scan();
        return OneClickPlanner.Plan(preset, apps, tweaks, startup, s.StartupHints);
    }

    public static async Task RunAsync(XamlRoot root)
    {
        var s = App.Services;
        var preset = s.Settings.DefaultPreset;
        if (preset == PcPreset.NotChosen)
        {
            if (await Dialogs.AskPresetAsync(root) is not { } chosen) return;
            preset = chosen;
        }

        var busy = new BusyDialog(root, "Looking at your PC");
        busy.Show("Checking apps, privacy settings and startup apps…");
        OneClickPlan plan;
        try
        {
            plan = await Task.Run(() => BuildPlan(s, preset));
        }
        catch (Exception ex)
        {
            await busy.CloseAsync();
            s.Log.Error("Building the one-click plan failed.", ex);
            await Dialogs.TellAsync(root, "Something went wrong", "Purgo couldn't finish looking at your PC. Details are in the log file.");
            return;
        }
        await busy.CloseAsync();

        if (plan.IsEmpty)
        {
            await Dialogs.TellAsync(root, "Nothing to clean",
                "Everything Purgo would suggest for this PC is already done. You can still look through the Apps, Privacy and Startup pages yourself.");
            return;
        }
        s.Log.Info($"One-click plan: {plan.Summary}.");
        await ApplyCoordinator.RunAsync(root, "Clean my PC", plan.Changes, canPick: true);
    }
}
