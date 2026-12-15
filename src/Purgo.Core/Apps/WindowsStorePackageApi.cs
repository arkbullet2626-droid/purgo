using System.Runtime.Versioning;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Purgo.Core.Apps;

/// <summary>Real implementation using Windows.Management.Deployment.PackageManager (no PowerShell).</summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WindowsStorePackageApi : IStorePackageApi
{
    private readonly PackageManager _pm = new();

    public IReadOnlyList<InstalledApp> List()
    {
        var provisioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var p in _pm.FindProvisionedPackages())
                provisioned.Add(p.Id.FamilyName);
        }
        catch
        {
            // Older builds or restricted PCs: carry on without provisioned info.
        }

        var result = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
        // "" = the user this process runs as.
        foreach (var p in _pm.FindPackagesForUser(""))
        {
            if (p.IsFramework || p.IsResourcePackage) continue;
            var app = ToApp(p, installedForUser: true, provisioned.Contains(p.Id.FamilyName));
            if (app is not null) result[p.Id.FamilyName] = app;
        }

        // Provisioned for new users but not installed for this one.
        try
        {
            foreach (var p in _pm.FindProvisionedPackages())
            {
                if (p.IsFramework || p.IsResourcePackage || result.ContainsKey(p.Id.FamilyName)) continue;
                var app = ToApp(p, installedForUser: false, provisioned: true);
                if (app is not null) result[p.Id.FamilyName] = app;
            }
        }
        catch
        {
            // ignore, see above
        }

        return result.Values.ToList();
    }

    public InstalledApp? Find(string familyName)
    {
        var provisioned = false;
        Package? provisionedPackage = null;
        try
        {
            provisionedPackage = _pm.FindProvisionedPackages().FirstOrDefault(p => string.Equals(p.Id.FamilyName, familyName, StringComparison.OrdinalIgnoreCase));
            provisioned = provisionedPackage is not null;
        }
        catch { /* ignore */ }

        var installed = _pm.FindPackagesForUser("", familyName).FirstOrDefault(p => !p.IsFramework && !p.IsResourcePackage);
        if (installed is not null) return ToApp(installed, true, provisioned);
        return provisionedPackage is null ? null : ToApp(provisionedPackage, false, true);
    }

    private static InstalledApp? ToApp(Package p, bool installedForUser, bool provisioned)
    {
        try
        {
            string display;
            try { display = string.IsNullOrWhiteSpace(p.DisplayName) ? p.Id.Name : p.DisplayName; }
            catch { display = p.Id.Name; }
            string publisher;
            try { publisher = p.PublisherDisplayName; } catch { publisher = ""; }
            DateTimeOffset? installed = null;
            try { installed = p.InstalledDate; } catch { /* not available */ }
            var sig = PackageSignatureKind.None;
            try { sig = p.SignatureKind; } catch { /* ignore */ }

            return new InstalledApp
            {
                Source = AppSource.Store,
                Id = p.Id.Name,
                DisplayName = display,
                Publisher = publisher,
                Version = $"{p.Id.Version.Major}.{p.Id.Version.Minor}.{p.Id.Version.Build}.{p.Id.Version.Revision}",
                InstallDate = installed is { Year: > 2000 } ? installed : null,
                FamilyName = p.Id.FamilyName,
                FullName = p.Id.FullName,
                InstalledForUser = installedForUser,
                Provisioned = provisioned,
                IsSystemPackage = sig == PackageSignatureKind.System,
                IsNonRemovable = SafeNonRemovable(p),
            };
        }
        catch
        {
            return null;
        }
    }

    private static bool SafeNonRemovable(Package p)
    {
        try { return p.SignatureKind == PackageSignatureKind.System && p.Id.Name.StartsWith("Microsoft.Windows.", StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    public void RemoveForCurrentUser(string fullName)
    {
        var result = _pm.RemovePackageAsync(fullName).AsTask().GetAwaiter().GetResult();
        if (result.ExtendedErrorCode is not null)
            throw new InvalidOperationException(Clean(result.ErrorText) ?? result.ExtendedErrorCode.Message);
    }

    public void Deprovision(string familyName)
    {
        var result = _pm.DeprovisionPackageForAllUsersAsync(familyName).AsTask().GetAwaiter().GetResult();
        if (result.ExtendedErrorCode is not null)
            throw new InvalidOperationException(Clean(result.ErrorText) ?? result.ExtendedErrorCode.Message);
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
