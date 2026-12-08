namespace Purgo.Core.Platform;

/// <summary>The registry roots Purgo works with.</summary>
public enum RegistryRoot
{
    LocalMachine,
    CurrentUser,
}

/// <summary>Mirrors the registry value types Purgo reads and writes.</summary>
public enum RegValueKind
{
    String,
    ExpandString,
    DWord,
    QWord,
    MultiString,
    Binary,
}

/// <summary>
/// A registry value as it was at one moment, including "it didn't exist". This is what the change
/// journal stores as the before-state, so undo can put things back exactly, even deleting a value
/// Purgo created.
/// </summary>
public sealed record RegistryValueSnapshot(bool Exists, RegValueKind Kind, object? Data)
{
    public static readonly RegistryValueSnapshot Missing = new(false, RegValueKind.String, null);
}

/// <summary>
/// Everything Core needs from the registry, behind an interface so tests can use an in-memory fake.
/// Always uses the 64-bit view on 64-bit Windows so we see the same keys as Windows itself.
/// </summary>
public interface IRegistry
{
    bool KeyExists(RegistryRoot root, string keyPath);

    RegistryValueSnapshot GetValue(RegistryRoot root, string keyPath, string valueName);

    /// <summary>Creates the key if needed.</summary>
    void SetValue(RegistryRoot root, string keyPath, string valueName, RegValueKind kind, object data);

    /// <summary>Does nothing if the value doesn't exist.</summary>
    void DeleteValue(RegistryRoot root, string keyPath, string valueName);

    IReadOnlyList<string> GetValueNames(RegistryRoot root, string keyPath);

    IReadOnlyList<string> GetSubKeyNames(RegistryRoot root, string keyPath);

    /// <summary>Deletes the key only if it has no values and no subkeys. Used by undo to remove keys Purgo created.</summary>
    void DeleteKeyIfEmpty(RegistryRoot root, string keyPath);
}

public static class RegistryExtensions
{
    public static string? GetString(this IRegistry registry, RegistryRoot root, string keyPath, string valueName)
    {
        var v = registry.GetValue(root, keyPath, valueName);
        return v.Exists ? v.Data as string ?? Convert.ToString(v.Data, System.Globalization.CultureInfo.InvariantCulture) : null;
    }

    public static int? GetInt(this IRegistry registry, RegistryRoot root, string keyPath, string valueName)
    {
        var v = registry.GetValue(root, keyPath, valueName);
        if (!v.Exists || v.Data is null) return null;
        return v.Data switch
        {
            int i => i,
            long l when l is >= int.MinValue and <= int.MaxValue => (int)l,
            string s when int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }
}
