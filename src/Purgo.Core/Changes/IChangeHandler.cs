using System.Text.Json.Nodes;

namespace Purgo.Core.Changes;

/// <summary>
/// Knows how to read and write one kind of thing (a registry value, a service start type, an app package...).
///
/// The engine builds the whole Detect → Apply → Revert cycle on top of these three operations:
/// apply = remember Detect(), Write(desired), confirm with Detect();
/// revert = Write(the remembered before-state), confirm with Detect().
/// States are JSON so they can be stored in the change journal and restored after a reboot or a new Purgo version.
/// </summary>
public interface IChangeHandler
{
    /// <summary>Stable identifier stored in the journal, e.g. "registry.value". Never rename once shipped.</summary>
    string Kind { get; }

    /// <summary>Reads the current state of the target.</summary>
    JsonObject Detect(JsonObject target);

    /// <summary>Makes the target match <paramref name="state"/> (which may mean deleting it).</summary>
    void Write(JsonObject target, JsonObject state);

    /// <summary>True if two states mean the same thing (e.g. ignoring bookkeeping fields).</summary>
    bool StatesMatch(JsonObject expected, JsonObject actual);

    /// <summary>Short text for logs and the report, e.g. @"HKCU\Software\...\Enabled". No personal data.</summary>
    string DescribeTarget(JsonObject target);

    /// <summary>
    /// If a change fails halfway, should the engine write the before-state back straight away?
    /// True for settings. False for apps: putting an app back means a download, which should only happen
    /// when the person asks for it in the Undo Center.
    /// </summary>
    bool RestoreAfterFailedApply => true;
}

/// <summary>
/// A last line of defence: refuses changes to protected things (the never-touch list) even if a catalog asks.
/// </summary>
public interface IChangeGuard
{
    /// <summary>Returns a plain-English reason if the change must be refused, otherwise null.</summary>
    string? Check(PlannedChange change);
}

public sealed class AllowAllGuard : IChangeGuard
{
    public static readonly AllowAllGuard Instance = new();
    public string? Check(PlannedChange change) => null;
}

/// <summary>Looks up handlers by <see cref="IChangeHandler.Kind"/>.</summary>
public sealed class ChangeHandlerSet
{
    private readonly Dictionary<string, IChangeHandler> _handlers = new(StringComparer.Ordinal);

    public ChangeHandlerSet(IEnumerable<IChangeHandler> handlers)
    {
        foreach (var h in handlers)
            _handlers[h.Kind] = h;
    }

    public IChangeHandler Get(string kind) =>
        _handlers.TryGetValue(kind, out var h)
            ? h
            : throw new InvalidOperationException($"No handler for change kind '{kind}'.");

    public bool Has(string kind) => _handlers.ContainsKey(kind);
}
