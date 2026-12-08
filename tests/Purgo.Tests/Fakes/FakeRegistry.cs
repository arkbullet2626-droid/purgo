using Purgo.Core.Platform;

namespace Purgo.Tests.Fakes;

/// <summary>In-memory registry. Key paths are case-insensitive, like the real one.</summary>
public sealed class FakeRegistry : IRegistry
{
    private readonly Dictionary<string, Dictionary<string, (RegValueKind Kind, object Data)>> _keys =
        new(StringComparer.OrdinalIgnoreCase);

    private static string K(RegistryRoot root, string path) => root + "\\" + path.Trim('\\');

    public FakeRegistry With(RegistryRoot root, string keyPath, string name, object data, RegValueKind? kind = null)
    {
        SetValue(root, keyPath, name, kind ?? (data is int ? RegValueKind.DWord : data is long ? RegValueKind.QWord : RegValueKind.String), data);
        return this;
    }

    public bool KeyExists(RegistryRoot root, string keyPath) => _keys.ContainsKey(K(root, keyPath));

    public RegistryValueSnapshot GetValue(RegistryRoot root, string keyPath, string valueName) =>
        _keys.TryGetValue(K(root, keyPath), out var values) && values.TryGetValue(valueName, out var v)
            ? new RegistryValueSnapshot(true, v.Kind, v.Data)
            : RegistryValueSnapshot.Missing;

    public void SetValue(RegistryRoot root, string keyPath, string valueName, RegValueKind kind, object data)
    {
        if (FailWritesTo is not null && string.Equals(FailWritesTo, valueName, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Access is denied.");
        if (IgnoreWritesTo is not null && string.Equals(IgnoreWritesTo, valueName, StringComparison.OrdinalIgnoreCase))
            return;
        var key = K(root, keyPath);
        if (!_keys.TryGetValue(key, out var values))
            _keys[key] = values = new Dictionary<string, (RegValueKind, object)>(StringComparer.OrdinalIgnoreCase);
        values[valueName] = (kind, data);
    }

    public void DeleteValue(RegistryRoot root, string keyPath, string valueName)
    {
        if (FailWritesTo is not null && string.Equals(FailWritesTo, valueName, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Access is denied.");
        if (_keys.TryGetValue(K(root, keyPath), out var values))
            values.Remove(valueName);
    }

    public IReadOnlyList<string> GetValueNames(RegistryRoot root, string keyPath) =>
        _keys.TryGetValue(K(root, keyPath), out var values) ? values.Keys.ToList() : [];

    public void DeleteKeyIfEmpty(RegistryRoot root, string keyPath)
    {
        var key = K(root, keyPath);
        if (_keys.TryGetValue(key, out var values) && values.Count == 0 && GetSubKeyNames(root, keyPath).Count == 0)
            _keys.Remove(key);
    }

    /// <summary>Makes the next SetValue on this value name throw, to simulate access denied.</summary>
    public string? FailWritesTo { get; set; }

    /// <summary>Makes writes silently not stick (like a policy reverting them).</summary>
    public string? IgnoreWritesTo { get; set; }

    public IReadOnlyList<string> GetSubKeyNames(RegistryRoot root, string keyPath)
    {
        var prefix = K(root, keyPath) + "\\";
        return _keys.Keys
            .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(k => k[prefix.Length..].Split('\\')[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
