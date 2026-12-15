using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Purgo.App.ViewModels;

namespace Purgo.App.Views;

/// <summary>Stands in for sections that later milestones build.</summary>
public sealed partial class PlaceholderPage : Page
{
    public PlaceholderPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not NavItem item) return;

        TitleText.Text = item.Label;
        TitleBubble.Glyph = item.Glyph;
        TitleBubble.ColorHex = item.Color;
        DescriptionText.Text = item.Description;
        ComingInText.Text = item.ComingIn is null ? "Coming soon" : $"Coming in {item.ComingIn}";
        PlansList.ItemsSource = item.Plans ?? [];
    }
}
