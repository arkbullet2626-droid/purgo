namespace Purgo.Core;

/// <summary>
/// Where Purgo keeps its own files. Per the Opifex standard everything lives in
/// %AppData%\Opifex\Purgo\ (settings, logs, the change journal and exported reports).
/// </summary>
public sealed class AppPaths
{
    public AppPaths(string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            throw new ArgumentException("A data folder path is required.", nameof(root));
        Root = root;
    }

    /// <summary>The real location: %AppData%\Opifex\Purgo.</summary>
    public static AppPaths ForCurrentUser() =>
        new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Opifex", "Purgo"));

    public string Root { get; }
    public string SettingsFile => Path.Combine(Root, "settings.json");
    public string LogsDirectory => Path.Combine(Root, "logs");
    public string JournalDirectory => Path.Combine(Root, "journal");
    public string ReportsDirectory => Path.Combine(Root, "reports");

    /// <summary>Creates the folder tree if it isn't there yet. Safe to call every launch.</summary>
    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(JournalDirectory);
        Directory.CreateDirectory(ReportsDirectory);
    }
}
