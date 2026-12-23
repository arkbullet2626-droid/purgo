using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.Core.Changes;

namespace Purgo.App.Views;

/// <summary>One row in the preview. When the person can pick, the tick decides whether it's applied.</summary>
public sealed partial class PreviewItem : ObservableObject
{
    public PreviewItem(PlannedChange change, bool canPick)
    {
        Change = change;
        PickVisibility = canPick ? Visibility.Visible : Visibility.Collapsed;
    }

    public PlannedChange Change { get; }
    public Visibility PickVisibility { get; }
    public Visibility NotUndoableVisibility => Change.CanUndo ? Visibility.Collapsed : Visibility.Visible;

    [ObservableProperty]
    public partial bool IsChecked { get; set; } = true;
}

/// <summary>
/// The preview every apply goes through (core principle 1): a plain-English list of exactly what will happen.
/// Cancel is the default button, so pressing Enter by accident never makes changes.
/// With <c>canPick</c>, every row has a tick box so the person can leave things out (used by Clean my PC).
/// The restore point is the person's choice: ticked by default when Windows System Protection is on.
/// </summary>
public sealed partial class PreviewDialog : ContentDialog
{
    private readonly List<PreviewItem> _items;
    private readonly bool _dryRun;
    private readonly bool _canPick;

    public PreviewDialog(IReadOnlyList<PlannedChange> plan, bool dryRun, bool protectionOn = false, bool canPick = false)
    {
        InitializeComponent();
        _dryRun = dryRun;
        _canPick = canPick;
        _items = plan.Select(p => new PreviewItem(p, canPick)).ToList();
        foreach (var i in _items)
            i.PropertyChanged += (_, _) => Refresh();
        ChangesList.ItemsSource = _items;
        DryRunBar.IsOpen = dryRun;
        PickRow.Visibility = canPick ? Visibility.Visible : Visibility.Collapsed;

        if (dryRun)
        {
            RestorePointText.Text = "Nothing will change, so there will be nothing to undo.";
        }
        else if (protectionOn)
        {
            RestorePointBox.Visibility = Visibility.Visible;
            RestorePointText.Text = "A restore point lets Windows roll back the whole PC if something goes wrong. " +
                                    "Windows limits how much space restore points use and deletes old ones by itself. " +
                                    "Every change is also recorded in the Undo Center either way.";
        }
        else
        {
            RestorePointText.Text = "Windows System Protection is off on this PC, so there's no restore point. " +
                                    "Every change is still recorded in the Undo Center so you can put it back later.";
        }
        Refresh();
    }

    /// <summary>The rows, for the smoke test.</summary>
    internal IReadOnlyList<PreviewItem> Items => _items;

    /// <summary>The changes the person left ticked.</summary>
    public IReadOnlyList<PlannedChange> SelectedPlan => _items.Where(i => i.IsChecked).Select(i => i.Change).ToList();

    /// <summary>True when the person wants a restore point (and one is possible).</summary>
    public bool MakeRestorePoint => RestorePointBox.Visibility == Visibility.Visible && RestorePointBox.IsChecked == true;

    private void Refresh()
    {
        var n = _items.Count(i => i.IsChecked);
        var total = _items.Count;
        if (n == 0)
            IntroText.Text = "Nothing is ticked, so nothing will change.";
        else if (_canPick)
            IntroText.Text = $"Purgo will make {n} of these {total} changes. Untick anything you want to keep as it is. Nothing has changed yet.";
        else
            IntroText.Text = n == 1
                ? "Purgo will make this change. Nothing has changed yet."
                : $"Purgo will make these {n} changes. Nothing has changed yet.";

        var notUndoable = _items.Count(i => i.IsChecked && !i.Change.CanUndo);
        if (notUndoable > 0)
            IntroText.Text += $" {notUndoable} of them can't be undone automatically; those are marked in orange.";

        PrimaryButtonText = _dryRun ? "Run dry run" : (n == 1 ? "Make this change" : $"Make {n} changes");
        IsPrimaryButtonEnabled = n > 0;
    }

    private void TickAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) i.IsChecked = true;
    }

    private void UntickAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) i.IsChecked = false;
    }
}
