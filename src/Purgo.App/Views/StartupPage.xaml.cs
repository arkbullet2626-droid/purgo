using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Settings;

namespace Purgo.App.Views;

public sealed partial class StartupPage : Page
{
    private bool _working;

    public StartupPage()
    {
        ViewModel = new StartupViewModel(App.Services);
        InitializeComponent();
        PresetButtons.SelectedIndex = ViewModel.Preset == PcPreset.UsedPc ? 1 : 0;
        Loaded += async (_, _) => await ViewModel.LoadAsync();
    }

    public StartupViewModel ViewModel { get; }

    private void Preset_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        ViewModel.SetPreset(PresetButtons.SelectedIndex == 1 ? PcPreset.UsedPc : PcPreset.NewPc);

    private void Suggest_Click(object sender, RoutedEventArgs e) => ViewModel.ApplySuggestions();

    private void Reset_Click(object sender, RoutedEventArgs e) => ViewModel.Reset();

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_working) return;
        var plan = ViewModel.Plan();
        if (plan.Count == 0) return;
        _working = true;
        try
        {
            var session = await ApplyCoordinator.RunAsync(XamlRoot, "Startup apps", plan);
            if (session is not null) await ViewModel.LoadAsync();
        }
        finally
        {
            _working = false;
        }
    }
}
