using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Purgo.App.Services;
using Purgo.Core.Logging;

namespace Purgo.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppServices _services;

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        ShowProtectedItems = services.Settings.ShowProtectedItems;
        CheckForUpdates = services.Settings.CheckForUpdates;
        DryRun = services.Settings.DryRun;
    }

    public string DataFolder => _services.Paths.Root;
    public string VersionText => AppInfo.DisplayVersion;

    /// <summary>Saved now; used by the Apps page from M2.</summary>
    [ObservableProperty] public partial bool ShowProtectedItems { get; set; }

    /// <summary>Once-a-day check of GitHub Releases when Purgo opens (see UpdateService).</summary>
    [ObservableProperty] public partial bool CheckForUpdates { get; set; }

    /// <summary>Developer setting: record what would happen without changing anything.</summary>
    [ObservableProperty] public partial bool DryRun { get; set; }

    partial void OnDryRunChanged(bool value)
    {
        _services.Settings.DryRun = value;
        _services.SaveSettings();
        _services.Log.Info($"Dry run {(value ? "on" : "off")}.");
    }

    partial void OnShowProtectedItemsChanged(bool value)
    {
        _services.Settings.ShowProtectedItems = value;
        _services.SaveSettings();
    }

    partial void OnCheckForUpdatesChanged(bool value)
    {
        _services.Settings.CheckForUpdates = value;
        _services.SaveSettings();
    }

    [ObservableProperty] public partial string UpdateStatus { get; set; } = "";

    [RelayCommand]
    private async Task CheckNowAsync()
    {
        UpdateStatus = "Checking…";
        var r = await UpdateService.CheckAsync(_services, force: true);
        UpdateStatus = r?.Update is { } u ? $"Purgo {u.Version} is available. Home has a button to get it."
            : r?.Problem ?? $"You have the latest version ({AppInfo.Version}).";
    }

    [RelayCommand]
    private void OpenDataFolder() => ShellLauncher.OpenFolder(_services.Paths.Root, _services.Log);

    [RelayCommand]
    private void OpenLogsFolder() => ShellLauncher.OpenFolder(_services.Paths.LogsDirectory, _services.Log);

    [RelayCommand]
    private void OpenPrivacyPolicy() => ShellLauncher.OpenUrl(AppInfo.PrivacyPolicyUrl, _services.Log);

    [RelayCommand]
    private void OpenDiscord() => ShellLauncher.OpenUrl(AppInfo.DiscordUrl, _services.Log);
}
