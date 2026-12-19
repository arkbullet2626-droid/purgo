using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Purgo.Core.Changes;
using Purgo.Core.Platform;

namespace Purgo.Core.Privacy;

/// <summary>How sure Purgo is that a tweak is right for most people.</summary>
public enum TweakLevel
{
    /// <summary>Nobody misses it. Ticked on new and used PCs.</summary>
    Recommended = 0,
    /// <summary>Changes something some people use. Ticked on new PCs only.</summary>
    Optional = 1,
    /// <summary>Changes something many people use. Never ticked for you.</summary>
    YourCall = 2,
}

/// <summary>One registry value a tweak sets. Always a DWORD.</summary>
public sealed class TweakValue
{
    public RegistryRoot Root { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int Data { get; set; }
}

public sealed class Tweak
{
    public string Id { get; set; } = "";
    public string Category { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string IfChanged { get; set; } = "";
    public string? Note { get; set; }
    public TweakLevel Level { get; set; } = TweakLevel.YourCall;
    /// <summary>"any", "10" or "11".</summary>
    public string Windows { get; set; } = "any";
    public List<TweakValue> Values { get; set; } = [];
    public string? Source { get; set; }

    public bool SelectNew => Level is TweakLevel.Recommended or TweakLevel.Optional;
    public bool SelectUsed => Level == TweakLevel.Recommended;

    /// <summary>Windows 11 is build 22000 and later.</summary>
    public bool AppliesTo(int build) => Windows switch
    {
        "11" => build >= 22000,
        "10" => build is > 0 and < 22000,
        _ => true,
    };

    public IReadOnlyList<PlannedChange> Plan() => Values.Select((v, i) => RegistryValueHandler.Plan(
            v.Root, v.Key, v.Name, RegistryValueHandler.DWord(v.Data),
            Values.Count == 1 ? Name : $"{Name} ({i + 1} of {Values.Count})",
            IfChanged, group: Category))
        .ToList();
}

/// <summary>The privacy tweak list that ships inside Purgo. Never downloaded.</summary>
public sealed class TweakCatalog
{
    public int SchemaVersion { get; set; }
    public List<Tweak> Tweaks { get; set; } = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static TweakCatalog Empty => new();

    public static TweakCatalog Parse(string json)
    {
        var c = JsonSerializer.Deserialize<TweakCatalog>(json, JsonOptions) ?? throw new JsonException("Empty tweak list.");
        foreach (var t in c.Tweaks)
        {
            if (string.IsNullOrWhiteSpace(t.Id) || t.Values.Count == 0)
                throw new JsonException($"Tweak '{t.Id}' has no values.");
            if (t.Windows is not ("any" or "10" or "11"))
                throw new JsonException($"Tweak '{t.Id}' has an unknown Windows version '{t.Windows}'.");
            foreach (var v in t.Values)
            {
                // Only the two hives Purgo understands, and no odd paths.
                if (v.Root is not (RegistryRoot.CurrentUser or RegistryRoot.LocalMachine)
                    || string.IsNullOrWhiteSpace(v.Key) || string.IsNullOrWhiteSpace(v.Name)
                    || v.Key.Contains("..", StringComparison.Ordinal) || v.Key.StartsWith('\\'))
                    throw new JsonException($"Tweak '{t.Id}' has an invalid registry value.");
            }
        }
        return c;
    }

    public static TweakCatalog LoadEmbedded()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Purgo.Core.catalog.tweaks.json")
            ?? throw new InvalidOperationException("The privacy list is missing from this build.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }
}

/// <summary>A tweak and whether it's already in place on this PC.</summary>
public sealed record TweakState(Tweak Tweak, bool IsDone, int ValuesDone);

/// <summary>Checks which tweaks are already set, reading the registry only.</summary>
public sealed class TweakScanner
{
    private readonly IRegistry _registry;
    private readonly TweakCatalog _catalog;

    public TweakScanner(IRegistry registry, TweakCatalog catalog)
    {
        _registry = registry;
        _catalog = catalog;
    }

    public IReadOnlyList<TweakState> Scan(int build) => _catalog.Tweaks
        .Where(t => t.AppliesTo(build))
        .Select(t =>
        {
            var done = t.Values.Count(IsSet);
            return new TweakState(t, done == t.Values.Count, done);
        })
        .ToList();

    private bool IsSet(TweakValue v)
    {
        try
        {
            var s = _registry.GetValue(v.Root, v.Key, v.Name);
            return s.Exists && s.Kind == RegValueKind.DWord && Convert.ToInt32(s.Data) == v.Data;
        }
        catch
        {
            return false;
        }
    }
}
