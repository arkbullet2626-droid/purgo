using Purgo.Core.Apps;
using Purgo.Core.Platform;

namespace Purgo.Tests.Fakes;

public sealed class FakeStorePackageApi : IStorePackageApi
{
    public Dictionary<string, InstalledApp> Packages { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Calls { get; } = [];
    public bool FailRemove { get; set; }

    public FakeStorePackageApi Add(string id, bool forUser = true, bool provisioned = true, bool system = false, bool nonRemovable = false)
    {
        var family = id + "_8wekyb3d8bbwe";
        Packages[family] = new InstalledApp
        {
            Source = AppSource.Store, Id = id, DisplayName = id, FamilyName = family,
            FullName = id + "_1.0.0.0_x64__8wekyb3d8bbwe", InstalledForUser = forUser, Provisioned = provisioned,
            IsSystemPackage = system, IsNonRemovable = nonRemovable,
        };
        return this;
    }

    public IReadOnlyList<InstalledApp> List() => Packages.Values.ToList();

    public InstalledApp? Find(string familyName) => Packages.GetValueOrDefault(familyName);

    public void RemoveForCurrentUser(string fullName)
    {
        Calls.Add("remove " + fullName);
        if (FailRemove) throw new InvalidOperationException("Removal failed (0x80073CFA).");
        var p = Packages.Values.First(x => x.FullName == fullName);
        Set(p with { InstalledForUser = false });
    }

    public void Deprovision(string familyName)
    {
        Calls.Add("deprovision " + familyName);
        Set(Packages[familyName] with { Provisioned = false });
    }

    private void Set(InstalledApp p)
    {
        if (!p.InstalledForUser && !p.Provisioned) Packages.Remove(p.FamilyName);
        else Packages[p.FamilyName] = p;
    }
}

public sealed class FakeProcessRunner : IProcessRunner
{
    public List<(string File, IReadOnlyList<string> Args, bool Shown)> Runs { get; } = [];
    public Func<string, IReadOnlyList<string>, ProcessResult> OnRun { get; set; } = (_, _) => new ProcessResult(0, "", false);

    public ProcessResult Run(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, bool showWindow = false)
    {
        Runs.Add((fileName, arguments, showWindow));
        return OnRun(fileName, arguments);
    }
}
