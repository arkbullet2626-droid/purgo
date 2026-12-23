namespace Purgo.Core.Settings;

/// <summary>Which defaults Purgo uses: a brand-new PC can be cleaned harder than one in daily use.</summary>
public enum PcPreset
{
    NotChosen = 0,
    NewPc = 1,
    UsedPc = 2,
}

/// <summary>Everything Purgo remembers between runs. Stored as settings.json in the data folder.</summary>
public sealed class PurgoSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>True once the first-run "why Windows asked for permission" note has been shown.</summary>
    public bool WelcomeShown { get; set; }

    /// <summary>Answer to "Is this a new PC or one you've been using?" (asked in M6).</summary>
    public PcPreset DefaultPreset { get; set; } = PcPreset.NotChosen;

    public bool ShowProtectedItems { get; set; }

    public bool CheckForUpdates { get; set; } = true;

    /// <summary>When Purgo last asked GitHub for a newer version (at most once in 20 hours).</summary>
    public DateTimeOffset? LastUpdateCheckUtc { get; set; }

    /// <summary>A newer version found by the last check, so Home can mention it until it's installed.</summary>
    public string? AvailableUpdateVersion { get; set; }
    public string? AvailableUpdateUrl { get; set; }

    /// <summary>Developer setting: log what would happen without changing anything (M1).</summary>
    public bool DryRun { get; set; }

    /// <summary>When the last apply session finished, if any.</summary>
    public DateTimeOffset? LastSessionUtc { get; set; }

    /// <summary>Windows build seen at the last session; a change means a feature update may have reinstalled junk.</summary>
    public int? LastSeenBuild { get; set; }
}
