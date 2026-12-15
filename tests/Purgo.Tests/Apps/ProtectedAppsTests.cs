using System.Text.Json.Nodes;
using Purgo.Core.Apps;
using Purgo.Core.Changes;

namespace Purgo.Tests.Apps;

public class ProtectedAppsTests
{
    private static InstalledApp Store(string id, bool system = false, bool nonRemovable = false) =>
        new() { Source = AppSource.Store, Id = id, DisplayName = id, IsSystemPackage = system, IsNonRemovable = nonRemovable };
    private static InstalledApp Program(string name) => new() { Source = AppSource.Program, Id = name, DisplayName = name };

    [Theory]
    [InlineData("Microsoft.WindowsStore")]
    [InlineData("Microsoft.DesktopAppInstaller")]
    [InlineData("Microsoft.SecHealthUI")]
    [InlineData("Microsoft.XboxIdentityProvider")]
    [InlineData("Microsoft.GamingServices")]
    [InlineData("Microsoft.VCLibs.140.00")]
    [InlineData("Microsoft.UI.Xaml.2.8")]
    [InlineData("Microsoft.HEVCVideoExtension")]
    [InlineData("NVIDIACorp.NVIDIAControlPanel")]
    [InlineData("RealtekSemiconductorCorp.RealtekAudioControl")]
    [InlineData("Microsoft.LanguageExperiencePacken-GB")]
    [InlineData("Microsoft.MicrosoftEdge.Stable")]
    [InlineData("Microsoft.Windows.ShellExperienceHost")]
    public void Never_touch_store_packages_are_protected(string id) =>
        Assert.NotNull(ProtectedApps.ReasonFor(Store(id)));

    [Theory]
    [InlineData("Microsoft Edge")]
    [InlineData("Microsoft Edge WebView2 Runtime")]
    [InlineData("Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.40.33810")]
    [InlineData("Microsoft .NET Runtime - 8.0.6 (x64)")]
    [InlineData("NVIDIA Graphics Driver 560.94")]
    [InlineData("Realtek High Definition Audio Driver")]
    [InlineData("Microsoft Update Health Tools")]
    public void Never_touch_programs_are_protected(string name) =>
        Assert.NotNull(ProtectedApps.ReasonFor(Program(name)));

    [Theory]
    [InlineData("Microsoft.BingNews")]
    [InlineData("Clipchamp.Clipchamp")]
    [InlineData("MicrosoftWindows.Client.WebExperience")]
    [InlineData("Microsoft.Windows.Photos")]
    public void Ordinary_store_apps_are_not_protected(string id) =>
        Assert.Null(ProtectedApps.ReasonFor(Store(id)));

    [Fact]
    public void System_and_non_removable_packages_are_protected() 
    {
        Assert.NotNull(ProtectedApps.ReasonFor(Store("Contoso.Thing", system: true)));
        Assert.NotNull(ProtectedApps.ReasonFor(Store("Microsoft.BingNews", nonRemovable: true)));
    }

    [Fact]
    public void Guard_blocks_protected_apps_and_ignores_other_kinds()
    {
        var guard = new ProtectedAppsGuard();
        var store = Store("Microsoft.WindowsStore");
        var bad = new PlannedChange(StorePackageHandler.KindName, StorePackageHandler.TargetFor(store, null),
            StorePackageHandler.Removed(), "Remove Store", "");
        var ok = new PlannedChange(StorePackageHandler.KindName, StorePackageHandler.TargetFor(Store("Microsoft.BingNews"), null),
            StorePackageHandler.Removed(), "Remove News", "");
        var other = new PlannedChange("registry.value", new JsonObject(), new JsonObject(), "x", "");

        Assert.NotNull(guard.Check(bad));
        Assert.Null(guard.Check(ok));
        Assert.Null(guard.Check(other));
    }
}
