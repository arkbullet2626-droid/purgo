using Purgo.Core.Logging;
using Purgo.Core.Updates;

namespace Purgo.App.Services;

/// <summary>
/// Purgo's only network call of its own: "is there a newer version on GitHub?". It never downloads anything;
/// Home shows a note with a button that opens the release page in the browser.
/// </summary>
public static class UpdateService
{
    private static readonly HttpClientHandler Handler = new() { UseCookies = false, AllowAutoRedirect = true };

    /// <summary>The update to tell the person about, remembered from the last check, if it's still newer.</summary>
    public static UpdateInfo? Known(AppServices s)
    {
        var v = s.Settings.AvailableUpdateVersion;
        var url = s.Settings.AvailableUpdateUrl;
        if (v is null || url is null) return null;
        if (UpdateChecker.IsNewer(v, AppInfo.Version)) return new UpdateInfo(v, url);
        s.Settings.AvailableUpdateVersion = null;   // already installed
        s.Settings.AvailableUpdateUrl = null;
        s.SaveSettings();
        return null;
    }

    /// <summary>Checks GitHub when the setting is on and a day has passed, or always when <paramref name="force"/>.</summary>
    public static async Task<UpdateCheckResult?> CheckAsync(AppServices s, bool force)
    {
        if (!force && (!s.Settings.CheckForUpdates || !UpdateChecker.IsDue(s.Settings.LastUpdateCheckUtc, DateTimeOffset.UtcNow)))
            return null;
        UpdateCheckResult result;
        try
        {
            result = await UpdateChecker.CheckAsync(Handler, AppInfo.Version);
        }
        catch (Exception ex)
        {
            s.Log.Warn("Update check failed: " + ex.Message);
            return new UpdateCheckResult(null, "The update check didn't work. Try again later.");
        }
        s.Settings.LastUpdateCheckUtc = DateTimeOffset.UtcNow;
        s.Settings.AvailableUpdateVersion = result.Update?.Version;
        s.Settings.AvailableUpdateUrl = result.Update?.Url;
        s.SaveSettings();
        s.Log.Info(result.Update is not null ? $"Update available: {result.Update.Version}."
            : result.Problem is not null ? "Update check: " + result.Problem : "Update check: up to date.");
        return result;
    }
}
