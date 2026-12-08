using System.Text.Json;
using System.Text.Json.Serialization;
using Purgo.Core.Logging;

namespace Purgo.Core.Journal;

/// <summary>
/// Stores the change journal: one JSON file per session in %AppData%\Opifex\Purgo\journal\.
/// One file per session keeps a damaged file from losing the whole history. Every write is atomic
/// (temp file, then replace) and happens after each change, so a crash never loses a change that was made.
/// </summary>
public sealed class ChangeJournal
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly string _directory;
    private readonly ILog _log;
    private readonly object _gate = new();

    public ChangeJournal(string directory, ILog? log = null)
    {
        _directory = directory;
        _log = log ?? NullLog.Instance;
        Directory.CreateDirectory(_directory);
    }

    private string PathFor(Guid sessionId) => Path.Combine(_directory, $"session-{sessionId:N}.json");

    public void Save(ChangeSession session)
    {
        lock (_gate)
        {
            var path = PathFor(session.Id);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(session, JsonOptions));
            File.Move(temp, path, overwrite: true);
        }
    }

    public ChangeSession? Load(Guid sessionId)
    {
        lock (_gate)
        {
            var path = PathFor(sessionId);
            return File.Exists(path) ? Read(path) : null;
        }
    }

    /// <summary>All readable sessions, newest first. Unreadable files are logged and skipped, never deleted.</summary>
    public IReadOnlyList<ChangeSession> LoadAll()
    {
        lock (_gate)
        {
            var sessions = new List<ChangeSession>();
            foreach (var file in Directory.EnumerateFiles(_directory, "session-*.json"))
            {
                var s = Read(file);
                if (s is not null) sessions.Add(s);
            }
            return sessions.OrderByDescending(s => s.StartedAt).ToList();
        }
    }

    /// <summary>
    /// Marks sessions left "in progress" by a crash or power cut as interrupted. Their recorded entries stay undoable.
    /// Call once at startup.
    /// </summary>
    public int MarkInterruptedSessions()
    {
        var count = 0;
        foreach (var s in LoadAll().Where(s => s.Status == SessionStatus.InProgress))
        {
            s.Status = SessionStatus.Interrupted;
            s.FinishedAt ??= s.Entries.Select(e => (DateTimeOffset?)e.Timestamp).Max() ?? s.StartedAt;
            Save(s);
            count++;
        }
        if (count > 0) _log.Warn($"{count} change session(s) were interrupted and have been marked as such.");
        return count;
    }

    private ChangeSession? Read(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<ChangeSession>(File.ReadAllText(path), JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or IOException or NotSupportedException)
        {
            _log.Error($"Could not read journal file {Path.GetFileName(path)}; it was left in place.", ex);
            return null;
        }
    }
}
