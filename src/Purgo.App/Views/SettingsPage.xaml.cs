using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Changes;

namespace Purgo.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        ViewModel = new SettingsViewModel(App.Services);
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }

    private async void RunSafetyTest_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button is not null) button.IsEnabled = false;
        try
        {
            await ApplyCoordinator.RunAsync(XamlRoot, "Safety test", SafetyTest.Plan());
        }
        finally
        {
            if (button is not null) button.IsEnabled = true;
        }
    }
}
