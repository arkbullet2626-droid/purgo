using System.Text.Json.Nodes;
using Purgo.Core.Changes;
using Purgo.Core.Platform;

namespace Purgo.Core.Startup;

/// <summary>
/// Turns a startup entry off or on the same way Task Manager and Settings &gt; Apps &gt; Startup do: by writing a flag
/// in Explorer's "StartupApproved" list. The app's own Run entry or shortcut is never touched or deleted, so turning
/// it back on is always possible, from Purgo or from Task Manager.
///
/// Target: { "root", "key" (the StartupApproved subkey), "name", "displayName" }
/// State:  { "enabled": bool, "raw": base64 of the 12-byte flag, or null when there is no flag (= on) }
/// </summary>
public sealed class StartupApprovedHandler : IChangeHandler
{
    public const string KindName = "startup.approved";

    private readonly IRegistry _registry;
    private readonly Func<DateTimeOffset> _clock;

    public StartupApprovedHandler(IRegistry registry, Func<DateTimeOffset>? clock = null)
    {
        _registry = registry;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public string Kind => KindName;

    public static JsonObject TargetFor(StartupEntry e) => new()
    {
        ["root"] = e.ApprovedRoot.ToString(),
        ["key"] = e.ApprovedKey,
        ["name"] = e.Name,
        ["displayName"] = e.DisplayName,
    };

    public static JsonObject Off() => new() { ["enabled"] = false };
    public static JsonObject On() => new() { ["enabled"] = true };

    /// <summary>On unless the flag exists and its first byte is odd (2 = on, 3 = off in practice).</summary>
    public static bool IsEnabled(byte[]? flag) => flag is not { Length: > 0 } || (flag[0] & 1) == 0;

    public JsonObject Detect(JsonObject target)
    {
        var (root, key, name) = Parse(target);
        var v = _registry.GetValue(root, key, name);
        var raw = v.Exists && v.Data is byte[] b ? b : null;
        return new JsonObject
        {
            ["enabled"] = IsEnabled(raw),
            ["raw"] = raw is null ? null : Convert.ToBase64String(raw),
        };
    }

    public void Write(JsonObject target, JsonObject state)
    {
        var (root, key, name) = Parse(target);
        var raw = state["raw"]?.GetValue<string>();
        if (raw is not null)
        {
            // Exact restore of what was there before (undo).
            _registry.SetValue(root, key, name, RegValueKind.Binary, Convert.FromBase64String(raw));
            return;
        }
        var enabled = state["enabled"]?.GetValue<bool>() ?? true;
        if (enabled && !state.ContainsKey("raw"))
        {
            // Turn on: the same flag Task Manager writes.
            _registry.SetValue(root, key, name, RegValueKind.Binary, Flag(0x02, null));
            return;
        }
        if (enabled)
        {
            // Before-state was "no flag at all": remove ours.
            _registry.DeleteValue(root, key, name);
            return;
        }
        _registry.SetValue(root, key, name, RegValueKind.Binary, Flag(0x03, _clock()));
    }

    public bool StatesMatch(JsonObject expected, JsonObject actual) =>
        (expected["enabled"]?.GetValue<bool>() ?? true) == (actual["enabled"]?.GetValue<bool>() ?? true);

    public string DescribeTarget(JsonObject target) => "Startup app " + target["displayName"]?.GetValue<string>();

    /// <summary>12 bytes: state byte, 3 zero bytes, then the time it was turned off (zero when on).</summary>
    internal static byte[] Flag(byte state, DateTimeOffset? when)
    {
        var b = new byte[12];
        b[0] = state;
        if (when is { } w) BitConverter.GetBytes(w.ToFileTime()).CopyTo(b, 4);
        return b;
    }

    private static (RegistryRoot, string, string) Parse(JsonObject t) =>
        (Enum.Parse<RegistryRoot>(t["root"]!.GetValue<string>()), t["key"]!.GetValue<string>(), t["name"]!.GetValue<string>());
}
