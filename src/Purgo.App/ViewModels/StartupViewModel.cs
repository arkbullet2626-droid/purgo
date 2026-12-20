using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Changes;
using Purgo.Core.Logging;
using Purgo.Core.Settings;
using Purgo.Core.Startup;

namespace Purgo.App.ViewModels;

/// <summary>One startup app with its on/off switch.</summary>
public sealed partial class StartupRow : ObservableObject
{
    public StartupRow(StartupEntry entry, StartupHint? hint)
    {
        Entry = entry;
        Hint = hint;
        WantOn = entry.Enabled;
    }

    public StartupEntry Entry { get; }
    public StartupHint? Hint { get; }

    [ObservableProperty] public partial bool WantOn { get; set; }

    partial void OnWantOnChanged(bool value)
    {
        OnPropertyChanged(nameof(ChangeText));
        OnPropertyChanged(nameof(IsChanged));
    }

    public bool IsChanged => WantOn != Entry.Enabled;
    public bool CanChange => Hint?.Level != StartupLevel.Keep || !Entry.Enabled; // a "keep" app that's off can still be turned back on
    public StartupLevel Level => Hint?.Level ?? StartupLevel.YourCall;

    public string Name => Hint?.Name is { Length: > 0 } n && !string.Equals(n, Entry.DisplayName, StringComparison.OrdinalIgnoreCase)
        ? $"{Entry.DisplayName} ({n})" : Entry.DisplayName;
    public string HintText => Hint?.Hint ?? "Purgo doesn't have notes for this one. If you don't recognise it, leave it on.";
    public string Facts => $"{Entry.WhereText}  ·  now {(Entry.Enabled ? "on" : "off")}";
    public string Command => Entry.Command;
    public string AutomationName => $"{Entry.DisplayName} starts with Windows";

    public string LevelText => Level switch
    {
        StartupLevel.Safe => "Safe to turn off",
        StartupLevel.Optional => "Optional",
        StartupLevel.Keep => "Keep on",
        _ => "Your call",
    };

    public string ChangeText => !IsChanged ? LevelText : WantOn ? "Will turn on" : "Will turn off";
}

public sealed partial class StartupViewModel : ObservableObject
{
    private readonly AppServices _services;

    public StartupViewModel(AppServices services)
    {
        _services = services;
        Preset = services.Settings.DefaultPreset == PcPreset.UsedPc ? PcPreset.UsedPc : PcPreset.NewPc;
    }

    public ObservableCollection<StartupRow> Rows { get; } = [];
    public PcPreset Preset { get; private set; }

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial string ChangesText { get; set; } = "No changes yet";
    [ObservableProperty] public partial bool CanApply { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; set; }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var entries = await Task.Run(_services.StartupScanner.Scan);
            foreach (var r in Rows) r.PropertyChanged -= Row_PropertyChanged;
            Rows.Clear();
            foreach (var row in entries.Select(e => new StartupRow(e, _services.StartupHints.Find(e)))
                         .OrderBy(r => r.Level == StartupLevel.Keep).ThenBy(r => r.Level).ThenBy(r => r.Entry.DisplayName, StringComparer.CurrentCultureIgnoreCase))
            {
                row.PropertyChanged += Row_PropertyChanged;
                Rows.Add(row);
            }
            var on = Rows.Count(r => r.Entry.Enabled);
            IsEmpty = Rows.Count == 0;
            StatusText = IsEmpty
                ? "Nothing starts when you sign in. Nice and clean."
                : $"{Rows.Count} apps can start when you sign in. {on} of them are on.";
            UpdateChanges();
        }
        catch (Exception ex)
        {
            _services.Log.Error("Reading startup apps failed.", ex);
            StatusText = "Purgo couldn't read your startup apps. Details are in the log file.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void SetPreset(PcPreset preset)
    {
        if (Preset == preset) return;
        Preset = preset;
        _services.Settings.DefaultPreset = preset;
        _services.SaveSettings();
    }

    /// <summary>Turns off the apps Purgo suggests for this kind of PC. Leaves everything else as it is now.</summary>
    public void ApplySuggestions()
    {
        foreach (var r in Rows)
        {
            if (r.Hint is null || !r.Entry.Enabled) continue;
            var suggest = Preset == PcPreset.UsedPc ? r.Hint.SuggestUsed : r.Hint.SuggestNew;
            if (suggest) r.WantOn = false;
        }
    }

    public void Reset()
    {
        foreach (var r in Rows) r.WantOn = r.Entry.Enabled;
    }

    private void Row_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StartupRow.WantOn)) UpdateChanges();
    }

    private void UpdateChanges()
    {
        var off = Rows.Count(r => r.IsChanged && !r.WantOn);
        var on = Rows.Count(r => r.IsChanged && r.WantOn);
        var parts = new List<string>();
        if (off > 0) parts.Add(off == 1 ? "1 app to turn off" : $"{off} apps to turn off");
        if (on > 0) parts.Add(on == 1 ? "1 app to turn on" : $"{on} apps to turn on");
        ChangesText = parts.Count == 0 ? "No changes yet" : string.Join(", ", parts);
        CanApply = parts.Count > 0;
    }

    public IReadOnlyList<PlannedChange> Plan() => Rows.Where(r => r.IsChanged).Select(r => new PlannedChange(
            StartupApprovedHandler.KindName,
            StartupApprovedHandler.TargetFor(r.Entry),
            r.WantOn ? StartupApprovedHandler.On() : StartupApprovedHandler.Off(),
            (r.WantOn ? "Turn on at startup: " : "Stop starting with Windows: ") + r.Entry.DisplayName,
            r.WantOn ? "It will start again when you sign in." : $"{r.HintText} The app stays installed; you can open it any time.",
            Group: "Startup"))
        .ToList();
}
