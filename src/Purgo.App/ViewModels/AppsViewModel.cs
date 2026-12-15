using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Apps;
using Purgo.Core.Logging;
using Purgo.Core.Settings;
using Purgo.Core.SystemInfo;

namespace Purgo.App.ViewModels;

/// <summary>One app in the list, with its checkbox.</summary>
public sealed partial class AppRow : ObservableObject
{
    public AppRow(ScannedApp app) => App = app;

    public ScannedApp App { get; }

    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial bool IsVisible { get; set; } = true;

    public string Name => App.Name;
    public string Description => App.ProtectedReason ?? App.Description;
    public string IfRemoved => App.Risk == RiskLevel.Protected ? "" : App.IfRemoved;
    public bool CanSelect => App.Risk != RiskLevel.Protected;
    public string AutomationName => $"{Name}, {RiskText}";

    public string RiskText => App.Risk switch
    {
        RiskLevel.Safe => "Safe to remove",
        RiskLevel.ProbablyJunk => "Probably junk",
        RiskLevel.YourCall => App.IsKnown ? "Your call" : "Not in Purgo's list",
        _ => "Protected",
    };

    /// <summary>Small grey line: where it came from, size, date, and whether it can come back.</summary>
    public string Facts
    {
        get
        {
            var parts = new List<string> { App.App.Source == AppSource.Store ? "Store app" : "Program" };
            if (!string.IsNullOrWhiteSpace(App.App.Publisher) && App.App.Source == AppSource.Program)
                parts.Add(App.App.Publisher);
            if (App.App.SizeBytes is > 0 and var size) parts.Add(ByteFormatter.Format(size));
            if (App.App.InstallDate is { } d) parts.Add("installed " + d.LocalDateTime.ToString("d MMM yyyy", CultureInfo.CurrentCulture));
            if (App.Risk != RiskLevel.Protected)
                parts.Add(App.CanReinstall ? "can be reinstalled from the Undo Center" : "can't be put back by Purgo");
            return string.Join("  ·  ", parts);
        }
    }

    public bool Matches(string query) =>
        query.Length == 0
        || Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)
        || App.App.DisplayName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
        || App.App.Publisher.Contains(query, StringComparison.CurrentCultureIgnoreCase);
}

/// <summary>A heading plus its apps: Safe to remove, Probably junk, Your call, Other apps, Protected.</summary>
public sealed partial class AppGroup : ObservableObject
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }
    public required string ColorHex { get; init; }
    public required string Glyph { get; init; }
    public ObservableCollection<AppRow> Rows { get; } = [];

    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial bool IsVisible { get; set; } = true;
    [ObservableProperty] public partial bool IsExpanded { get; set; }

    public bool CanSelectAll => Key != "protected";

    public void Refresh()
    {
        var visible = Rows.Count(r => r.IsVisible);
        var picked = Rows.Count(r => r.IsSelected);
        var apps = visible == 1 ? "1 app" : $"{visible} apps";
        CountText = picked > 0 ? $"{apps} · {picked} picked" : apps;
        IsVisible = visible > 0;
    }
}

