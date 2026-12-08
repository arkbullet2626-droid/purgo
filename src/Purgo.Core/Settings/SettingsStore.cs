using System.Text.Json;
using System.Text.Json.Serialization;
using Purgo.Core.Logging;

namespace Purgo.Core.Settings;

/// <summary>
/// Loads and saves <see cref="PurgoSettings"/>. Saves are atomic (write temp file, then replace), so a crash
/// or power cut mid-save can't leave a half-written file. A corrupt file is kept as settings.json.bad and
/// Purgo starts with defaults rather than refusing to open.
/// </summary>
public sealed class SettingsStore
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly string _path;
    private readonly ILog _log;
    private readonly object _gate = new();

    public SettingsStore(string path, ILog? log = null)
    {
        _path = path;
        _log = log ?? NullLog.Instance;
    }

    public PurgoSettings Load()
    {
        lock (_gate)
        {
            if (!File.Exists(_path))
                return new PurgoSettings();

            try
            {
                var json = File.ReadAllText(_path);
                var settings = JsonSerializer.Deserialize<PurgoSettings>(json, JsonOptions);
                if (settings is null)
                    throw new JsonException("Settings file was empty.");
                return settings;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException)
            {
                _log.Warn("Settings file could not be read; starting with defaults. The old file was kept as settings.json.bad.", ex);
                TryBackupCorruptFile();
                return new PurgoSettings();
            }
        }
    }

    public void Save(PurgoSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        lock (_gate)
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temp, _path, overwrite: true);
        }
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            File.Copy(_path, _path + ".bad", overwrite: true);
        }
        catch (Exception ex)
        {
            _log.Warn("Could not back up the unreadable settings file.", ex);
        }
    }
}
