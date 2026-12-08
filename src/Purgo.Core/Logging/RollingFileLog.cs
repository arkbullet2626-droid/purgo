using System.Globalization;
using System.Text;

namespace Purgo.Core.Logging;

/// <summary>
/// One log file per day (purgo-YYYYMMDD.log). A day's file rolls to .1, .2 ... once it passes
/// <see cref="MaxFileBytes"/>, and files older than <see cref="RetentionDays"/> are deleted on startup.
/// Thread-safe; never throws (logging must not crash the app).
/// </summary>
public sealed class RollingFileLog : ILog
{
    private readonly object _gate = new();
    private readonly string _directory;
    private readonly Func<DateTimeOffset> _clock;

    public RollingFileLog(string directory, Func<DateTimeOffset>? clock = null)
    {
        _directory = directory;
        _clock = clock ?? (() => DateTimeOffset.Now);
        Directory.CreateDirectory(_directory);
    }

    public long MaxFileBytes { get; init; } = 5 * 1024 * 1024;
    public int RetentionDays { get; init; } = 14;
    public LogLevel MinimumLevel { get; set; } = LogLevel.Info;

    public string CurrentFilePath => Path.Combine(_directory, FileNameFor(_clock()));

    internal static string FileNameFor(DateTimeOffset when) =>
        "purgo-" + when.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log";

    public void Write(LogLevel level, string message, Exception? exception = null)
    {
        if (level < MinimumLevel) return;
        try
        {
            var now = _clock();
            var sb = new StringBuilder()
                .Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture))
                .Append(" [").Append(level.ToString().ToUpperInvariant()).Append("] ")
                .Append(message);
            if (exception is not null)
                sb.AppendLine().Append(exception);
            sb.AppendLine();

            lock (_gate)
            {
                var path = Path.Combine(_directory, FileNameFor(now));
                RollIfNeeded(path);
                File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Never let logging take the app down.
        }
    }

    private void RollIfNeeded(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length < MaxFileBytes) return;

        // Find the next free suffix: purgo-20261208.log.1, .2, ...
        var n = 1;
        while (File.Exists(path + "." + n)) n++;
        File.Move(path, path + "." + n);
    }

    /// <summary>Deletes log files older than the retention window. Call once at startup.</summary>
    public void PruneOldFiles()
    {
        try
        {
            var cutoff = _clock().AddDays(-RetentionDays);
            foreach (var file in Directory.EnumerateFiles(_directory, "purgo-*.log*"))
            {
                var name = Path.GetFileName(file);
                if (name.Length < 14) continue;
                var stamp = name.Substring(6, 8);
                if (DateTime.TryParseExact(stamp, "yyyyMMdd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var day) && day < cutoff.Date)
                {
                    File.Delete(file);
                }
            }
        }
        catch
        {
            // Best effort.
        }
    }
}
