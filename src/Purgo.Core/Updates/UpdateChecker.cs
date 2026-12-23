using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Purgo.Core.Updates;

/// <summary>A newer Purgo on GitHub: its version and the release page to open in the browser.</summary>
public sealed record UpdateInfo(string Version, string Url);

/// <summary>Result of an update check. <see cref="Problem"/> is set when the check couldn't be done.</summary>
public sealed record UpdateCheckResult(UpdateInfo? Update, string? Problem)
{
    public bool UpToDate => Update is null && Problem is null;
}

/// <summary>
/// Asks GitHub for Purgo's latest release. It only reads the version number and the release page link:
/// Purgo never downloads or runs anything itself, the person downloads the new installer in their browser.
/// The request carries no personal data (a generic User-Agent, no IDs, no cookies).
/// </summary>
public static class UpdateChecker
{
    public const string Owner = "arkbullet2626-droid";
    public const string Repo = "purgo";
    public static readonly Uri LatestReleaseApi = new($"https://api.github.com/repos/{Owner}/{Repo}/releases/latest");
    public static readonly string ReleasesPage = $"https://github.com/{Owner}/{Repo}/releases";

    /// <summary>Check at most this often when Purgo opens.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(20);

    public static bool IsDue(DateTimeOffset? lastCheckUtc, DateTimeOffset nowUtc) =>
        lastCheckUtc is not DateTimeOffset last || nowUtc - last >= CheckInterval || last > nowUtc;

    public static async Task<UpdateCheckResult> CheckAsync(HttpMessageHandler handler, string currentVersion, CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient(handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(10) };
            using var req = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
            req.Headers.UserAgent.ParseAdd("Purgo-UpdateCheck");
            req.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                return new(null, "No published release was found on GitHub yet.");
            if (!resp.IsSuccessStatusCode)
                return new(null, $"GitHub answered {(int)resp.StatusCode}. Try again later.");
            var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return Evaluate(json, currentVersion);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(null, "GitHub didn't answer in time. Check your internet connection.");
        }
        catch (HttpRequestException)
        {
            return new(null, "Couldn't reach GitHub. Check your internet connection.");
        }
    }

    /// <summary>Reads GitHub's "latest release" JSON and decides whether it's newer than <paramref name="currentVersion"/>.</summary>
    public static UpdateCheckResult Evaluate(string json, string currentVersion)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True)
                return new(null, null);
            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() : null;
            if (string.IsNullOrWhiteSpace(tag) || !TryParse(tag, out _))
                return new(null, "GitHub's latest release has no version number Purgo understands.");
            var url = root.TryGetProperty("html_url", out var u) ? u.GetString() : null;
            // Only ever open Purgo's own release pages.
            if (url is null || !url.StartsWith($"https://github.com/{Owner}/{Repo}/releases/", StringComparison.OrdinalIgnoreCase))
                url = ReleasesPage;
            var version = tag.TrimStart('v', 'V');
            return IsNewer(version, currentVersion) ? new(new UpdateInfo(version, url), null) : new(null, null);
        }
        catch (JsonException)
        {
            return new(null, "GitHub sent something Purgo couldn't read.");
        }
    }

    /// <summary>
    /// True when <paramref name="latest"/> is a later version. A preview ("1.0.0-rc1") counts as older than
    /// the same number without a suffix ("1.0.0"), so testers get told when the final version is out.
    /// </summary>
    public static bool IsNewer(string latest, string current)
    {
        if (!TryParse(latest, out var l) || !TryParse(current, out var c)) return false;
        var cmp = l.Number.CompareTo(c.Number);
        if (cmp != 0) return cmp > 0;
        if (c.Suffix.Length > 0 && l.Suffix.Length == 0) return true;
        if (c.Suffix.Length > 0 && l.Suffix.Length > 0) return string.CompareOrdinal(l.Suffix, c.Suffix) > 0;
        return false;
    }

    private static bool TryParse(string text, out (Version Number, string Suffix) result)
    {
        result = default;
        var s = text.Trim().TrimStart('v', 'V');
        var plus = s.IndexOf('+');
        if (plus >= 0) s = s[..plus];
        var dash = s.IndexOf('-');
        var core = dash >= 0 ? s[..dash] : s;
        var suffix = dash >= 0 ? s[(dash + 1)..] : "";
        var parts = core.Split('.');
        if (parts.Length is < 2 or > 3) return false;
        var nums = new int[3];
        for (var i = 0; i < parts.Length; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out nums[i])) return false;
        result = (new Version(nums[0], nums[1], nums[2]), suffix);
        return true;
    }
}
