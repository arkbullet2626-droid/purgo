using Microsoft.UI.Xaml.Controls;

namespace Purgo.App.Views;

/// <summary>Shown once, on first launch: explains the UAC prompt and the privacy promise.</summary>
public sealed partial class WelcomeDialog : ContentDialog
{
    public WelcomeDialog() => InitializeComponent();
}
