using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Changes;
using Purgo.Core.FreshPc;
using Purgo.Core.Logging;

namespace Purgo.App.ViewModels;

public sealed partial class FreshRow : ObservableObject
{
    public FreshRow(FreshApp app, bool installed)
    {
        App = app;
        IsInstalled = installed;
    }

    public FreshApp App { get; }
    public bool IsInstalled { get; }
    public bool CanSelect => !IsInstalled;

    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial bool IsVisible { get; set; } = true;

    public string Name => App.Name;
    public string Description => App.Description;
    public string StatusText => IsInstalled ? "Already installed" : "From " + App.SourceText;
    public string AutomationName => $"{Name}, {StatusText}";

    public bool Matches(string q) => q.Length == 0
        || Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)
        || Description.Contains(q, StringComparison.CurrentCultureIgnoreCase)
        || App.Category.Contains(q, StringComparison.CurrentCultureIgnoreCase);
}

public sealed partial class FreshGroup : ObservableObject
{
    public required string Title { get; init; }
    public ObservableCollection<FreshRow> Rows { get; } = [];
    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial bool IsVisible { get; set; } = true;

    public void Refresh()
    {
        var visible = Rows.Count(r => r.IsVisible);
        var picked = Rows.Count(r => r.IsSelected);
        var installed = Rows.Count(r => r.IsInstalled);
        var parts = new List<string> { visible == 1 ? "1 app" : $"{visible} apps" };
        if (installed > 0) parts.Add($"{installed} installed");
        if (picked > 0) parts.Add($"{picked} picked");
        CountText = string.Join(" · ", parts);
        IsVisible = visible > 0;
    }
}

public sealed partial class FreshPcViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly List<FreshRow> _all = [];

    public FreshPcViewModel(AppServices services) => _services = services;

    public ObservableCollection<FreshGroup> Groups { get; } = [];

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial bool NoWinget { get; set; }
    [ObservableProperty] public partial string SelectionText { get; set; } = "Nothing picked yet";
    [ObservableProperty] public partial bool CanInstall { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = "";

    partial void OnSearchTextChanged(string value) => Filter();

    public async Task LoadAsync()
    {
        IsLoading = true;
        StatusText = "Checking which apps you already have…";
        try
        {
            NoWinget = !_services.Winget.IsAvailable();
            HashSet<string>? installed = null;
            if (!NoWinget)
                installed = await Task.Run(() => _services.Winget.InstalledIds(Path.GetTempPath()));

            foreach (var r in _all) r.PropertyChanged -= Row_PropertyChanged;
            _all.Clear();
            Groups.Clear();
            foreach (var cat in _services.FreshPc.Apps.GroupBy(a => a.Category))
            {
                var g = new FreshGroup { Title = cat.Key };
                foreach (var a in cat)
                {
                    var row = new FreshRow(a, installed?.Contains(a.PackageId) == true);
                    row.PropertyChanged += Row_PropertyChanged;
                    g.Rows.Add(row);
                    _all.Add(row);
                }
                Groups.Add(g);
            }
            StatusText = NoWinget
                ? "Windows Package Manager (winget) isn't on this PC, so Purgo can't install apps yet."
                : installed is null
                    ? $"{_all.Count} free apps. Purgo couldn't check which you already have; ones you have are skipped when installing."
                    : $"{_all.Count} free apps. {_all.Count(r => r.IsInstalled)} are already on this PC.";
            Filter();
            Update();
        }
        catch (Exception ex)
        {
            _services.Log.Error("Loading Fresh PC failed.", ex);
            StatusText = "Purgo couldn't load the app list. Details are in the log file.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void SelectNone()
    {
        foreach (var r in _all) r.IsSelected = false;
    }

    private void Filter()
    {
        var q = SearchText.Trim();
        foreach (var r in _all) r.IsVisible = r.Matches(q);
        foreach (var g in Groups) g.Refresh();
    }

    private void Row_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FreshRow.IsSelected)) Update();
    }

    private void Update()
    {
        var n = _all.Count(r => r.IsSelected);
        SelectionText = n switch { 0 => "Nothing picked yet", 1 => "1 app to install", _ => $"{n} apps to install" };
        CanInstall = n > 0 && !NoWinget;
        foreach (var g in Groups) g.Refresh();
    }

    public IReadOnlyList<PlannedChange> Plan() => _all.Where(r => r.IsSelected).Select(r => r.App.Plan()).ToList();
}
