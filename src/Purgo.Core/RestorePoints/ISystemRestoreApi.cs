namespace Purgo.Core.RestorePoints;

/// <summary>Thin wrapper over Windows System Restore so the logic around it can be tested with a fake.</summary>
public interface ISystemRestoreApi
{
    /// <summary>The Windows drive, e.g. "C:".</summary>
    string SystemDrive { get; }

    /// <summary>Is System Protection (restore points) on for the Windows drive?</summary>
    bool IsProtectionEnabled();

    /// <summary>Turns System Protection on for the Windows drive. Returns 0 on success, otherwise a Windows error code.</summary>
    uint EnableProtection();

    /// <summary>Caps restore point storage at a percentage of the drive. Returns true on success.</summary>
    bool TrySetMaxSize(int percent);

    /// <summary>Asks Windows to create a restore point. Returns 0 if Windows accepted the request.</summary>
    uint CreateRestorePoint(string description);

    /// <summary>Sequence number of the newest restore point, or null if there are none.</summary>
    long? GetNewestSequenceNumber();
}
