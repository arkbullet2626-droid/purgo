using System.Text.Json.Nodes;
using Purgo.Core.Changes;

namespace Purgo.Core.Apps;

/// <summary>
/// Removes a Store app for the current user and stops it being installed for new accounts (deprovision).
/// Undo reinstalls it for the current user through winget from the Microsoft Store. Windows can't re-provision
/// a Store app without its install file, so after undo it won't come back for new accounts; the preview says so.
///
/// Target: { "name", "familyName", "displayName", "storeId"?, "wingetId"? }
/// State:  { "installed": bool, "provisioned": bool }
/// </summary>
public sealed class StorePackageHandler : IChangeHandler
{
    public const string KindName = "store.package";

    private readonly IStorePackageApi _api;
    private readonly Winget _winget;

    public StorePackageHandler(IStorePackageApi api, Winget winget)
    {
        _api = api;
        _winget = winget;
    }

    public string Kind => KindName;

    public static JsonObject TargetFor(InstalledApp app, ReinstallInfo? reinstall) => new()
    {
        ["name"] = app.Id,
        ["familyName"] = app.FamilyName,
        ["displayName"] = app.DisplayName,
        ["storeId"] = reinstall?.StoreId,
        ["wingetId"] = reinstall?.WingetId,
    };

    public static JsonObject Removed() => new() { ["installed"] = false, ["provisioned"] = false };

    public JsonObject Detect(JsonObject target)
    {
        var app = _api.Find(target["familyName"]!.GetValue<string>());
        return new JsonObject
        {
            ["installed"] = app?.InstalledForUser ?? false,
            ["provisioned"] = app?.Provisioned ?? false,
        };
    }

    public void Write(JsonObject target, JsonObject state)
    {
        var family = target["familyName"]!.GetValue<string>();
        var wantInstalled = state["installed"]?.GetValue<bool>() ?? false;
        var wantProvisioned = state["provisioned"]?.GetValue<bool>() ?? false;
        var current = _api.Find(family);

        if (!wantInstalled)
        {
            if (current is { InstalledForUser: true })
                _api.RemoveForCurrentUser(current.FullName);
            if (!wantProvisioned && current is { Provisioned: true })
                _api.Deprovision(family);
            return;
        }

        if (current is { InstalledForUser: true }) return;

        var info = new ReinstallInfo
        {
            StoreId = target["storeId"]?.GetValue<string>(),
            WingetId = target["wingetId"]?.GetValue<string>(),
        };
        if (info.StoreId is null && info.WingetId is null)
            throw new InvalidOperationException("Purgo doesn't know where to reinstall this app from. Look for it in the Microsoft Store.");

        var result = _winget.Install(info);
        if (result.TimedOut)
            throw new InvalidOperationException("Reinstalling took too long. Check your internet connection and try again.");
        if (result.ExitCode != 0)
            throw new InvalidOperationException($"Reinstalling didn't work (winget code {result.ExitCode}). You can get it from the Microsoft Store instead.");
    }

    public bool StatesMatch(JsonObject expected, JsonObject actual)
    {
        var ei = expected["installed"]?.GetValue<bool>() ?? false;
        var ai = actual["installed"]?.GetValue<bool>() ?? false;
        if (ei != ai) return false;
        if (ei) return true; // re-provisioning isn't possible, so "installed for you" is what undo can promise
        var ep = expected["provisioned"]?.GetValue<bool>() ?? false;
        var ap = actual["provisioned"]?.GetValue<bool>() ?? false;
        return ep || !ap;
    }

    public bool RestoreAfterFailedApply => false;

    public string DescribeTarget(JsonObject target) => "Store app " + target["name"]?.GetValue<string>();
}
