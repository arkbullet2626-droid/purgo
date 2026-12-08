using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Purgo.Core.Platform.Native;

/// <summary>Asks Windows who is signed in to this desktop session (not who the process runs as).</summary>
[SupportedOSPlatform("windows")]
internal static class Wtsapi
{
    private const int WtsCurrentSession = -1;
    private static readonly IntPtr WtsCurrentServerHandle = IntPtr.Zero;

    private enum WtsInfoClass
    {
        WTSUserName = 5,
        WTSDomainName = 7,
    }

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WTSQuerySessionInformationW(
        IntPtr hServer, int sessionId, WtsInfoClass infoClass, out IntPtr buffer, out int bytesReturned);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr memory);

    private static string? Query(WtsInfoClass infoClass)
    {
        if (!WTSQuerySessionInformationW(WtsCurrentServerHandle, WtsCurrentSession, infoClass, out var buffer, out _))
            return null;
        try
        {
            return Marshal.PtrToStringUni(buffer);
        }
        finally
        {
            WTSFreeMemory(buffer);
        }
    }

    /// <summary>"DOMAIN\user" for the person signed in to this session, or null if Windows won't say.</summary>
    public static string? GetSessionUser()
    {
        var user = Query(WtsInfoClass.WTSUserName);
        if (string.IsNullOrEmpty(user)) return null;
        var domain = Query(WtsInfoClass.WTSDomainName);
        return string.IsNullOrEmpty(domain) ? user : domain + "\\" + user;
    }
}
