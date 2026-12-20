using Purgo.Core.Platform;

namespace Purgo.Core.Startup;

public enum StartupSource { RunKey, StartupFolder }

/// <summary>One thing that starts when you sign in.</summary>
public sealed record StartupEntry
{
    public required StartupSource Source { get; init; }
    /// <summary>The Run value name or the shortcut file name. Also the name of its StartupApproved flag.</summary>
    public required string Name { get; init; }
    public required string DisplayName { get; init; }
    /// <summary>What it runs (shown to the person, never run by Purgo).</summary>
    public string Command { get; init; } = "";
    public required bool ForAllUsers { get; init; }
    public required RegistryRoot ApprovedRoot { get; init; }
    public required string ApprovedKey { get; init; }
    public required bool Enabled { get; init; }

    public string WhereText => (Source, ForAllUsers) switch
    {
        (StartupSource.RunKey, false) => "Starts for your account",
        (StartupSource.RunKey, true) => "Starts for everyone on this PC",
        (StartupSource.StartupFolder, false) => "Shortcut in your Startup folder",
        _ => "Shortcut in the all-users Startup folder",
    };
}

/// <summary>Lists file names in the two Startup folders. Behind an interface for testing.</summary>
public interface IStartupFolders
{
    IReadOnlyList<string> UserFiles();
    IReadOnlyList<string> CommonFiles();
}

public sealed class StartupFolders : IStartupFolders
{
    public IReadOnlyList<string> UserFiles() => List(Environment.SpecialFolder.Startup);
    public IReadOnlyList<string> CommonFiles() => List(Environment.SpecialFolder.CommonStartup);

    private static IReadOnlyList<string> List(Environment.SpecialFolder f)
    {
        var dir = Environment.GetFolderPath(f);
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return [];
        return Directory.EnumerateFiles(dir).Select(Path.GetFileName).OfType<string>()
            .Where(n => !n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)).ToList();
    }
}

/// <summary>Reads the same places Task Manager's Startup apps tab reads. Read-only.</summary>
public sealed class StartupScanner
{
    public const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";

    private static readonly (RegistryRoot Root, string RunKey, string ApprovedSub, bool AllUsers)[] RunKeys =
    [
        (RegistryRoot.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", false),
        (RegistryRoot.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Run", true),
        (RegistryRoot.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32", true),
    ];

    private readonly IRegistry _registry;
    private readonly IStartupFolders _folders;

    public StartupScanner(IRegistry registry, IStartupFolders folders)
    {
        _registry = registry;
        _folders = folders;
    }

    public IReadOnlyList<StartupEntry> Scan()
    {
        var list = new List<StartupEntry>();
        foreach (var (root, runKey, sub, all) in RunKeys)
        {
            IReadOnlyList<string> names;
            try { names = _registry.GetValueNames(root, runKey); }
            catch { continue; }
            foreach (var name in names.Where(n => !string.IsNullOrEmpty(n)))
            {
                string cmd;
                try { cmd = _registry.GetString(root, runKey, name) ?? ""; }
                catch { continue; }
                list.Add(Make(StartupSource.RunKey, name, name, cmd, all, root, Approved + "\\" + sub));
            }
        }
        AddFolder(_folders.UserFiles, false, RegistryRoot.CurrentUser);
        AddFolder(_folders.CommonFiles, true, RegistryRoot.LocalMachine);
        return list.OrderBy(e => e.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();

        void AddFolder(Func<IReadOnlyList<string>> files, bool all, RegistryRoot root)
        {
            IReadOnlyList<string> names;
            try { names = files(); }
            catch { return; }
            foreach (var f in names)
                list.Add(Make(StartupSource.StartupFolder, f, Path.GetFileNameWithoutExtension(f), f, all, root, Approved + @"\StartupFolder"));
        }
    }

    private StartupEntry Make(StartupSource src, string name, string display, string cmd, bool all, RegistryRoot root, string approvedKey)
    {
        byte[]? flag = null;
        try
        {
            var v = _registry.GetValue(root, approvedKey, name);
            flag = v.Exists ? v.Data as byte[] : null;
        }
        catch { /* treat as on */ }
        return new StartupEntry
        {
            Source = src, Name = name, DisplayName = display, Command = cmd, ForAllUsers = all,
            ApprovedRoot = root, ApprovedKey = approvedKey, Enabled = StartupApprovedHandler.IsEnabled(flag),
        };
    }
}
