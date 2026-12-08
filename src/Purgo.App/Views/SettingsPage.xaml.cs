using Microsoft.UI.Xaml.Controls;
using Purgo.App.ViewModels;

namespace Purgo.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        ViewModel = new SettingsViewModel(App.Services);
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }
}
