using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Purgo.App.Services;
using Purgo.App.ViewModels;
using Purgo.Core.Changes;
using Purgo.Core.Logging;
using Purgo.Core.RestorePoints;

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

    private async void EnableProtection_Click(object sender, RoutedEventArgs e)
    {
        var rps = App.Services.RestorePoints;
        var ok = await Dialogs.AskAsync(XamlRoot, "Turn on System Protection?",
            "System Protection lets Windows save restore points: snapshots of system files and settings you can go back to if something goes wrong. " +
            $"It doesn't touch your personal files. Purgo will turn it on for drive {rps.SystemDrive} and limit it to {RestorePointService.DefaultMaxSizePercent}% of the drive.",
            primary: "Turn on", close: "Cancel", defaultButton: ContentDialogButton.Primary);
        if (ok != ContentDialogResult.Primary) return;

        var busy = new BusyDialog(XamlRoot, "Turning on System Protection");
        busy.Show("This usually takes a few seconds…");
        var error = await Task.Run(() => rps.EnableProtection());
        await busy.CloseAsync();

        if (error is not null)
            await Dialogs.TellAsync(XamlRoot, "Couldn't turn on System Protection", error);
        await ViewModel.LoadAsync();
    }

    private void OpenSystemRestore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            WindowsSystemRestoreApi.OpenSystemRestoreWizard();
        }
        catch (Exception ex)
        {
            App.Services.Log.Error("Could not open System Restore.", ex);
        }
    }
}
