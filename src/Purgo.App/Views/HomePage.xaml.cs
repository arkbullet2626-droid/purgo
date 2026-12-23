using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;

namespace Purgo.App.Views;

public sealed partial class HomePage : Page
{
    public HomePage()
    {
        ViewModel = new HomeViewModel(App.Services);
        InitializeComponent();
        Loaded += HomePage_Loaded;
    }

    public HomeViewModel ViewModel { get; }

    private async void HomePage_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= HomePage_Loaded;
        await ViewModel.LoadAsync();
        await ViewModel.RefreshUpdateAsync();
    }

    private void GetUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.UpdateUrl is string url) ShellLauncher.OpenUrl(url, App.Services.Log);
    }

    private bool _working;

    private async void Clean_Click(object sender, RoutedEventArgs e)
    {
        if (_working) return;
        _working = true;
        try
        {
            await OneClickRunner.RunAsync(XamlRoot);
            await ViewModel.LoadAsync();
        }
        finally
        {
            _working = false;
        }
    }

    private async void ChangePreset_Click(object sender, RoutedEventArgs e)
    {
        await Dialogs.AskPresetAsync(XamlRoot);
        ViewModel.RefreshPreset();
    }
}
