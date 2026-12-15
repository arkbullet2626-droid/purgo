using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Purgo.Core.Apps;

public sealed class ReinstallInfo
{
    /// <summary>Microsoft Store product ID, e.g. "9WZDNCRFHVFW". Reinstalled with winget --source msstore.</summary>
    public string? StoreId { get; set; }
    /// <summary>winget package ID from the community repo, e.g. "Spotify.Spotify".</summary>
    public string? WingetId { get; set; }
}

public sealed class CatalogMatch
{
    /// <summary>Store package name. A trailing "*" matches any name starting with the rest.</summary>
    public string? Store { get; set; }
    /// <summary>Regular expression on a program's display name (case-insensitive).</summary>
    public string? Program { get; set; }
    /// <summary>Optional regular expression on the publisher (case-insensitive).</summary>
    public string? Publisher { get; set; }
}

/// <summary>One entry in catalog/apps.json.</summary>
public sealed class CatalogEntry
{
    public string Id { get; set; } = "";
    public CatalogMatch Match { get; set; } = new();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string IfRemoved { get; set; } = "";
    public string Category { get; set; } = "Other";
    public RiskLevel Risk { get; set; } = RiskLevel.YourCall;
    public bool SelectNew { get; set; }
    public bool SelectUsed { get; set; }
    public ReinstallInfo? Reinstall { get; set; }
    /// <summary>Where the idea came from, e.g. "WinUtil". Shown in the README credits.</summary>
    public string? Source { get; set; }

    internal Regex? ProgramRegex { get; set; }
    internal Regex? PublisherRegex { get; set; }

    public bool Matches(InstalledApp app)
    {
        if (app.Source == AppSource.Store)
        {
            if (Match.Store is null) return false;
            return Match.Store.EndsWith('*')
                ? app.Id.StartsWith(Match.Store[..^1], StringComparison.OrdinalIgnoreCase)
                : string.Equals(app.Id, Match.Store, StringComparison.OrdinalIgnoreCase);
        }
        if (ProgramRegex is null || !ProgramRegex.IsMatch(app.DisplayName)) return false;
        return PublisherRegex is null || PublisherRegex.IsMatch(app.Publisher);
    }
}

/// <summary>The app list that ships inside Purgo. Never downloaded.</summary>
public sealed class AppCatalog
{
    public int SchemaVersion { get; set; }
    public List<CatalogEntry> Apps { get; set; } = [];

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static AppCatalog Parse(string json)
    {
        var catalog = JsonSerializer.Deserialize<AppCatalog>(json, JsonOptions) ?? throw new JsonException("Empty catalog.");
        foreach (var e in catalog.Apps)
        {
            if (e.Match.Program is not null)
                e.ProgramRegex = new Regex(e.Match.Program, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
            if (e.Match.Publisher is not null)
                e.PublisherRegex = new Regex(e.Match.Publisher, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
            // Safety rules that hold whatever the file says:
            if (e.Risk != RiskLevel.Safe) e.SelectUsed = false;               // used PCs: only "Safe" is pre-selected
            if (e.Risk is RiskLevel.YourCall or RiskLevel.Protected) e.SelectNew = false;
        }
        return catalog;
    }

    /// <summary>Loads the copy of catalog/apps.json embedded in Purgo.Core.</summary>
    public static AppCatalog LoadEmbedded()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Purgo.Core.catalog.apps.json")
            ?? throw new InvalidOperationException("The app catalog is missing from this build.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Used only if the embedded list can't be read: every app then counts as unknown ("Your call").</summary>
    public static AppCatalog Empty => new();

    public CatalogEntry? Find(InstalledApp app) => Apps.FirstOrDefault(e => e.Matches(app));
}
