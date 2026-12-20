using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Purgo.Core.Startup;

public enum StartupLevel
{
    /// <summary>Nobody misses it at sign-in. Suggested on new and used PCs.</summary>
    Safe = 0,
    /// <summary>Some people want it running. Suggested on new PCs only.</summary>
    Optional = 1,
    /// <summary>Unknown, or many people rely on it. Never suggested.</summary>
    YourCall = 2,
    /// <summary>Drivers, security, typing. Purgo won't turn it off.</summary>
    Keep = 3,
}

public sealed class StartupHint
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Match { get; set; } = "";
    public string Hint { get; set; } = "";
    public StartupLevel Level { get; set; } = StartupLevel.YourCall;
    internal Regex? Regex { get; set; }

    public bool SuggestNew => Level is StartupLevel.Safe or StartupLevel.Optional;
    public bool SuggestUsed => Level == StartupLevel.Safe;
}

/// <summary>Plain-English notes for well-known startup apps. Ships inside Purgo; never downloaded.</summary>
public sealed class StartupHints
{
    public int SchemaVersion { get; set; }
    public List<StartupHint> Hints { get; set; } = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static StartupHints Empty => new();

    public static StartupHints Parse(string json)
    {
        var h = JsonSerializer.Deserialize<StartupHints>(json, JsonOptions) ?? throw new JsonException("Empty startup list.");
        foreach (var x in h.Hints)
            x.Regex = new Regex(x.Match, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
        return h;
    }

    public static StartupHints LoadEmbedded()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Purgo.Core.catalog.startup.json")
            ?? throw new InvalidOperationException("The startup list is missing from this build.");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    /// <summary>First hint whose pattern matches the entry's name or command.</summary>
    public StartupHint? Find(StartupEntry e)
    {
        foreach (var h in Hints)
        {
            try
            {
                if (h.Regex!.IsMatch(e.Name) || h.Regex.IsMatch(e.Command)) return h;
            }
            catch (RegexMatchTimeoutException) { }
        }
        return null;
    }
}
