using System.Text.Json.Serialization;

namespace Purgo.Core.Apps;

/// <summary>How risky removing an app is, in plain terms. Order matters: lists are grouped in this order.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RiskLevel>))]
public enum RiskLevel
{
    /// <summary>Green. Removing it loses nothing most people use.</summary>
    Safe,
    /// <summary>Amber. Most people never use it, but some do.</summary>
    ProbablyJunk,
    /// <summary>Neutral. Depends on the person; never pre-selected.</summary>
    YourCall,
    /// <summary>Locked. Purgo never removes it.</summary>
    Protected,
}

public enum AppSource
{
    /// <summary>A Microsoft Store / AppX package.</summary>
    Store,
    /// <summary>A regular desktop program from the "uninstall" list in the registry.</summary>
    Program,
}

/// <summary>Something installed on this PC, as Windows reports it (before matching against the catalog).</summary>
public sealed record InstalledApp
{
    public required AppSource Source { get; init; }

    /// <summary>Store: package name (e.g. "Microsoft.BingNews"). Program: the uninstall registry key name.</summary>
    public required string Id { get; init; }

    public required string DisplayName { get; init; }
    public string Publisher { get; init; } = "";
    public string Version { get; init; } = "";
    public DateTimeOffset? InstallDate { get; init; }
    public long? SizeBytes { get; init; }

    // ---- Store packages
    /// <summary>e.g. "Microsoft.BingNews_8wekyb3d8bbwe".</summary>
    public string FamilyName { get; init; } = "";
    /// <summary>Full name including version and architecture, needed to remove it.</summary>
    public string FullName { get; init; } = "";
    public bool InstalledForUser { get; init; }
    /// <summary>Provisioned = Windows installs it for every new account on this PC.</summary>
    public bool Provisioned { get; init; }
    /// <summary>Part of Windows itself (signed by the OS). Purgo treats these as protected.</summary>
    public bool IsSystemPackage { get; init; }
    public bool IsNonRemovable { get; init; }

    // ---- Programs
    public string RegistryRoot { get; init; } = "";
    public string RegistryKey { get; init; } = "";
    public string UninstallString { get; init; } = "";
}

/// <summary>An installed app plus everything Purgo knows about it.</summary>
public sealed record ScannedApp(InstalledApp App, CatalogEntry? Entry, RiskLevel Risk, bool SelectForNewPc, bool SelectForUsedPc,
    string? ProtectedReason)
{
    public string Name => Entry?.Name ?? App.DisplayName;
    public string Description => Entry?.Description ?? (App.Source == AppSource.Store
        ? "An app from the Microsoft Store that Purgo doesn't have notes on yet."
        : "A program installed on this PC that Purgo doesn't have notes on yet.");
    public string IfRemoved => Entry?.IfRemoved ?? "Only remove it if you know what it is and don't need it.";
    public string Category => Entry?.Category ?? "Other";
    public bool IsKnown => Entry is not null;
    public bool CanReinstall => Entry?.Reinstall?.StoreId is not null || Entry?.Reinstall?.WingetId is not null;
}
