using System.Text.Json.Nodes;
using Purgo.Core.Changes;
using Purgo.Core.Platform;

namespace Purgo.Core.Apps;

/// <summary>
/// Removes a regular desktop program by running its own uninstaller, visibly, the same way Settings > Apps does.
/// Purgo waits for it to finish and then checks the program is really gone.
/// Undo is only possible when the catalog knows a winget ID to reinstall it from.
///
/// Target: { "root", "key", "displayName", "uninstallString", "storeId"?, "wingetId"? }
/// State:  { "installed": bool }
/// </summary>
public sealed class ProgramHandler : IChangeHandler
{
    public const string KindName = "program";

    private readonly IRegistry _registry;
    private readonly IProcessRunner _runner;
    private readonly Winget _winget;

    public ProgramHandler(IRegistry registry, IProcessRunner runner, Winget winget)
    {
        _registry = registry;
        _runner = runner;
        _winget = winget;
    }

    public string Kind => KindName;

    public static JsonObject TargetFor(InstalledApp app, ReinstallInfo? reinstall) => new()
    {
        ["root"] = app.RegistryRoot,
        ["key"] = app.RegistryKey,
        ["displayName"] = app.DisplayName,
        ["uninstallString"] = app.UninstallString,
        ["storeId"] = reinstall?.StoreId,
        ["wingetId"] = reinstall?.WingetId,
    };

    public static JsonObject Removed() => new() { ["installed"] = false };

    public JsonObject Detect(JsonObject target)
    {
        var root = Enum.Parse<RegistryRoot>(target["root"]!.GetValue<string>());
        var key = target["key"]!.GetValue<string>();
        var exists = _registry.KeyExists(root, key)
                     && !string.IsNullOrEmpty(_registry.GetString(root, key, "DisplayName"));
        return new JsonObject { ["installed"] = exists };
    }

    public void Write(JsonObject target, JsonObject state)
    {
        if (state["installed"]?.GetValue<bool>() == true)
        {
            var info = new ReinstallInfo
            {
                StoreId = target["storeId"]?.GetValue<string>(),
                WingetId = target["wingetId"]?.GetValue<string>(),
            };
            if (info.StoreId is null && info.WingetId is null)
                throw new InvalidOperationException("Purgo can't reinstall this program. Download it again from its website.");
            var r = _winget.Install(info);
            if (r.TimedOut || r.ExitCode != 0)
                throw new InvalidOperationException($"Reinstalling didn't work (winget code {r.ExitCode}).");
            return;
        }

        var command = UninstallCommand.Parse(target["uninstallString"]?.GetValue<string>())
                      ?? throw new InvalidOperationException("This program's uninstaller couldn't be found. Use Settings > Apps > Installed apps instead.");
        var result = _runner.Run(command.FileName, command.Arguments, TimeSpan.FromMinutes(30), showWindow: true);
        if (result.TimedOut)
            throw new InvalidOperationException("The uninstaller didn't finish within 30 minutes.");
        // Exit codes vary wildly between uninstallers; Detect() afterwards is the real check.
    }

    public bool StatesMatch(JsonObject expected, JsonObject actual) =>
        (expected["installed"]?.GetValue<bool>() ?? false) == (actual["installed"]?.GetValue<bool>() ?? false);

    public bool RestoreAfterFailedApply => false;

    public string DescribeTarget(JsonObject target) => "Program " + target["displayName"]?.GetValue<string>();
}

/// <summary>Turns a registry UninstallString into an executable plus arguments, without a shell.</summary>
public sealed record UninstallCommand(string FileName, IReadOnlyList<string> Arguments)
{
    public static UninstallCommand? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = Environment.ExpandEnvironmentVariables(raw.Trim());

        // Windows Installer: MsiExec.exe /I{GUID} or /X{GUID} → always the interactive uninstall (/X).
        var msi = System.Text.RegularExpressions.Regex.Match(s, @"^(?:""?[^""]*\\)?msiexec(?:\.exe)?""?\s+/[IX]\s*(\{[0-9A-Fa-f\-]{36}\})",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (msi.Success)
        {
            var sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
            return new UninstallCommand(Path.Combine(sys, "msiexec.exe"), ["/x", msi.Groups[1].Value]);
        }

        string exe, rest;
        if (s.StartsWith('"'))
        {
            var end = s.IndexOf('"', 1);
            if (end < 0) return null;
            exe = s[1..end];
            rest = s[(end + 1)..];
        }
        else
        {
            var idx = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;
            exe = s[..(idx + 4)];
            rest = s[(idx + 4)..];
        }

        if (!Path.IsPathFullyQualified(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        return new UninstallCommand(exe, SplitArgs(rest));
    }

    internal static List<string> SplitArgs(string s)
    {
        var args = new List<string>();
        var cur = new System.Text.StringBuilder();
        var quoted = false;
        var has = false;
        foreach (var c in s)
        {
            if (c == '"') { quoted = !quoted; has = true; continue; }
            if (char.IsWhiteSpace(c) && !quoted)
            {
                if (has) { args.Add(cur.ToString()); cur.Clear(); has = false; }
                continue;
            }
            cur.Append(c);
            has = true;
        }
        if (has) args.Add(cur.ToString());
        return args;
    }
}
