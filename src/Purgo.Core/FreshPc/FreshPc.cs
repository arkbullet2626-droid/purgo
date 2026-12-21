using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Purgo.Core.Apps;
using Purgo.Core.Changes;

namespace Purgo.Core.FreshPc;

public sealed class FreshApp
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string? WingetId { get; set; }
    public string? StoreId { get; set; }

    public ReinstallInfo Package => new() { WingetId = WingetId, StoreId = StoreId };
    /// <summary>The ID winget reports for it once installed.</summary>
    public string PackageId => StoreId ?? WingetId ?? "";
    public string SourceText => StoreId is not null ? "Microsoft Store" : "winget";

    public PlannedChange Plan() => new(
        WingetPackageHandler.KindName,
        WingetPackageHandler.TargetFor(this),
        WingetPackageHandler.Installed(),
        "Install " + Name,
        $"{Description} Downloaded from the {(StoreId is not null ? "Microsoft Store" : "winget catalog")}. By installing it you accept its own license.",
        Group: Category);
}

/// <summary>The Fresh PC app list that ships inside Purgo. Never downloaded.</summary>
public sealed class FreshPcCatalog
{
    public int SchemaVersion { get; set; }
    public List<FreshApp> Apps { get; set; } = [];

    public static FreshPcCatalog Empty => new();

    public static FreshPcCatalog Parse(string json)
    {
        var c = JsonSerializer.Deserialize<FreshPcCatalog>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
                ?? throw new JsonException("Empty Fresh PC list.");
        foreach (var a in c.Apps)
        {
            if ((a.WingetId is null) == (a.StoreId is null))
                throw new JsonException($"'{a.Id}' needs exactly one of wingetId or storeId.");
            if (!Winget.LooksLikeId(a.PackageId))
                throw new JsonException($"'{a.Id}' has an invalid ID.");
        }
        return c;
    }

    public static FreshPcCatalog LoadEmbedded()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Purgo.Core.catalog.freshpc.json")
            ?? throw new InvalidOperationException("The Fresh PC list is missing from this build.");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }
}

/// <summary>
/// Installs an app with winget. Undo uninstalls it with winget. If the app was already installed, the engine sees
/// "already set" and Purgo never uninstalls something it didn't install.
///
/// Target: { "name", "wingetId"?, "storeId"? }
/// State:  { "installed": bool }
/// </summary>
public sealed class WingetPackageHandler : IChangeHandler
{
    public const string KindName = "winget.package";

    /// <summary>APPINSTALLER_CLI_ERROR_INSTALL_REBOOT_REQUIRED_TO_FINISH: installed, finishes after a restart.</summary>
    internal const int RebootRequired = unchecked((int)0x8A150109);

    private readonly Winget _winget;

    public WingetPackageHandler(Winget winget) => _winget = winget;

    public string Kind => KindName;

    public static JsonObject TargetFor(FreshApp a) => new()
    {
        ["name"] = a.Name,
        ["wingetId"] = a.WingetId,
        ["storeId"] = a.StoreId,
    };

    public static JsonObject Installed() => new() { ["installed"] = true };

    private static ReinstallInfo Info(JsonObject t) => new()
    {
        WingetId = t["wingetId"]?.GetValue<string>(),
        StoreId = t["storeId"]?.GetValue<string>(),
    };

    public JsonObject Detect(JsonObject target) => new() { ["installed"] = _winget.IsInstalled(Info(target)) };

    public void Write(JsonObject target, JsonObject state)
    {
        var info = Info(target);
        var install = state["installed"]?.GetValue<bool>() ?? false;
        var r = install ? _winget.Install(info) : _winget.Uninstall(info);
        if (r.TimedOut)
            throw new InvalidOperationException(install ? "The install took longer than 15 minutes." : "The uninstall took longer than 15 minutes.");
        if (r.ExitCode != 0 && r.ExitCode != RebootRequired)
            throw new InvalidOperationException($"winget couldn't {(install ? "install" : "uninstall")} it (code 0x{r.ExitCode:X8}). Check your internet connection and try again.");
    }

    public bool StatesMatch(JsonObject expected, JsonObject actual) =>
        (expected["installed"]?.GetValue<bool>() ?? false) == (actual["installed"]?.GetValue<bool>() ?? false);

    public string DescribeTarget(JsonObject target) => "App " + target["name"]?.GetValue<string>();

    /// <summary>A failed install is never "undone" by uninstalling on the spot.</summary>
    public bool RestoreAfterFailedApply => false;
}
