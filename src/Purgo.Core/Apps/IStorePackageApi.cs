namespace Purgo.Core.Apps;

/// <summary>The Windows package (AppX/MSIX) operations Purgo uses, behind an interface for testing.</summary>
public interface IStorePackageApi
{
    /// <summary>Packages installed for the signed-in user, plus provisioned ones (marked), frameworks and resources excluded.</summary>
    IReadOnlyList<InstalledApp> List();

    /// <summary>Current state of one package by family name, or null if it's neither installed for this user nor provisioned.</summary>
    InstalledApp? Find(string familyName);

    /// <summary>Removes the package for the current user. Throws with Windows' message on failure.</summary>
    void RemoveForCurrentUser(string fullName);

    /// <summary>Stops Windows installing the package for new accounts. Throws on failure.</summary>
    void Deprovision(string familyName);
}
