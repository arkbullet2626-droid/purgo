using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Changes;
using Purgo.Core.Logging;

namespace Purgo.App.Views;

public sealed partial class UndoCenterPage : Page
{
    private bool _busy;

    public UndoCenterPage()
    {
        ViewModel = new UndoCenterViewModel(App.Services);
        InitializeComponent();
        Loaded += async (_, _) => await ViewModel.LoadAsync();
    }

    public UndoCenterViewModel ViewModel { get; }

    private async void ExportReport_Click(object sender, RoutedEventArgs e)
    {
        var s = App.Services;
        try
        {
            var path = await Task.Run(() => WriteReport(s));
            ShellLauncher.OpenFolder(Path.GetDirectoryName(path)!, s.Log);
            await Dialogs.TellAsync(XamlRoot, "Report saved",
                $"Saved as \"{Path.GetFileName(path)}\" in Purgo's reports folder, which is open now. It lists every change Purgo made, with no personal details.");
        }
        catch (Exception ex)
        {
            s.Log.Error("Exporting the report failed.", ex);
            await Dialogs.TellAsync(XamlRoot, "Couldn't save the report", "Details are in the log file.");
        }
    }

    /// <summary>Writes the report into the reports folder and returns its path.</summary>
    public static string WriteReport(AppServices s)
    {
        var windows = "Windows";
        try { var w = s.VersionReader.Read(); windows = $"{w.ProductName} (build {w.FullBuild})"; } catch { }
        var text = Purgo.Core.OneClick.ReportWriter.Write(s.Journal.LoadAll(), AppInfo.Version, windows, DateTimeOffset.Now);
        Directory.CreateDirectory(s.Paths.ReportsDirectory);
        var path = Path.Combine(s.Paths.ReportsDirectory, $"Purgo report {DateTime.Now:yyyy-MM-dd HHmm}.txt");
        File.WriteAllText(path, text);
        return path;
    }

    private SessionItem? FindSession(Guid id) => ViewModel.Sessions.FirstOrDefault(s => s.SessionId == id);

    private async void UndoEntry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid entryId }) return;
        var entry = ViewModel.Sessions.SelectMany(s => s.Entries).FirstOrDefault(x => x.EntryId == entryId);
        if (entry is null) return;

        var ok = await Dialogs.AskAsync(XamlRoot, "Undo this change?",
            $"Purgo will put \"{entry.Title}\" back to how it was before Purgo changed it.",
            primary: "Undo", close: "Cancel", defaultButton: ContentDialogButton.Primary);
        if (ok != ContentDialogResult.Primary) return;

        await RunUndoAsync(() => App.Services.Engine.UndoEntry(entry.SessionId, entry.EntryId));
    }

    private async void UndoSession_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Guid sessionId }) return;
        var session = FindSession(sessionId);
        if (session is null) return;

        var ok = await Dialogs.AskAsync(XamlRoot, "Undo this session?",
            $"Purgo will put back every change from \"{session.Title}\" ({session.WhenText}) to how it was before.",
            primary: "Undo session", close: "Cancel", defaultButton: ContentDialogButton.Primary);
        if (ok != ContentDialogResult.Primary) return;

        await RunUndoAsync(() => App.Services.Engine.UndoSession(sessionId));
    }

    private async void UndoEverything_Click(object sender, RoutedEventArgs e)
    {
        var ok = await Dialogs.AskAsync(XamlRoot, "Undo everything Purgo did?",
            "Purgo will put back every change it has made on this PC, newest first, to how things were before Purgo touched them.\n\n" +
            "Changes marked \"can't be undone automatically\" will be listed afterwards so you can handle them yourself.",
            primary: "Undo everything", close: "Cancel");
        if (ok != ContentDialogResult.Primary) return;

        await RunUndoAsync(() => App.Services.Engine.UndoEverything());
    }

    private async Task RunUndoAsync(Func<UndoResult> undo)
    {
        if (_busy) return;
        _busy = true;
        var busy = new BusyDialog(XamlRoot, "Undoing");
        busy.Show("Putting things back…");
        UndoResult? result = null;
        try
        {
            result = await Task.Run(undo);
        }
        catch (Exception ex)
        {
            App.Services.Log.Error("Undo failed unexpectedly.", ex);
        }
        await busy.CloseAsync();
        _busy = false;

        if (result is null)
        {
            await Dialogs.TellAsync(XamlRoot, "Something went wrong", "Purgo couldn't finish undoing. Details are in the log file.");
        }
        else
        {
            var text = $"{result.Undone} change(s) put back.";
            if (result.Problems.Count > 0)
                text += "\n\n" + string.Join("\n\n", result.Problems);
            await Dialogs.TellAsync(XamlRoot, result.AllOk ? "Undone" : "Some things couldn't be undone", text);
        }
        await ViewModel.LoadAsync();
    }
}
