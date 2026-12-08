using System.Globalization;
using System.Text.Json.Nodes;
using Purgo.Core.Platform;

namespace Purgo.Core.Changes;

/// <summary>
/// Sets or deletes one registry value, and puts it back exactly: same type, same data, or deleted again if it
/// didn't exist. If Purgo had to create the key, undo removes it again when it's empty.
///
/// Target: { "root": "LocalMachine" | "CurrentUser", "key": "SOFTWARE\\...", "name": "ValueName" }
/// State:  { "exists": true, "type": "DWord", "data": 1 }  or  { "exists": false, "keyExists": false }
/// </summary>
public sealed class RegistryValueHandler : IChangeHandler
{
    public const string KindName = "registry.value";

    private readonly IRegistry _registry;

    public RegistryValueHandler(IRegistry registry) => _registry = registry;

    public string Kind => KindName;

    // ---- Helpers to build targets/states (used by catalogs and tests) ----

    public static JsonObject TargetFor(RegistryRoot root, string key, string name) => new()
    {
        ["root"] = root.ToString(),
        ["key"] = key,
        ["name"] = name,
    };

    public static JsonObject DWord(int value) => new() { ["exists"] = true, ["type"] = nameof(RegValueKind.DWord), ["data"] = value };

    public static JsonObject String(string value) => new() { ["exists"] = true, ["type"] = nameof(RegValueKind.String), ["data"] = value };

    public static JsonObject Deleted() => new() { ["exists"] = false };

    public static PlannedChange Plan(RegistryRoot root, string key, string name, JsonObject desired,
        string title, string description, string group = "Other") =>
        new(KindName, TargetFor(root, key, name), desired, title, description, Group: group);

    // ---- IChangeHandler ----

    public JsonObject Detect(JsonObject target)
    {
        var (root, key, name) = Parse(target);
        var snapshot = _registry.GetValue(root, key, name);
        if (!snapshot.Exists)
            return new JsonObject { ["exists"] = false, ["keyExists"] = _registry.KeyExists(root, key) };

        return new JsonObject
        {
            ["exists"] = true,
            ["type"] = snapshot.Kind.ToString(),
            ["data"] = DataToJson(snapshot.Kind, snapshot.Data),
        };
    }

    public void Write(JsonObject target, JsonObject state)
    {
        var (root, key, name) = Parse(target);
        if (state["exists"]?.GetValue<bool>() == true)
        {
            var kind = Enum.Parse<RegValueKind>(state["type"]!.GetValue<string>());
            _registry.SetValue(root, key, name, kind, DataFromJson(kind, state["data"]));
            return;
        }

        _registry.DeleteValue(root, key, name);
        // Undo of a value whose key Purgo created: tidy up the key too, but only if nothing else is in it.
        if (state["keyExists"]?.GetValue<bool>() == false)
            _registry.DeleteKeyIfEmpty(root, key);
    }

    public bool StatesMatch(JsonObject expected, JsonObject actual)
    {
        var e = expected["exists"]?.GetValue<bool>() ?? false;
        var a = actual["exists"]?.GetValue<bool>() ?? false;
        if (e != a) return false;
        if (!e) return true; // "keyExists" is bookkeeping, not part of the meaning
        return string.Equals(expected["type"]?.GetValue<string>(), actual["type"]?.GetValue<string>(), StringComparison.Ordinal)
               && JsonNode.DeepEquals(expected["data"], actual["data"]);
    }

    public string DescribeTarget(JsonObject target)
    {
        var (root, key, name) = Parse(target);
        var hive = root == RegistryRoot.LocalMachine ? "HKLM" : "HKCU";
        return $@"{hive}\{key}\{name}";
    }

    private static (RegistryRoot Root, string Key, string Name) Parse(JsonObject target) =>
        (Enum.Parse<RegistryRoot>(target["root"]!.GetValue<string>()),
         target["key"]!.GetValue<string>(),
         target["name"]?.GetValue<string>() ?? "");

    internal static JsonNode? DataToJson(RegValueKind kind, object? data) => kind switch
    {
        RegValueKind.DWord => JsonValue.Create(Convert.ToInt32(data, CultureInfo.InvariantCulture)),
        RegValueKind.QWord => JsonValue.Create(Convert.ToInt64(data, CultureInfo.InvariantCulture)),
        RegValueKind.MultiString => new JsonArray(((string[])(data ?? Array.Empty<string>())).Select(s => (JsonNode?)JsonValue.Create(s)).ToArray()),
        RegValueKind.Binary => JsonValue.Create(Convert.ToBase64String((byte[])(data ?? Array.Empty<byte>()))),
        _ => JsonValue.Create(Convert.ToString(data, CultureInfo.InvariantCulture) ?? ""),
    };

    internal static object DataFromJson(RegValueKind kind, JsonNode? node) => kind switch
    {
        RegValueKind.DWord => node!.GetValue<int>(),
        RegValueKind.QWord => node!.GetValue<long>(),
        RegValueKind.MultiString => node!.AsArray().Select(n => n!.GetValue<string>()).ToArray(),
        RegValueKind.Binary => Convert.FromBase64String(node!.GetValue<string>()),
        _ => node?.GetValue<string>() ?? "",
    };
}
