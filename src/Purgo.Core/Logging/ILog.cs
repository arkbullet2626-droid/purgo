namespace Purgo.Core.Logging;

public enum LogLevel { Debug, Info, Warning, Error }

/// <summary>
/// Plain-text logging. Keep messages about what Purgo did, not about the person:
/// no user names, file contents or browsing data. Paths and Windows build numbers are fine.
/// </summary>
public interface ILog
{
    void Write(LogLevel level, string message, Exception? exception = null);
}

public static class LogExtensions
{
    public static void Debug(this ILog log, string message) => log.Write(LogLevel.Debug, message);
    public static void Info(this ILog log, string message) => log.Write(LogLevel.Info, message);
    public static void Warn(this ILog log, string message, Exception? ex = null) => log.Write(LogLevel.Warning, message, ex);
    public static void Error(this ILog log, string message, Exception? ex = null) => log.Write(LogLevel.Error, message, ex);
}

/// <summary>Swallows everything. Handy for tests and before logging is set up.</summary>
public sealed class NullLog : ILog
{
    public static readonly NullLog Instance = new();
    public void Write(LogLevel level, string message, Exception? exception = null) { }
}
