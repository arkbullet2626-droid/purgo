using System.Diagnostics;
using Purgo.Core.Logging;

namespace Purgo.App.Services;

/// <summary>
/// Opens links and folders safely from an admin app.
///
/// Purgo runs as administrator. If it opened a web page directly, the browser would start as
/// administrator too, which is a real security risk. Handing the link to explorer.exe makes the
/// already-running, normal (non-admin) Explorer open it instead, in the person's usual browser.
/// Only fixed https links and Purgo's own folders go through here, never free text.
/// </summary>
public static class ShellLauncher
{
    public static void OpenUrl(string url, ILog log)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            log.Warn("Refused to open a link that isn't https.");
            return;
        }
        Start(uri.AbsoluteUri, log);
    }

    public static void OpenFolder(string path, ILog log)
    {
        try
        {
            Directory.CreateDirectory(path);
        }
        catch (Exception ex)
        {
            log.Warn("Could not create folder before opening it.", ex);
        }
        Start(path, log);
    }

    private static void Start(string argument, ILog log)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                UseShellExecute = false,
            };
            psi.ArgumentList.Add(argument);
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            log.Error("Could not open a link or folder.", ex);
        }
    }
}
