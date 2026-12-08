using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.Core.Changes;

namespace Purgo.App.Views;

/// <summary>
/// The preview every apply goes through (core principle 1): a plain-English list of exactly what will happen.
/// Cancel is the default button, so pressing Enter by accident never makes changes.
/// </summary>
public sealed partial class PreviewDialog : ContentDialog
{
    public PreviewDialog(IReadOnlyList<PlannedChange> plan, bool dryRun)
    {
        InitializeComponent();
        ChangesList.ItemsSource = plan;
        DryRunBar.IsOpen = dryRun;

        var n = plan.Count;
        IntroText.Text = n == 1
            ? "Purgo will make this change. Nothing has changed yet."
            : $"Purgo will make these {n} changes. Nothing has changed yet.";
        RestorePointText.Text = dryRun
            ? "In a dry run Purgo doesn't create a restore point, because nothing changes."
            : "First, Purgo creates a Windows restore point. Every change is recorded in the Undo Center so you can put it back later.";
        PrimaryButtonText = dryRun ? "Run dry run" : (n == 1 ? "Make this change" : "Make these changes");

        var notUndoable = plan.Count(p => !p.CanUndo);
        if (notUndoable > 0)
            IntroText.Text += $" {notUndoable} of them can't be undone automatically; those are marked in orange.";
    }

    public static Visibility NotUndoableVisibility(bool canUndo) => canUndo ? Visibility.Collapsed : Visibility.Visible;
}
