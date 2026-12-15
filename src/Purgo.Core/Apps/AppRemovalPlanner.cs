using Purgo.Core.Changes;

namespace Purgo.Core.Apps;

/// <summary>Turns the apps someone ticked into changes the preview and engine understand.</summary>
public static class AppRemovalPlanner
{
    public static IReadOnlyList<PlannedChange> Plan(IEnumerable<ScannedApp> selected)
    {
        var plan = new List<PlannedChange>();
        foreach (var a in selected)
        {
            if (a.Risk == RiskLevel.Protected) continue; // belt and braces; the guard also refuses
            var reinstall = a.Entry?.Reinstall;
            if (a.App.Source == AppSource.Store)
            {
                var canUndo = reinstall?.StoreId is not null || reinstall?.WingetId is not null;
                var forWho = a.App.Provisioned
                    ? (a.App.InstalledForUser ? "Removed for your account, and Windows will stop adding it for new accounts on this PC."
                                              : "It isn't installed for you, but Windows adds it for new accounts. Purgo stops that.")
                    : "Removed for your account.";
                plan.Add(new PlannedChange(
                    StorePackageHandler.KindName,
                    StorePackageHandler.TargetFor(a.App, reinstall),
                    StorePackageHandler.Removed(),
                    "Remove " + a.Name,
                    $"{a.IfRemoved} {forWho}".Trim(),
                    CanUndo: canUndo,
                    CannotUndoReason: canUndo ? null : "Purgo can't reinstall this one by itself. You'd have to find it in the Microsoft Store.",
                    Group: "Apps"));
            }
            else
            {
                var canUndo = reinstall?.WingetId is not null || reinstall?.StoreId is not null;
                plan.Add(new PlannedChange(
                    ProgramHandler.KindName,
                    ProgramHandler.TargetFor(a.App, reinstall),
                    ProgramHandler.Removed(),
                    "Uninstall " + a.Name,
                    $"{a.IfRemoved} Its own uninstaller will open; follow its steps.".Trim(),
                    CanUndo: canUndo,
                    CannotUndoReason: canUndo ? null : "Programs can't be put back automatically. You'd need to download and install it again yourself.",
                    Group: "Apps"));
            }
        }
        // Store apps first (quick and silent), then programs (each opens its own uninstaller).
        return plan.OrderBy(p => p.Kind == ProgramHandler.KindName).ToList();
    }
}
