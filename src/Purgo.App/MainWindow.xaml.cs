using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.App.Views;
using Purgo.Core.Logging;
using Windows.Graphics;
using Windows.UI;

namespace Purgo.App;

public sealed partial class MainWindow : Window
{
    private const int StartWidth = 1200;
    private const int StartHeight = 800;
    private const int MinWidth = 960;
    private const int MinHeight = 640;

    private bool _welcomeChecked;

    public MainWindow()
    {
        InitializeComponent();
        ConfigureTitleBar();
        ConfigureSizeAndPosition();

        VersionText.Text = AppInfo.DisplayVersion;
        NavList.ItemsSource = NavItems;
        NavList.SelectedIndex = 0;

        RootGrid.Loaded += RootGrid_Loaded;
    }

    public static IReadOnlyList<NavItem> NavItems { get; } =
    [
        new("home", "Home", "", typeof(HomePage)),
        new("apps", "Apps", "", typeof(PlaceholderPage),
            "Find and remove apps that came preinstalled and that you don't use.", "M2",
            ["Scans Store apps and regular programs on this PC",
             "Labels each one: Safe to remove, Probably junk, Your call or Protected",
             "Shows exactly what will be removed before anything happens",
             "Can reinstall what you removed"]),
        new("privacy", "Privacy", "", typeof(PlaceholderPage),
            "Turn off tracking, ads and suggestions built into Windows.", "M3",
            ["Diagnostic data, advertising ID, tailored experiences",
             "Start menu ads, lock screen tips, Bing results in Start search",
             "Activity history, Copilot and Recall where your PC has them",
             "Every setting can be put back exactly how it was"]),
        new("startup", "Startup", "", typeof(PlaceholderPage),
            "Choose which apps start when you sign in, so your PC starts faster.", "M4",
            ["Lists everything that launches at sign-in",
             "Turns items off the same way Task Manager does, so nothing is deleted",
             "Plain-English hints for well-known apps"]),
        new("freshpc", "Fresh PC", "", typeof(PlaceholderPage),
            "Install popular free apps in one go on a new PC.", "M5",
            ["Browsers, chat, game launchers, media and handy utilities",
             "Installs through Windows Package Manager (winget), Microsoft's own installer",
             "Shows progress and clear errors for each app"]),
        new("undo", "Undo Center", "", typeof(PlaceholderPage),
            "See everything Purgo changed and put any of it back.", "M1",
            ["Creates a Windows restore point before every change session",
             "Undo one change, a whole session, or everything Purgo ever did",
             "Opens Windows System Restore as a last resort"]),
        new("settings", "Settings", "", typeof(SettingsPage)),
    ];

    private void ConfigureTitleBar()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        var tb = AppWindow.TitleBar;
        tb.PreferredHeightOption = TitleBarHeightOption.Tall;
        tb.ButtonBackgroundColor = Colors.Transparent;
        tb.ButtonInactiveBackgroundColor = Colors.Transparent;
        tb.ButtonForegroundColor = Color.FromArgb(0xFF, 0xF2, 0xEB, 0xDD);
        tb.ButtonInactiveForegroundColor = Color.FromArgb(0xFF, 0xA3, 0x96, 0x7E);
        tb.ButtonHoverBackgroundColor = Color.FromArgb(0xFF, 0x2E, 0x26, 0x17);
        tb.ButtonHoverForegroundColor = Color.FromArgb(0xFF, 0xF2, 0xEB, 0xDD);
        tb.ButtonPressedBackgroundColor = Color.FromArgb(0xFF, 0x1C, 0x17, 0x0F);
        tb.ButtonPressedForegroundColor = Color.FromArgb(0xFF, 0xF2, 0xEB, 0xDD);

        AppWindow.Title = "Purgo";
        try
        {
            AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "Purgo.ico"));
        }
        catch (Exception ex)
        {
            App.Services.Log.Warn("Could not set the window icon.", ex);
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private void ConfigureSizeAndPosition()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var scale = Math.Max(1.0, GetDpiForWindow(hwnd) / 96.0);

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
            presenter.IsMinimizable = true;
            presenter.PreferredMinimumWidth = (int)(MinWidth * scale);
            presenter.PreferredMinimumHeight = (int)(MinHeight * scale);
        }

        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min((int)(StartWidth * scale), area.Width);
        var height = Math.Min((int)(StartHeight * scale), area.Height);
        AppWindow.MoveAndResize(new RectInt32(
            area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2,
            width,
            height));
    }

    private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavList.SelectedItem is not NavItem item) return;
        if (ContentFrame.Content is Page current && current.Tag as string == item.Key) return;

        ContentFrame.Navigate(item.PageType, item, new EntranceNavigationTransitionInfo());
        if (ContentFrame.Content is Page page)
            page.Tag = item.Key;
    }

    /// <summary>Lets other pages jump to a section (e.g. Home → Settings).</summary>
    public void NavigateTo(string key)
    {
        var index = NavItems.ToList().FindIndex(n => n.Key == key);
        if (index >= 0) NavList.SelectedIndex = index;
    }

    private void DiscordButton_Click(object sender, RoutedEventArgs e) =>
        ShellLauncher.OpenUrl(AppInfo.DiscordUrl, App.Services.Log);

    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (_welcomeChecked) return;
        _welcomeChecked = true;

        var services = App.Services;
        if (services.Settings.WelcomeShown) return;

        try
        {
            var dialog = new WelcomeDialog { XamlRoot = RootGrid.XamlRoot };
            await dialog.ShowAsync();
            services.Settings.WelcomeShown = true;
            services.SaveSettings();
        }
        catch (Exception ex)
        {
            services.Log.Warn("Could not show the welcome note.", ex);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    /// <summary>Restores and focuses the window (used when Purgo is launched a second time).</summary>
    public void BringToFront()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } p)
            p.Restore();
        AppWindow.Show();
        Activate();
        SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
    }
}
