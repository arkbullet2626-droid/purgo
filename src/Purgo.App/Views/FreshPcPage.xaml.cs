using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;

namespace Purgo.App.Views;

public sealed partial class FreshPcPage : Page
{
    private bool _working;

    public FreshPcPage()
    {
        ViewModel = new FreshPcViewModel(App.Services);
        InitializeComponent();
        Loaded += async (_, _) => await ViewModel.LoadAsync();
    }

    public FreshPcViewModel ViewModel { get; }

    private void SelectNone_Click(object sender, RoutedEventArgs e) => ViewModel.SelectNone();

    private void GetWinget_Click(object sender, RoutedEventArgs e) =>
        ShellLauncher.OpenUrl("https://apps.microsoft.com/detail/9NBLGGH4NNS1", App.Services.Log);

    private void Row_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: FreshRow row } box)
            row.IsSelected = box.IsChecked == true;
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (_working) return;
        var plan = ViewModel.Plan();
        if (plan.Count == 0) return;
        _working = true;
        try
        {
            var session = await ApplyCoordinator.RunAsync(XamlRoot, "Install apps", plan);
            if (session is not null && !session.DryRun) await ViewModel.LoadAsync();
        }
        finally
        {
            _working = false;
        }
    }
}
