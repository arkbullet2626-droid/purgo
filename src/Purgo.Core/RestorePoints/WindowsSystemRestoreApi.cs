using System.Diagnostics;
using System.Management;
using System.Runtime.Versioning;
using Purgo.Core.Platform;

namespace Purgo.Core.RestorePoints;

/// <summary>Real System Restore through WMI (root\default:SystemRestore).</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSystemRestoreApi : ISystemRestoreApi
{
    private const string Scope = @"\\.\root\default";

    // Restore point type MODIFY_SETTINGS (12) and event BEGIN_SYSTEM_CHANGE (100), as Checkpoint-Computer uses.
    private const uint ModifySettings = 12;
    private const uint BeginSystemChange = 100;

    // SPP (System Restore) records which volumes are protected here; each entry ends with e.g. "(C%3A)".
    private const string SppClientsKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SPP\Clients";
    private const string SppClientsValue = "{09F7EDC5-294E-4180-AF6A-FB0E6A0E9513}";

    private readonly IRegistry _registry;

    public WindowsSystemRestoreApi(IRegistry registry)
    {
        _registry = registry;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        SystemDrive = (Path.GetPathRoot(windows) ?? @"C:\").TrimEnd('\\');
    }

    public string SystemDrive { get; }

    public bool IsProtectionEnabled()
    {
        var value = _registry.GetValue(RegistryRoot.LocalMachine, SppClientsKey, SppClientsValue);
        if (!value.Exists || value.Data is null) return false;
        var needle = "(" + SystemDrive.Replace(":", "%3A", StringComparison.Ordinal) + ")";
        IEnumerable<string> entries = value.Data switch
        {
            string[] many => many,
            string one => [one],
            _ => [],
        };
        return entries.Any(e => e.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    public uint EnableProtection()
    {
        using var cls = new ManagementClass(new ManagementScope(Scope), new ManagementPath("SystemRestore"), null);
        var result = cls.InvokeMethod("Enable", [SystemDrive + "\\"]);
        return Convert.ToUInt32(result ?? 0u);
    }

    public bool TrySetMaxSize(int percent)
    {
        // Fixed arguments only; nothing here comes from user input.
        var pct = Math.Clamp(percent, 1, 100).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        if (RunVssadmin("Resize", "ShadowStorage", "/For=" + SystemDrive, "/On=" + SystemDrive, "/MaxSize=" + pct))
            return true;
        return RunVssadmin("Add", "ShadowStorage", "/For=" + SystemDrive, "/On=" + SystemDrive, "/MaxSize=" + pct);
    }

    public uint CreateRestorePoint(string description)
    {
        using var cls = new ManagementClass(new ManagementScope(Scope), new ManagementPath("SystemRestore"), null);
        var result = cls.InvokeMethod("CreateRestorePoint", [description, ModifySettings, BeginSystemChange]);
        return Convert.ToUInt32(result ?? 0u);
    }

    public long? GetNewestSequenceNumber()
    {
        using var searcher = new ManagementObjectSearcher(Scope, "SELECT SequenceNumber FROM SystemRestore");
        long? newest = null;
        foreach (ManagementBaseObject o in searcher.Get())
        {
            using (o)
            {
                var n = Convert.ToInt64(o["SequenceNumber"], System.Globalization.CultureInfo.InvariantCulture);
                if (newest is null || n > newest) newest = n;
            }
        }
        return newest;
    }

    /// <summary>Opens Windows' own System Restore wizard (the last-resort undo).</summary>
    public static void OpenSystemRestoreWizard()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "rstrui.exe");
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    private static bool RunVssadmin(params string[] args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "vssadmin.exe"),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi);
        if (p is null) return false;
        p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        if (!p.WaitForExit(60_000))
        {
            try { p.Kill(); } catch { /* ignore */ }
            return false;
        }
        return p.ExitCode == 0;
    }
}
