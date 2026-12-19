using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Settings;

namespace Purgo.App.Views;

public sealed partial class PrivacyPage : Page
{
    private bool _working;

    public PrivacyPage()
    {
        ViewModel = new PrivacyViewModel(App.Services);
        InitializeComponent();
        PresetButtons.SelectedIndex = ViewModel.Preset == PcPreset.UsedPc ? 1 : 0;
        Loaded += async (_, _) => await ViewModel.LoadAsync();
    }

    public PrivacyViewModel ViewModel { get; }

    private void Preset_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        ViewModel.SetPreset(PresetButtons.SelectedIndex == 1 ? PcPreset.UsedPc : PcPreset.NewPc);

    private void SelectNone_Click(object sender, RoutedEventArgs e) => ViewModel.SelectNone();

    private void Row_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: TweakRow row } box)
            row.IsSelected = box.IsChecked == true;
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_working) return;
        var plan = ViewModel.Plan();
        if (plan.Count == 0) return;
        _working = true;
        try
        {
            var session = await ApplyCoordinator.RunAsync(XamlRoot, "Privacy settings", plan);
            if (session is not null) await ViewModel.LoadAsync();
        }
        finally
        {
            _working = false;
        }
    }
}
