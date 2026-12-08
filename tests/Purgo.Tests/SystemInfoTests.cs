using Purgo.Core;
using Purgo.Core.Platform;
using Purgo.Core.Settings;
using Purgo.Core.SystemInfo;
using Purgo.Tests.Fakes;

namespace Purgo.Tests;

public class SystemInfoTests
{
    private sealed class FixedDisk(DiskSpace space) : IDiskSpaceProvider
    {
        public DiskSpace GetSystemDrive() => space;
    }

    private sealed class ThrowingDisk : IDiskSpaceProvider
    {
        public DiskSpace GetSystemDrive() => throw new IOException("drive gone");
    }

    private sealed class FixedElevation(ElevationInfo info) : IElevationInfoProvider
    {
        public ElevationInfo Get() => info;
    }

    private static WindowsVersionReader Reader(string build) =>
        new(new FakeRegistry()
            .With(RegistryRoot.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", build)
            .With(RegistryRoot.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "EditionID", "Core"));

    [Fact]
    public void Summary_flags_a_build_change_since_last_session()
    {
        var svc = new SystemSummaryService(Reader("26200"), new FixedDisk(new DiskSpace("C:\\", 10, 100)), new FixedElevation(new ElevationInfo(true, false)));

        var changed = svc.Get(new PurgoSettings { LastSeenBuild = 26100 });
        var same = svc.Get(new PurgoSettings { LastSeenBuild = 26200 });
        var never = svc.Get(new PurgoSettings());

        Assert.True(changed.BuildChangedSinceLastSession);
        Assert.False(same.BuildChangedSinceLastSession);
        Assert.False(never.BuildChangedSinceLastSession);
    }

    [Fact]
    public void One_failing_source_does_not_break_the_summary()
    {
        var svc = new SystemSummaryService(Reader("26100"), new ThrowingDisk(), new FixedElevation(new ElevationInfo(true, false)));

        var s = svc.Get(new PurgoSettings());

        Assert.Equal(DiskSpace.Unknown, s.SystemDrive);
        Assert.Equal(26100, s.Windows.Build);
    }

    [Theory]
    [InlineData(@"PC\Sam", @"PC\Sam", false)]
    [InlineData(@"PC\sam", @"pc\SAM", false)]
    [InlineData(@"PC\Admin", @"PC\Sam", true)]
    [InlineData(@"Sam", @"PC\Sam", false)]
    [InlineData(@"PC\Admin", null, false)]
    [InlineData(null, @"PC\Sam", false)]
    [InlineData(@"MicrosoftAccount\x", @"PC\Sam", true)]
    public void Detects_when_UAC_elevated_a_different_account(string? process, string? session, bool expected) =>
        Assert.Equal(expected, WindowsElevationInfoProvider.IsDifferentUser(process, session));

    [Theory]
    [InlineData(-1, "Unknown")]
    [InlineData(512, "512 bytes")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(227_633_266_688L, "212 GB")]
    [InlineData(1_503_238_554L, "1.4 GB")]
    public void Formats_sizes_like_Explorer(long bytes, string expected)
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        try { Assert.Equal(expected, ByteFormatter.Format(bytes)); }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void App_paths_live_under_the_root_and_are_created()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(Path.Combine(dir.Path, "Opifex", "Purgo"));

        paths.EnsureCreated();

        Assert.True(Directory.Exists(paths.LogsDirectory));
        Assert.True(Directory.Exists(paths.JournalDirectory));
        Assert.True(Directory.Exists(paths.ReportsDirectory));
        Assert.StartsWith(paths.Root, paths.SettingsFile);
    }

    [Fact]
    public void Real_data_folder_is_Opifex_Purgo_under_AppData()
    {
        var p = AppPaths.ForCurrentUser().Root;
        Assert.EndsWith(Path.Combine("Opifex", "Purgo"), p);
    }
}
