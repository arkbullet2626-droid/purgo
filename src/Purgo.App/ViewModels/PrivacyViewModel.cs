using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Changes;
using Purgo.Core.Logging;
using Purgo.Core.Privacy;
using Purgo.Core.Settings;

namespace Purgo.App.ViewModels;

/// <summary>One privacy setting with its checkbox.</summary>
public sealed partial class TweakRow : ObservableObject
{
    public TweakRow(TweakState state)
    {
        Tweak = state.Tweak;
        IsDone = state.IsDone;
        PartlyDone = !state.IsDone && state.ValuesDone > 0;
    }

    public Tweak Tweak { get; }
    public bool IsDone { get; }
    public bool PartlyDone { get; }
    public bool CanSelect => !IsDone;

    [ObservableProperty] public partial bool IsSelected { get; set; }

    public string Name => Tweak.Name;
    public string Description => Tweak.Description;
    public string IfChanged => Tweak.IfChanged;
    public string Note => Tweak.Note ?? "";
    public bool HasNote => !string.IsNullOrEmpty(Tweak.Note);
    public string AutomationName => $"{Name}, {StatusText}";

    public string LevelText => Tweak.Level switch
    {
        TweakLevel.Recommended => "Recommended",
        TweakLevel.Optional => "Optional",
        _ => "Your call",
    };

    public string StatusText => IsDone ? "Already done on this PC" : PartlyDone ? "Partly done" : LevelText;
}

public sealed partial class TweakGroup : ObservableObject
{
    public required string Title { get; init; }
    public required string Glyph { get; init; }
    public required string ColorHex { get; init; }
    public ObservableCollection<TweakRow> Rows { get; } = [];

    [ObservableProperty] public partial string CountText { get; set; } = "";

    public void Refresh()
    {
        var done = Rows.Count(r => r.IsDone);
        var picked = Rows.Count(r => r.IsSelected);
        var parts = new List<string> { Rows.Count == 1 ? "1 setting" : $"{Rows.Count} settings" };
        if (done > 0) parts.Add($"{done} already done");
        if (picked > 0) parts.Add($"{picked} picked");
        CountText = string.Join(" · ", parts);
    }
}

public sealed partial class PrivacyViewModel : ObservableObject
{
    private static readonly Dictionary<string, (string Glyph, string Color)> CategoryLooks = new()
    {
        ["Tracking and diagnostics"] = ("\uE9D9", "#7C9CFF"),
        ["Ads and suggestions"] = ("\uE789", "#F5A524"),
        ["Search"] = ("\uE721", "#2DD4BF"),
        ["Activity and history"] = ("\uE81C", "#9D85FF"),
        ["Copilot and AI"] = ("\uE945", "#FF7A66"),
    };

    private readonly AppServices _services;
    private readonly List<TweakRow> _all = [];
    private bool _updating;

    public PrivacyViewModel(AppServices services)
    {
        _services = services;
        Preset = services.Settings.DefaultPreset == PcPreset.UsedPc ? PcPreset.UsedPc : PcPreset.NewPc;
    }

    public ObservableCollection<TweakGroup> Groups { get; } = [];

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial string SelectionText { get; set; } = "Nothing picked yet";
    [ObservableProperty] public partial bool CanApply { get; set; }
    [ObservableProperty] public partial bool AllDone { get; set; }
    public PcPreset Preset { get; private set; }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var build = 0;
            try { build = _services.VersionReader.Read().Build; } catch { /* show everything that isn't version-specific */ }
            var states = await Task.Run(() => _services.TweakScanner.Scan(build));

            foreach (var r in _all) r.PropertyChanged -= Row_PropertyChanged;
            _all.Clear();
            Groups.Clear();
            foreach (var cat in states.GroupBy(s => s.Tweak.Category))
            {
                var look = CategoryLooks.GetValueOrDefault(cat.Key, ("\uE72E", "#B9B2CC"));
                var g = new TweakGroup { Title = cat.Key, Glyph = look.Item1, ColorHex = look.Item2 };
                foreach (var s in cat)
                {
                    var row = new TweakRow(s);
                    row.PropertyChanged += Row_PropertyChanged;
                    g.Rows.Add(row);
                    _all.Add(row);
                }
                Groups.Add(g);
            }

            var done = _all.Count(r => r.IsDone);
            AllDone = _all.Count > 0 && done == _all.Count;
            StatusText = AllDone
                ? "Every privacy setting Purgo knows about is already done on this PC."
                : $"{_all.Count} settings. {done} already done on this PC.";
            ApplyPreset();
        }
        catch (Exception ex)
        {
            _services.Log.Error("Reading privacy settings failed.", ex);
            StatusText = "Purgo couldn't read your privacy settings. Details are in the log file.";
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
        ApplyPreset();
    }

    public void ApplyPreset()
    {
        _updating = true;
        foreach (var r in _all)
            r.IsSelected = r.CanSelect && (Preset == PcPreset.UsedPc ? r.Tweak.SelectUsed : r.Tweak.SelectNew);
        _updating = false;
        UpdateSelection();
    }

    public void SelectNone()
    {
        _updating = true;
        foreach (var r in _all) r.IsSelected = false;
        _updating = false;
        UpdateSelection();
    }

    private void Row_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TweakRow.IsSelected) && !_updating) UpdateSelection();
    }

    private void UpdateSelection()
    {
        var n = _all.Count(r => r.IsSelected);
        SelectionText = n switch { 0 => "Nothing picked yet", 1 => "1 setting picked", _ => $"{n} settings picked" };
        CanApply = n > 0;
        foreach (var g in Groups) g.Refresh();
    }

    public IReadOnlyList<PlannedChange> Plan() =>
        _all.Where(r => r.IsSelected).SelectMany(r => r.Tweak.Plan()).ToList();
}
