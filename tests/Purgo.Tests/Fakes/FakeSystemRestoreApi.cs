using Purgo.Core.RestorePoints;

namespace Purgo.Tests.Fakes;

public sealed class FakeSystemRestoreApi : ISystemRestoreApi
{
    public string SystemDrive => "C:";
    public bool Enabled { get; set; } = true;
    public uint EnableResult { get; set; }
    public uint CreateResult { get; set; }
    /// <summary>Simulate Windows' silent skip: report success but don't create anything.</summary>
    public bool SilentlySkip { get; set; }
    public long? Newest { get; set; } = 10;
    public List<string> Created { get; } = [];
    public int? MaxSizeSet { get; private set; }
    public Action? DuringCreate { get; set; }

    public bool IsProtectionEnabled() => Enabled;

    public uint EnableProtection()
    {
        if (EnableResult == 0) Enabled = true;
        return EnableResult;
    }

    public bool TrySetMaxSize(int percent)
    {
        MaxSizeSet = percent;
        return true;
    }

    public uint CreateRestorePoint(string description)
    {
        DuringCreate?.Invoke();
        if (CreateResult != 0) return CreateResult;
        if (!SilentlySkip)
        {
            Created.Add(description);
            Newest = (Newest ?? 0) + 1;
        }
        return 0;
    }

    public long? GetNewestSequenceNumber() => Newest;
}
