using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Apps;
using Purgo.Core.Settings;

namespace Purgo.App.Views;

public sealed partial class AppsPage : Page
{
    private bool _working;

    public AppsPage()
    {
        ViewModel = new AppsViewModel(App.Services);
        InitializeComponent();
        PresetButtons.SelectedIndex = ViewModel.Preset == PcPreset.UsedPc ? 1 : 0;
    }

    public AppsViewModel ViewModel { get; }

    private async void Scan_Click(object sender, RoutedEventArgs e) => await ScanAsync();

    public async Task ScanAsync()
    {
        ScanButton.IsEnabled = false;
        await ViewModel.ScanAsync();
        ScanButton.Content = "Scan again";
        ScanButton.IsEnabled = true;
    }

    private void Preset_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PresetButtons.SelectedIndex == 0) ViewModel.IsNewPc = true;
        else if (PresetButtons.SelectedIndex == 1) ViewModel.IsUsedPc = true;
    }

    private void SelectNone_Click(object sender, RoutedEventArgs e) => ViewModel.SelectNone();

    private void Row_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: AppRow row } box)
            row.IsSelected = box.IsChecked == true;
    }

    private void GroupAll_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AppGroup g }) ViewModel.SetGroupSelection(g, true);
    }

    private void GroupNone_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AppGroup g }) ViewModel.SetGroupSelection(g, false);
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (_working) return;
        var selected = ViewModel.Selected;
        if (selected.Count == 0) return;
        _working = true;
        try
        {
            var programs = selected.Count(a => a.App.Source == AppSource.Program);
            if (programs > 0 && !App.Services.Settings.DryRun)
            {
                var ok = await Dialogs.AskAsync(XamlRoot, "Some apps use their own uninstaller",
                    $"{programs} of the apps you picked are regular programs. Each one opens its own uninstall window, one after another. " +
                    "Click through each one (usually Next or Uninstall). Purgo waits for it, then checks the app is gone.\n\n" +
                    "If a program asks to restart your PC, choose Later until Purgo says it's done.",
                    primary: "Got it", close: "Cancel", defaultButton: ContentDialogButton.Primary);
                if (ok != ContentDialogResult.Primary) return;
            }

            var plan = AppRemovalPlanner.Plan(selected);
            var session = await ApplyCoordinator.RunAsync(XamlRoot, "Remove apps", plan);
            if (session is not null && !session.DryRun)
                await ScanAsync();
        }
        finally
        {
            _working = false;
        }
    }
}