public sealed partial class AppsViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly List<AppRow> _all = [];

    public AppsViewModel(AppServices services)
    {
        _services = services;
        Preset = services.Settings.DefaultPreset == PcPreset.UsedPc ? PcPreset.UsedPc : PcPreset.NewPc;
    }

    public ObservableCollection<AppGroup> Groups { get; } = [];

    [ObservableProperty] public partial bool IsScanning { get; set; }
    [ObservableProperty] public partial bool HasScanned { get; set; }
    [ObservableProperty] public partial bool NotScanned { get; set; } = true;
    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial string ProblemText { get; set; } = "";
    [ObservableProperty] public partial bool HasProblem { get; set; }
    [ObservableProperty] public partial string SelectionText { get; set; } = "Nothing picked yet";
    [ObservableProperty] public partial bool CanRemove { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial PcPreset Preset { get; set; }

    public bool IsNewPc
    {
        get => Preset == PcPreset.NewPc;
        set { if (value) SetPreset(PcPreset.NewPc); }
    }

    public bool IsUsedPc
    {
        get => Preset == PcPreset.UsedPc;
        set { if (value) SetPreset(PcPreset.UsedPc); }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    public async Task ScanAsync()
    {
        if (IsScanning) return;
        IsScanning = true;
        StatusText = "Looking at the apps on this PC…";
        try
        {
            var result = await Task.Run(_services.AppScanner.Scan);
            Build(result);
            HasProblem = result.Problems.Count > 0;
            ProblemText = string.Join(" ", result.Problems);
            HasScanned = true;
            NotScanned = false;
            var removable = _all.Count(r => r.CanSelect);
            StatusText = $"Found {_all.Count} apps. {removable} can be removed; the rest are protected.";
        }
        catch (Exception ex)
        {
            _services.Log.Error("App scan failed.", ex);
            HasProblem = true;
            ProblemText = "Purgo couldn't finish looking at your apps. Details are in the log file.";
            StatusText = "";
        }
        finally
        {
            IsScanning = false;
            UpdateSelection(); // the Remove button depends on IsScanning too
        }
    }

    private void Build(ScanResult result)
    {
        foreach (var r in _all) r.PropertyChanged -= Row_PropertyChanged;
        _all.Clear();
        Groups.Clear();

        var groups = new[]
        {
            new AppGroup { Key = "safe", Title = "Safe to remove", ColorHex = "#2DD4BF", Glyph = "", IsExpanded = true,
                Explanation = "Extras Windows or the PC maker added that most people never use. Nothing else depends on them." },
            new AppGroup { Key = "junk", Title = "Probably junk", ColorHex = "#F5A524", Glyph = "", IsExpanded = true,
                Explanation = "Most people don't need these, but some do. Read the note under each one." },
            new AppGroup { Key = "yourcall", Title = "Your call", ColorHex = "#B9B2CC", Glyph = "",
                Explanation = "Useful to some people, including PC-maker tools. Purgo never picks these for you." },
            new AppGroup { Key = "other", Title = "Other apps on this PC", ColorHex = "#7C9CFF", Glyph = "",
                Explanation = "Apps Purgo doesn't have notes for, usually ones you installed. Only remove what you recognise." },
            new AppGroup { Key = "protected", Title = "Protected", ColorHex = "#FF7A66", Glyph = "",
                Explanation = "Windows needs these, or removing them causes problems. Purgo won't remove them." },
        };

        foreach (var app in result.Apps)
        {
            var key = app.Risk switch
            {
                RiskLevel.Safe => "safe",
                RiskLevel.ProbablyJunk => "junk",
                RiskLevel.YourCall when app.IsKnown => "yourcall",
                RiskLevel.YourCall => "other",
                _ => "protected",
            };
            var row = new AppRow(app);
            row.PropertyChanged += Row_PropertyChanged;
            _all.Add(row);
            groups.First(g => g.Key == key).Rows.Add(row);
        }

        foreach (var g in groups)
        {
            if (g.Key == "protected" && !_services.Settings.ShowProtectedItems) continue;
            if (g.Rows.Count == 0) continue;
            Groups.Add(g);
        }

        ApplyPreset();
        ApplyFilter();
    }

    private void SetPreset(PcPreset preset)
    {
        if (Preset == preset) return;
        Preset = preset;
        OnPropertyChanged(nameof(IsNewPc));
        OnPropertyChanged(nameof(IsUsedPc));
        _services.Settings.DefaultPreset = preset;
        _services.SaveSettings();
        ApplyPreset();
    }

    /// <summary>Re-ticks the boxes from the preset: new PC = Safe + Probably junk, used PC = Safe only.</summary>
    public void ApplyPreset()
    {
        foreach (var r in _all)
            r.IsSelected = r.CanSelect && (Preset == PcPreset.UsedPc ? r.App.SelectForUsedPc : r.App.SelectForNewPc);
        UpdateSelection();
    }

    public void SelectNone()
    {
        foreach (var r in _all) r.IsSelected = false;
        UpdateSelection();
    }

    public void SetGroupSelection(AppGroup group, bool selected)
    {
        foreach (var r in group.Rows.Where(r => r.CanSelect && r.IsVisible)) r.IsSelected = selected;
        UpdateSelection();
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        foreach (var r in _all) r.IsVisible = r.Matches(q);
        foreach (var g in Groups)
        {
            g.Refresh();
            if (q.Length > 0 && g.IsVisible) g.IsExpanded = true;
        }
    }

    private void Row_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppRow.IsSelected)) UpdateSelection();
    }

    private bool _updating;

    private void UpdateSelection()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            var picked = _all.Where(r => r.IsSelected).ToList();
            var cantComeBack = picked.Count(r => !r.App.CanReinstall);
            SelectionText = picked.Count switch
            {
                0 => "Nothing picked yet",
                1 => "1 app picked",
                _ => $"{picked.Count} apps picked",
            };
            if (cantComeBack > 0)
                SelectionText += $" ({cantComeBack} can't be reinstalled by Purgo)";
            CanRemove = picked.Count > 0 && !IsScanning;
            foreach (var g in Groups) g.Refresh();
        }
        finally
        {
            _updating = false;
        }
    }

    public IReadOnlyList<ScannedApp> Selected => _all.Where(r => r.IsSelected).Select(r => r.App).ToList();

    /// <summary>For the smoke test: how many apps of each kind were found.</summary>
    public IReadOnlyDictionary<string, int> CountsByGroup =>
        _all.GroupBy(r => r.App.Risk.ToString()).ToDictionary(g => g.Key, g => g.Count());
}
