using Purgo.Core.Settings;

namespace Purgo.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void Missing_file_gives_defaults()
    {
        using var dir = new TempDir();
        var s = new SettingsStore(Path.Combine(dir.Path, "settings.json")).Load();

        Assert.False(s.WelcomeShown);
        Assert.True(s.CheckForUpdates);
        Assert.False(s.DryRun);
        Assert.Equal(PcPreset.NotChosen, s.DefaultPreset);
    }

    [Fact]
    public void Save_then_load_round_trips()
    {
        using var dir = new TempDir();
        var path = Path.Combine(dir.Path, "sub", "settings.json");
        var store = new SettingsStore(path);
        var when = new DateTimeOffset(2026, 12, 8, 22, 0, 0, TimeSpan.Zero);

        store.Save(new PurgoSettings
        {
            WelcomeShown = true,
            DefaultPreset = PcPreset.UsedPc,
            ShowProtectedItems = true,
            CheckForUpdates = false,
            LastSessionUtc = when,
            LastSeenBuild = 26100,
        });
        var loaded = store.Load();

        Assert.True(loaded.WelcomeShown);
        Assert.Equal(PcPreset.UsedPc, loaded.DefaultPreset);
        Assert.True(loaded.ShowProtectedItems);
        Assert.False(loaded.CheckForUpdates);
        Assert.Equal(when, loaded.LastSessionUtc);
        Assert.Equal(26100, loaded.LastSeenBuild);
        Assert.False(File.Exists(path + ".tmp"));
        Assert.Contains("\"usedPc\"", File.ReadAllText(path));
    }

    [Fact]
    public void Corrupt_file_gives_defaults_and_is_kept_as_bad()
    {
        using var dir = new TempDir();
        var path = Path.Combine(dir.Path, "settings.json");
        File.WriteAllText(path, "{ this is not json");

        var s = new SettingsStore(path).Load();

        Assert.False(s.WelcomeShown);
        Assert.True(File.Exists(path + ".bad"));
    }

    [Fact]
    public void Unknown_fields_from_a_newer_version_are_ignored()
    {
        using var dir = new TempDir();
        var path = Path.Combine(dir.Path, "settings.json");
        File.WriteAllText(path, """{ "welcomeShown": true, "someFutureSetting": 42 }""");

        Assert.True(new SettingsStore(path).Load().WelcomeShown);
    }
}
