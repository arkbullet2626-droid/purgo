using System.Text.Json;
using System.Text.Json.Nodes;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Logging;
using Purgo.Core.Platform;

namespace Purgo.Core.RestorePoints;

/// <summary>
/// Creates a System Restore point before every apply session, and makes sure it really exists.
///
/// The catch with Windows: by default it silently skips a new restore point if one was made in the last
/// 24 hours, while still reporting success. Purgo works around that by briefly setting
/// SystemRestorePointCreationFrequency to 0 (no limit), creating the point, then putting the setting back
/// exactly as it was (including "didn't exist"). A marker file records the original value first, so if Purgo
/// crashes in between, the next launch restores it.
///
/// It then checks the newest restore point's sequence number actually changed, and if not, says so plainly.
/// </summary>
public sealed class RestorePointService
{
    public const string FrequencyKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
    public const string FrequencyValue = "SystemRestorePointCreationFrequency";
    public const int DefaultMaxSizePercent = 5;

    private static readonly JsonObject FrequencyTarget =
        RegistryValueHandler.TargetFor(RegistryRoot.LocalMachine, FrequencyKey, FrequencyValue);

    private readonly ISystemRestoreApi _api;
    private readonly RegistryValueHandler _registry;
    private readonly string _markerPath;
    private readonly ILog _log;

    public RestorePointService(ISystemRestoreApi api, IRegistry registry, string markerPath, ILog? log = null)
    {
        _api = api;
        _registry = new RegistryValueHandler(registry);
        _markerPath = markerPath;
        _log = log ?? NullLog.Instance;
    }

    public string SystemDrive => _api.SystemDrive;

    public bool IsProtectionEnabled()
    {
        try
        {
            return _api.IsProtectionEnabled();
        }
        catch (Exception ex)
        {
            _log.Warn("Could not check whether System Protection is on.", ex);
            return false;
        }
    }

    /// <summary>Turns on System Protection for the Windows drive and caps its storage. Returns a plain-English error, or null.</summary>
    public string? EnableProtection(int maxSizePercent = DefaultMaxSizePercent)
    {
        try
        {
            var rc = _api.EnableProtection();
            if (rc != 0)
            {
                _log.Warn($"Enabling System Protection failed with code {rc}.");
                return $"Windows wouldn't turn on System Protection (error {rc}). It may be switched off by a policy on this PC.";
            }
            if (!_api.TrySetMaxSize(maxSizePercent))
                _log.Warn("System Protection is on, but setting the storage limit failed; Windows' default is used.");
            _log.Info($"System Protection turned on for {_api.SystemDrive}.");
            return null;
        }
        catch (Exception ex)
        {
            _log.Error("Enabling System Protection failed.", ex);
            return "Windows wouldn't turn on System Protection: " + ex.Message;
        }
    }

    public RestorePointRecord Create(string description)
    {
        var record = new RestorePointRecord { Description = description };

        if (!IsProtectionEnabled())
        {
            record.Message = "System Protection is off, so Windows can't make restore points.";
            return record;
        }

        record.Attempted = true;
        JsonObject? originalFrequency = null;
        try
        {
            originalFrequency = _registry.Detect(FrequencyTarget);
            WriteMarker(originalFrequency);
            _registry.Write(FrequencyTarget, RegistryValueHandler.DWord(0));

            var before = _api.GetNewestSequenceNumber();
            var rc = _api.CreateRestorePoint(description);
            var after = _api.GetNewestSequenceNumber();

            if (rc == 0 && after is not null && after != before)
            {
                record.Created = true;
                record.SequenceNumber = after;
                _log.Info($"Restore point {after} created.");
            }
            else if (rc == 0)
            {
                record.Message = "Windows said it made a restore point, but none appeared. Windows sometimes skips them, for example right after another one or when the disk is nearly full.";
                _log.Warn("CreateRestorePoint returned success but no new restore point appeared.");
            }
            else
            {
                record.Message = $"Windows couldn't create a restore point (error {rc}).";
                _log.Warn($"CreateRestorePoint failed with code {rc}.");
            }
        }
        catch (Exception ex)
        {
            record.Message = "Windows couldn't create a restore point: " + ex.Message;
            _log.Error("Creating a restore point failed.", ex);
        }
        finally
        {
            if (originalFrequency is not null)
                RestoreFrequency(originalFrequency);
        }

        return record;
    }

    /// <summary>
    /// Run at startup. If Purgo crashed while the 24-hour limit was switched off, put the original setting back.
    /// </summary>
    public void RecoverAfterCrash()
    {
        if (!File.Exists(_markerPath)) return;
        try
        {
            var saved = JsonNode.Parse(File.ReadAllText(_markerPath))?.AsObject();
            if (saved is not null)
            {
                _log.Warn("Found an unfinished restore point step from last time; restoring the original Windows setting.");
                RestoreFrequency(saved);
            }
            else
            {
                File.Delete(_markerPath);
            }
        }
        catch (Exception ex)
        {
            _log.Error("Could not recover the restore point frequency setting.", ex);
        }
    }

    private void WriteMarker(JsonObject original)
    {
        var dir = Path.GetDirectoryName(_markerPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(_markerPath, original.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private void RestoreFrequency(JsonObject original)
    {
        try
        {
            _registry.Write(FrequencyTarget, original);
            File.Delete(_markerPath);
        }
        catch (Exception ex)
        {
            // Leave the marker so the next launch tries again.
            _log.Error("Could not put the restore point frequency setting back; will retry next launch.", ex);
        }
    }
}
