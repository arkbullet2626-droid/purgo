using Purgo.Core.Platform;
using Purgo.Core.SystemInfo;
using Purgo.Tests.Fakes;

namespace Purgo.Tests;

public class WindowsVersionReaderTests
{
    private const string Key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    private static FakeRegistry Machine(string product, string editionId, string display, string build, int ubr) =>
        new FakeRegistry()
            .With(RegistryRoot.LocalMachine, Key, "ProductName", product)
            .With(RegistryRoot.LocalMachine, Key, "EditionID", editionId)
            .With(RegistryRoot.LocalMachine, Key, "DisplayVersion", display)
            .With(RegistryRoot.LocalMachine, Key, "CurrentBuildNumber", build)
            .With(RegistryRoot.LocalMachine, Key, "UBR", ubr);

    [Fact]
    public void Windows11_registry_still_says_Windows10_and_we_fix_the_name()
    {
        var info = new WindowsVersionReader(Machine("Windows 10 Pro", "Professional", "24H2", "26100", 2605)).Read();

        Assert.Equal("Windows 11 Pro", info.ProductName);
        Assert.Equal(WindowsEdition.Pro, info.Edition);
        Assert.True(info.IsWindows11);
        Assert.True(info.IsSupported);
        Assert.Equal("26100.2605", info.FullBuild);
        Assert.Equal("24H2", info.DisplayVersion);
    }

    [Fact]
    public void Windows10_22H2_Home_is_supported_and_named_correctly()
    {
        var info = new WindowsVersionReader(Machine("Windows 10 Home", "Core", "22H2", "19045", 5131)).Read();

        Assert.Equal("Windows 10 Home", info.ProductName);
        Assert.Equal(WindowsEdition.Home, info.Edition);
        Assert.True(info.IsHome);
        Assert.False(info.IsWindows11);
        Assert.True(info.IsSupported);
        Assert.Null(info.UnsupportedReason);
    }

    [Fact]
    public void Older_Windows10_is_flagged_with_a_plain_reason()
    {
        var info = new WindowsVersionReader(Machine("Windows 10 Pro", "Professional", "21H2", "19044", 1)).Read();

        Assert.False(info.IsSupported);
        Assert.Contains("22H2", info.UnsupportedReason);
    }

    [Fact]
    public void Missing_values_do_not_crash()
    {
        var info = new WindowsVersionReader(new FakeRegistry()).Read();

        Assert.Equal(0, info.Build);
        Assert.Equal(WindowsEdition.Unknown, info.Edition);
        Assert.Equal("Windows", info.ProductName);
        Assert.False(info.IsSupported);
    }

    [Fact]
    public void Build_stored_as_number_is_read()
    {
        var reg = new FakeRegistry().With(RegistryRoot.LocalMachine, Key, "CurrentBuildNumber", 22631);
        Assert.Equal(22631, new WindowsVersionReader(reg).Read().Build);
    }

    [Theory]
    [InlineData("Core", WindowsEdition.Home)]
    [InlineData("CoreSingleLanguage", WindowsEdition.Home)]
    [InlineData("CoreN", WindowsEdition.Home)]
    [InlineData("Professional", WindowsEdition.Pro)]
    [InlineData("ProfessionalWorkstation", WindowsEdition.Pro)]
    [InlineData("Enterprise", WindowsEdition.Enterprise)]
    [InlineData("IoTEnterpriseS", WindowsEdition.Enterprise)]
    [InlineData("Education", WindowsEdition.Education)]
    [InlineData("SomethingNew", WindowsEdition.Other)]
    [InlineData("", WindowsEdition.Unknown)]
    public void Edition_ids_map_to_families(string id, WindowsEdition expected) =>
        Assert.Equal(expected, WindowsVersionReader.MapEdition(id));

    [Fact]
    public void Empty_product_name_is_built_from_build_and_edition() =>
        Assert.Equal("Windows 11 Home", WindowsVersionReader.FriendlyProductName("", 26200, WindowsEdition.Home));
}
