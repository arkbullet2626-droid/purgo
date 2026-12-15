using System.Text.RegularExpressions;

namespace Purgo.Core.Apps;

/// <summary>
/// The never-touch list. Hard-coded on purpose: no catalog entry or setting can unlock these.
/// Checked when scanning (to label them) and again by <see cref="ProtectedAppsGuard"/> right before any change.
/// </summary>
public static class ProtectedApps
{
    private sealed record Rule(string Reason, string[] StorePrefixes, Regex? ProgramName);

    private static Regex R(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    private static readonly Rule[] Rules =
    [
        new("Windows needs it to install and update apps.",
            ["Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.DesktopAppInstaller", "Microsoft.Services.Store.Engagement"],
            null),
        new("Apps and parts of Windows need it to show web content.",
            ["Microsoft.Win32WebViewHost", "Microsoft.WebView2"],
            R(@"WebView2")),
        new("Removing Microsoft Edge breaks too many parts of Windows.",
            ["Microsoft.MicrosoftEdge", "Microsoft.Edge"],
            R(@"^Microsoft Edge")),
        new("It keeps your PC protected and up to date.",
            ["Microsoft.SecHealthUI", "Microsoft.WindowsSecurity", "Microsoft.Windows.SecHealthUI", "MicrosoftWindows.Client.CBS"],
            R(@"Windows Defender|Microsoft Defender|Windows Security|Update Health Tools|Windows Update")),
        new("Xbox games and Game Pass need it to run.",
            ["Microsoft.XboxIdentityProvider", "Microsoft.GamingServices"],
            null),
        new("Other apps need it to run (it's a runtime or framework).",
            ["Microsoft.VCLibs", "Microsoft.NET.", "Microsoft.UI.Xaml", "Microsoft.WindowsAppRuntime", "Microsoft.DirectXRuntime",
             "Microsoft.Advertising.Xaml", "MicrosoftCorporationII.WinAppRuntime", "Microsoft.WinAppRuntime"],
            R(@"Visual C\+\+|\.NET (Runtime|Desktop Runtime|Framework)|Windows Desktop Runtime|ASP\.NET Core|Windows App Runtime|DirectX|Java\(TM\)|OpenAL|PhysX")),
        new("It lets photos, videos or music play properly.",
            ["Microsoft.HEIFImageExtension", "Microsoft.HEVCVideoExtension", "Microsoft.VP9VideoExtensions", "Microsoft.WebpImageExtension",
             "Microsoft.WebMediaExtensions", "Microsoft.RawImageExtension", "Microsoft.AV1VideoExtension", "Microsoft.MPEG2VideoExtension",
             "Microsoft.AVCEncoderVideoExtension", "Microsoft.DolbyAudioExtensions"],
            null),
        new("It's part of your graphics, sound or other hardware drivers.",
            ["NVIDIACorp.", "AdvancedMicroDevicesInc", "AppUp.Intel", "RealtekSemiconductorCorp.", "DolbyLaboratories.", "WavesAudio.",
             "SynapticsIncorporated.", "ELANMicroelectronicsCorpo.", "Microsoft.SurfaceHub"],
            R(@"NVIDIA|AMD (Software|Radeon|Chipset)|Radeon|Intel\(R\)|Intel® |Intel Graphics|Intel Driver|Realtek|Dolby|Synaptics|ELAN|Waves MaxxAudio|Thunderbolt|Bluetooth|Driver|Chipset|Firmware|BIOS")),
        new("It's for typing, languages or accessibility.",
            ["Microsoft.LanguageExperiencePack", "Microsoft.Windows.InputApp", "Microsoft.Windows.Narrator", "Microsoft.Windows.Magnifier",
             "Microsoft.InputApp", "Microsoft.ECApp", "MicrosoftWindows.Client.LKG"],
            R(@"Language Pack|Keyboard|Input Method|Narrator|Magnifier|Speech")),
        new("It's part of Windows itself.",
            ["Microsoft.Windows.", "MicrosoftWindows.", "Microsoft.AAD.", "Microsoft.AccountsControl", "Microsoft.LockApp",
             "Microsoft.Win32", "windows.", "Windows.", "Microsoft.ApplicationCompatibilityEnhancements", "Microsoft.CredDialogHost",
             "Microsoft.BioEnrollment", "Microsoft.AsyncTextService", "Microsoft.MicrosoftEdgeDevToolsClient", "Microsoft.XboxGameCallableUI",
             "NcsiUwpApp", "c5e2524a-ea46-4f67-841f-6a9465d9d515", "1527c705-839a-4832-9118-54d4Bd6a0c89", "E2A4F912-2574-4A75-9BB0-0D023378592B",
             "F46D4000-FD22-4DB4-AC8E-4E1DDDE828FE", "Microsoft.OneDriveSync"],
            null),
    ];

    /// <summary>
    /// Store packages that start with a protected prefix but that people commonly and safely remove.
    /// (For example "MicrosoftWindows.Client.WebExperience" is the Widgets board.)
    /// </summary>
    private static readonly string[] StoreExceptions =
    [
        "MicrosoftWindows.Client.WebExperience",
        "MicrosoftWindows.CrossDevice",
        "Microsoft.Windows.DevHome",
        "Microsoft.Windows.Photos",
        "Microsoft.Windows.Ai.Copilot.Provider",
    ];

    /// <summary>A plain-English reason this app is protected, or null if Purgo may offer to remove it.</summary>
    public static string? ReasonFor(InstalledApp app)
    {
        if (app.Source == AppSource.Store)
        {
            if (app.IsNonRemovable) return "Windows marks it as not removable.";
            if (StoreExceptions.Any(x => app.Id.Equals(x, StringComparison.OrdinalIgnoreCase))) return null;
            foreach (var rule in Rules)
                if (rule.StorePrefixes.Any(p => app.Id.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                    return rule.Reason;
            if (app.IsSystemPackage) return "It's part of Windows itself.";
            return null;
        }

        foreach (var rule in Rules)
            if (rule.ProgramName is not null && (rule.ProgramName.IsMatch(app.DisplayName)))
                return rule.Reason;
        return null;
    }
}

/// <summary>Refuses any change to a protected app, even if a catalog entry or a bug asked for it.</summary>
public sealed class ProtectedAppsGuard : Changes.IChangeGuard
{
    public string? Check(Changes.PlannedChange change)
    {
        if (change.Kind is not (StorePackageHandler.KindName or ProgramHandler.KindName)) return null;
        var app = change.Kind == StorePackageHandler.KindName
            ? new InstalledApp
            {
                Source = AppSource.Store,
                Id = change.Target["name"]?.GetValue<string>() ?? "",
                DisplayName = change.Target["name"]?.GetValue<string>() ?? "",
            }
            : new InstalledApp
            {
                Source = AppSource.Program,
                Id = change.Target["key"]?.GetValue<string>() ?? "",
                DisplayName = change.Target["displayName"]?.GetValue<string>() ?? "",
            };
        var reason = ProtectedApps.ReasonFor(app);
        return reason is null ? null : $"\"{app.DisplayName}\" is protected: {reason}";
    }
}
