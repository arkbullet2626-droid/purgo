using Microsoft.UI.Xaml;
using Purgo.App.Services;
using Purgo.Core.Logging;

namespace Purgo.App;

public partial class App : Application
{
    private static MainWindow? _mainWindow;

    public App()
    {
        InitializeComponent();
        SmokeTest.ParseArgs(Environment.GetCommandLineArgs());
        Services = AppServices.Create();
        Services.Log.Info($"Purgo {AppInfo.DisplayVersion} starting.");

        UnhandledException += (_, e) =>
        {
            Services.Log.Error("Unhandled error in the window.", e.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Services.Log.Error("Unhandled error.", e.ExceptionObject as Exception);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Services.Log.Error("Unobserved background error.", e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>Settings, logging and Core services for the whole app.</summary>
    public static AppServices Services { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mainWindow = new MainWindow();
        _mainWindow.Activate();
    }

    /// <summary>Called when someone launches Purgo while it's already open.</summary>
    public static void BringMainWindowToFront()
    {
        var window = _mainWindow;
        window?.DispatcherQueue.TryEnqueue(window.BringToFront);
    }
}
