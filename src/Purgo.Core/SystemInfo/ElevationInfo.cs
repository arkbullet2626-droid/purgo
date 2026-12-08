using System.Runtime.Versioning;
using System.Security.Principal;
using Purgo.Core.Platform.Native;

namespace Purgo.Core.SystemInfo;

/// <summary>
/// Whether Purgo has admin rights, and whether those rights belong to the person who is signed in.
///
/// Why the second part matters: on a PC where the signed-in account is a standard user, UAC asks for a
/// *different* admin account's password. Purgo then runs as that admin, so "current user" changes
/// (per-user apps, startup entries, privacy settings) would land on the wrong account. v1 only supports
/// the normal home setup where the signed-in account is an admin, and warns otherwise.
///
/// Future (post-v1): split into a non-admin UI that runs as the signed-in user plus a small elevated
/// helper for machine-wide changes. That would fix this case and drop the UAC prompt on every launch.
/// </summary>
public sealed record ElevationInfo(bool IsElevated, bool RunningAsDifferentUser)
{
    public static ElevationInfo Unknown { get; } = new(false, false);
}

public interface IElevationInfoProvider
{
    ElevationInfo Get();
}

[SupportedOSPlatform("windows")]
public sealed class WindowsElevationInfoProvider : IElevationInfoProvider
{
    public ElevationInfo Get()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var isAdmin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        string? sessionUser = null;
        try
        {
            sessionUser = Wtsapi.GetSessionUser();
        }
        catch (Exception)
        {
            // If Windows won't tell us, don't raise a false alarm.
        }
        return new ElevationInfo(isAdmin, IsDifferentUser(identity.Name, sessionUser));
    }

    /// <summary>
    /// True only when we positively know the two accounts differ. Compares "DOMAIN\user" case-insensitively,
    /// and falls back to just the user part when one side has no domain.
    /// </summary>
    public static bool IsDifferentUser(string? processUser, string? sessionUser)
    {
        if (string.IsNullOrWhiteSpace(processUser) || string.IsNullOrWhiteSpace(sessionUser))
            return false;
        if (string.Equals(processUser, sessionUser, StringComparison.OrdinalIgnoreCase))
            return false;

        static string UserPart(string s) => s.Contains('\\') ? s[(s.LastIndexOf('\\') + 1)..] : s;
        static string? DomainPart(string s) => s.Contains('\\') ? s[..s.LastIndexOf('\\')] : null;

        var pd = DomainPart(processUser);
        var sd = DomainPart(sessionUser);
        if (pd is null || sd is null)
            return !string.Equals(UserPart(processUser), UserPart(sessionUser), StringComparison.OrdinalIgnoreCase);

        return true;
    }
}
