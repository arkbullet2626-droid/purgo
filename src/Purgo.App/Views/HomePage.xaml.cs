using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    }
}
