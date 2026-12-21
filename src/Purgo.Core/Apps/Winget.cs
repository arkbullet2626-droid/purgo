using System.Text.Json;
using Purgo.Core.Platform;

namespace Purgo.Core.Apps;

/// <summary>
/// Installs and uninstalls apps with Windows Package Manager (winget). Fixed arguments only; IDs come from catalogs
/// that ship inside Purgo and are checked to look like IDs before use.
/// </summary>
public sealed class Winget
{
    private readonly IProcessRunner _runner;
    private readonly string _exePath;

    /// <param name="exePath">Only for tests; normally the App Installer alias for this user.</param>
    public Winget(IProcessRunner runner, string? exePath = null)
    {
        _runner = runner;
        _exePath = exePath ?? DefaultExePath;
    }

    /// <summary>Path to winget.exe: the App Installer alias for this user, or winget.exe on PATH.</summary>
    public static string DefaultExePath
    {
        get
        {
            var alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");
            if (File.Exists(alias)) return alias;
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try
                {
                    var p = Path.Combine(dir.Trim(), "winget.exe");
                    if (Path.IsPathFullyQualified(p) && File.Exists(p)) return p;
                }
                catch { /* odd PATH entry */ }
            }
            return alias;
        }
    }

    public static bool LooksLikeId(string? id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 128 && id.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or '+');

    public bool IsAvailable() => File.Exists(_exePath);

    private static (string Id, string Source) Pick(ReinstallInfo info) =>
        info.StoreId is not null ? (info.StoreId, "msstore") : (info.WingetId ?? "", "winget");

    private void Check(string id)
    {
        if (!LooksLikeId(id)) throw new InvalidOperationException("This app has no valid winget ID.");
        if (!IsAvailable()) throw new InvalidOperationException("Windows Package Manager (winget) isn't installed. Get \"App Installer\" from the Microsoft Store.");
    }

    /// <summary>Installs from the Microsoft Store (product ID) or the winget community repo (package ID).</summary>
    public ProcessResult Install(ReinstallInfo info)
    {
        var (id, source) = Pick(info);
        Check(id);
        return _runner.Run(_exePath,
        [
            "install", "--id", id, "--source", source, "--exact",
            "--accept-source-agreements", "--accept-package-agreements", "--silent", "--disable-interactivity",
        ], TimeSpan.FromMinutes(15));
    }

    public ProcessResult Uninstall(ReinstallInfo info)
    {
        var (id, source) = Pick(info);
        Check(id);
        return _runner.Run(_exePath,
        [
            "uninstall", "--id", id, "--source", source, "--exact",
            "--accept-source-agreements", "--silent", "--disable-interactivity",
        ], TimeSpan.FromMinutes(15));
    }

    /// <summary>True if winget sees the package installed. Exit code 0 means found.</summary>
    public bool IsInstalled(ReinstallInfo info)
    {
        var (id, source) = Pick(info);
        Check(id);
        var r = _runner.Run(_exePath,
            ["list", "--id", id, "--source", source, "--exact", "--accept-source-agreements", "--disable-interactivity"],
            TimeSpan.FromMinutes(2));
        return !r.TimedOut && r.ExitCode == 0 && r.Output.Contains(id, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// IDs of everything winget knows is installed, from one "winget export" (much faster than asking per app).
    /// Returns null if winget isn't available or the export failed.
    /// </summary>
    public HashSet<string>? InstalledIds(string tempFolder)
    {
        if (!IsAvailable()) return null;
        var file = Path.Combine(tempFolder, "winget-export.json");
        try
        {
            if (File.Exists(file)) File.Delete(file);
            var r = _runner.Run(_exePath, ["export", "--output", file, "--accept-source-agreements", "--disable-interactivity"], TimeSpan.FromMinutes(3));
            if (r.TimedOut || !File.Exists(file)) return null;
            return ParseExport(File.ReadAllText(file));
        }
        finally
        {
            try { File.Delete(file); } catch { /* best effort */ }
        }
    }

    internal static HashSet<string> ParseExport(string json)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("Sources", out var sources)) return ids;
        foreach (var s in sources.EnumerateArray())
            if (s.TryGetProperty("Packages", out var pkgs))
                foreach (var p in pkgs.EnumerateArray())
                    if (p.TryGetProperty("PackageIdentifier", out var id) && id.GetString() is { } v)
                        ids.Add(v);
        return ids;
    }
}
