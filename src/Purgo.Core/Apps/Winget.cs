using Purgo.Core.Platform;

namespace Purgo.Core.Apps;

/// <summary>
/// Reinstalls apps with Windows Package Manager. Fixed arguments only; IDs come from the catalog that ships
/// inside Purgo and are checked to look like IDs before use.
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

    /// <summary>Path to winget.exe (the App Installer alias for this user).</summary>
    public static string DefaultExePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");

    public static bool LooksLikeId(string? id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 128 && id.All(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or '+');

    public bool IsAvailable() => File.Exists(_exePath);

    /// <summary>Installs from the Microsoft Store (product ID) or the winget community repo (package ID).</summary>
    public ProcessResult Install(ReinstallInfo info)
    {
        var (id, source) = info.StoreId is not null ? (info.StoreId, "msstore") : (info.WingetId, "winget");
        if (!LooksLikeId(id)) throw new InvalidOperationException("This app has no valid reinstall ID.");
        if (!IsAvailable()) throw new InvalidOperationException("Windows Package Manager (winget) isn't installed. Get \"App Installer\" from the Microsoft Store.");

        return _runner.Run(_exePath,
        [
            "install", "--id", id!, "--source", source, "--exact",
            "--accept-source-agreements", "--accept-package-agreements", "--silent", "--disable-interactivity",
        ], TimeSpan.FromMinutes(15));
    }
}
