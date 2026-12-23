using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Purgo.App.Services;
using Purgo.Core.Logging;
using Purgo.Core.SystemInfo;

namespace Purgo.App.ViewModels;

public sealed partial class HomeViewModel : ObservableObject
{
    private readonly AppServices _services;

    public HomeViewModel(AppServices services) => _services = services;

    [ObservableProperty] public partial bool IsLoading { get; set; } = true;
    [ObservableProperty] public partial string WindowsName { get; set; } = "Checking…";
    [ObservableProperty] public partial string EditionText { get; set; } = "";
    [ObservableProperty] public partial string VersionText { get; set; } = "";
    [ObservableProperty] public partial string FreeSpaceText { get; set; } = "";
    [ObservableProperty] public partial double FreeSpacePercentUsed { get; set; }
    [ObservableProperty] public partial bool ShowDiskBar { get; set; }
    [ObservableProperty] public partial string LastSessionText { get; set; } = "";

    [ObservableProperty] public partial bool ShowNotElevated { get; set; }
    [ObservableProperty] public partial bool ShowDifferentUser { get; set; }
    [ObservableProperty] public partial bool ShowUnsupported { get; set; }
    [ObservableProperty] public partial string UnsupportedText { get; set; } = "";
    [ObservableProperty] public partial bool ShowWindowsUpdated { get; set; }
    [ObservableProperty] public partial bool ShowFallbackFolder { get; set; }
    [ObservableProperty] public partial bool HasWarnings { get; set; }
    [ObservableProperty] public partial string PresetText { get; set; } = "";
    [ObservableProperty] public partial bool ShowUpdate { get; set; }
    [ObservableProperty] public partial string UpdateText { get; set; } = "";
    public string? UpdateUrl { get; private set; }

    /// <summary>Shows the "newer version" note from the last check, then checks GitHub in the background if it's due.</summary>
    public async Task RefreshUpdateAsync()
    {
        Show(UpdateService.Known(_services));
        var result = await UpdateService.CheckAsync(_services, force: false);
        if (result is not null) Show(result.Update);

        void Show(Purgo.Core.Updates.UpdateInfo? u)
        {
            ShowUpdate = u is not null;
            UpdateUrl = u?.Url;
            UpdateText = u is null ? "" : $"Purgo {u.Version} is out. You have {AppInfo.Version}. Download the new installer from GitHub and run it; your settings and change history are kept.";
        }
    }

    public void RefreshPreset() => PresetText = _services.Settings.DefaultPreset switch
    {
        Purgo.Core.Settings.PcPreset.NewPc => "Set up for a new PC",
        Purgo.Core.Settings.PcPreset.UsedPc => "Set up for a PC in use",
        _ => "Asks what kind of PC first",
    };

    public async Task LoadAsync()
    {
        RefreshPreset();
        IsLoading = true;
        SystemSummary summary;
        try
        {
            summary = await Task.Run(() => _services.SystemSummary.Get(_services.Settings));
        }
        catch (Exception ex)
        {
            _services.Log.Error("Could not load the system summary.", ex);
            WindowsName = "Couldn't read system details";
            IsLoading = false;
            return;
        }

        var w = summary.Windows;
        _services.Log.Info($"System: build {w.FullBuild}, edition {w.EditionId}, supported={w.IsSupported}, elevated={summary.Elevation.IsElevated}, differentUser={summary.Elevation.RunningAsDifferentUser}.");

        WindowsName = w.ProductName;
        EditionText = w.Edition switch
        {
            WindowsEdition.Home => "Home",
            WindowsEdition.Pro => "Pro",
            WindowsEdition.Enterprise => "Enterprise",
            WindowsEdition.Education => "Education",
            WindowsEdition.Other => w.EditionId,
            _ => "Unknown",
        };
        VersionText = string.IsNullOrEmpty(w.DisplayVersion)
            ? $"Build {w.FullBuild}"
            : $"{w.DisplayVersion} (build {w.FullBuild})";

        var d = summary.SystemDrive;
        if (d.FreeBytes >= 0 && d.TotalBytes > 0)
        {
            var drive = d.DriveName.TrimEnd('\\');
            FreeSpaceText = $"{ByteFormatter.Format(d.FreeBytes)} free of {ByteFormatter.Format(d.TotalBytes)} on {drive}";
            FreeSpacePercentUsed = Math.Round((1 - d.FreeFraction) * 100, 1);
            ShowDiskBar = true;
        }
        else
        {
            FreeSpaceText = "Unknown";
            ShowDiskBar = false;
        }

        LastSessionText = summary.LastSessionUtc is DateTimeOffset last
            ? last.ToLocalTime().ToString("dddd, MMMM d, yyyy 'at' h:mm tt", CultureInfo.CurrentCulture)
            : "Purgo hasn't changed anything on this PC yet";

        ShowNotElevated = !summary.Elevation.IsElevated;
        ShowDifferentUser = summary.Elevation.IsElevated && summary.Elevation.RunningAsDifferentUser;
        ShowUnsupported = !w.IsSupported;
        UnsupportedText = w.UnsupportedReason ?? "";
        ShowWindowsUpdated = summary.BuildChangedSinceLastSession;
        ShowFallbackFolder = _services.UsingFallbackDataFolder;
        HasWarnings = ShowNotElevated || ShowDifferentUser || ShowUnsupported || ShowWindowsUpdated || ShowFallbackFolder;
        IsLoading = false;
    }
}
