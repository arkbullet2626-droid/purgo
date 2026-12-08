using Purgo.Core.Logging;

namespace Purgo.Tests;

public class RollingFileLogTests
{
    [Fact]
    public void Writes_a_daily_file_with_level_and_message()
    {
        using var dir = new TempDir();
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var log = new RollingFileLog(dir.Path, () => now);

        log.Info("hello");
        log.Error("boom", new InvalidOperationException("bad"));

        var text = File.ReadAllText(Path.Combine(dir.Path, "purgo-20261208.log"));
        Assert.Contains("[INFO] hello", text);
        Assert.Contains("[ERROR] boom", text);
        Assert.Contains("InvalidOperationException", text);
    }

    [Fact]
    public void Below_minimum_level_is_skipped()
    {
        using var dir = new TempDir();
        var log = new RollingFileLog(dir.Path) { MinimumLevel = LogLevel.Warning };
        log.Info("quiet");
        Assert.False(File.Exists(log.CurrentFilePath));
    }

    [Fact]
    public void Rolls_when_the_file_is_too_big()
    {
        using var dir = new TempDir();
        var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var log = new RollingFileLog(dir.Path, () => now) { MaxFileBytes = 200 };

        for (var i = 0; i < 20; i++) log.Info("line number " + i + " with some padding text");

        Assert.True(File.Exists(Path.Combine(dir.Path, "purgo-20261208.log.1")));
        Assert.True(File.Exists(Path.Combine(dir.Path, "purgo-20261208.log")));
    }

    [Fact]
    public void Prunes_files_older_than_retention()
    {
        using var dir = new TempDir();
        File.WriteAllText(Path.Combine(dir.Path, "purgo-20261101.log"), "old");
        File.WriteAllText(Path.Combine(dir.Path, "purgo-20261101.log.1"), "old");
        File.WriteAllText(Path.Combine(dir.Path, "purgo-20261207.log"), "recent");
        File.WriteAllText(Path.Combine(dir.Path, "notes.txt"), "not ours");
        var log = new RollingFileLog(dir.Path, () => new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));

        log.PruneOldFiles();

        Assert.False(File.Exists(Path.Combine(dir.Path, "purgo-20261101.log")));
        Assert.False(File.Exists(Path.Combine(dir.Path, "purgo-20261101.log.1")));
        Assert.True(File.Exists(Path.Combine(dir.Path, "purgo-20261207.log")));
        Assert.True(File.Exists(Path.Combine(dir.Path, "notes.txt")));
    }
}
