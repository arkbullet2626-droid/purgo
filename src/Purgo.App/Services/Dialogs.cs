using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Purgo.App.Services;

/// <summary>Small helpers for the plain-English dialogs Purgo shows.</summary>
public static class Dialogs
{
    public static async Task<ContentDialogResult> AskAsync(
        XamlRoot root, string title, string message,
        string primary, string? secondary = null, string? close = "Cancel",
        ContentDialogButton defaultButton = ContentDialogButton.Close)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = title,
            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                    Style = (Style)Application.Current.Resources["BodyTextStyle"],
                },
            },
            PrimaryButtonText = primary,
            SecondaryButtonText = secondary ?? "",
            CloseButtonText = close ?? "",
            DefaultButton = defaultButton,
        };
        return await dialog.ShowAsync();
    }

    /// <summary>"Is this a new PC or one you've been using?" Saves the answer. Returns null if they chose "Not now".</summary>
    public static async Task<Purgo.Core.Settings.PcPreset?> AskPresetAsync(XamlRoot root)
    {
        var r = await AskAsync(root, "Is this a new PC?",
            "Purgo cleans a brand-new PC a little harder than one you've been using for a while.\n\n" +
            "A new PC: Purgo suggests everything that's safe or probably junk.\n" +
            "A PC you've been using: Purgo only suggests what's safe, so nothing you use goes away.\n\n" +
            "You can change this any time on the Apps, Privacy or Startup page.",
            primary: "It's a new PC", secondary: "I've been using it", close: "Not now",
            defaultButton: ContentDialogButton.Secondary);
        Purgo.Core.Settings.PcPreset? preset = r switch
        {
            ContentDialogResult.Primary => Purgo.Core.Settings.PcPreset.NewPc,
            ContentDialogResult.Secondary => Purgo.Core.Settings.PcPreset.UsedPc,
            _ => null,
        };
        if (preset is { } p)
        {
            App.Services.Settings.DefaultPreset = p;
            App.Services.SaveSettings();
        }
        return preset;
    }

    public static Task TellAsync(XamlRoot root, string title, string message) =>
        AskAsync(root, title, message, "OK", close: null, defaultButton: ContentDialogButton.Primary);
}

/// <summary>
/// A "please wait" dialog the person can't dismiss while work runs (closing it mid-change would be confusing).
/// </summary>
public sealed class BusyDialog
{
    private readonly ContentDialog _dialog;
    private readonly TextBlock _text;
    private bool _allowClose;
    private Task<ContentDialogResult>? _showing;

    public BusyDialog(XamlRoot root, string title)
    {
        _text = new TextBlock { TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.Resources["BodyTextStyle"] };
        // Screen readers announce progress ("3 of 12: Turn off…") as it changes.
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(_text, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var panel = new StackPanel { Spacing = 16, Orientation = Orientation.Horizontal };
        var ring = new ProgressRing { IsActive = true, Width = 28, Height = 28 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(ring, "Working");
        panel.Children.Add(ring);
        panel.Children.Add(_text);
        _dialog = new ContentDialog
        {
            XamlRoot = root,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
            Title = title,
            Content = panel,
        };
        _dialog.Closing += (_, e) =>
        {
            if (!_allowClose) e.Cancel = true;
        };
    }

    public void Show(string text)
    {
        _text.Text = text;
        _showing ??= _dialog.ShowAsync().AsTask();
    }

    public void Update(string text) => _text.Text = text;

    public async Task CloseAsync()
    {
        _allowClose = true;
        _dialog.Hide();
        if (_showing is not null)
            await _showing;
        _showing = null;
        _allowClose = false;
    }
}
