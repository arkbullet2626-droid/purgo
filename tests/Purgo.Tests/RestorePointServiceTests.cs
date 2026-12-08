using Purgo.Core.Platform;
using Purgo.Core.RestorePoints;
using Purgo.Tests.Fakes;

namespace Purgo.Tests;

public class RestorePointServiceTests : IDisposable
{
    private readonly TempDir _dir = new();
    private readonly FakeRegistry _reg = new();
    private readonly FakeSystemRestoreApi _api = new();
    private string Marker => Path.Combine(_dir.Path, "restorepoint-pending.json");

    public void Dispose() => _dir.Dispose();

    private RestorePointService Service() => new(_api, _reg, Marker);

    private int? Frequency() =>
        _reg.GetInt(RegistryRoot.LocalMachine, RestorePointService.FrequencyKey, RestorePointService.FrequencyValue);

    [Fact]
    public void Creates_a_point_and_removes_the_temporary_frequency_value()
    {
        int? duringCreate = -1;
        _api.DuringCreate = () => duringCreate = Frequency();

        var r = Service().Create("Purgo: test");

        Assert.True(r.Created);
        Assert.Equal(11, r.SequenceNumber);
        Assert.Equal(0, duringCreate);           // limit lifted while creating
        Assert.Null(Frequency());                // and the value removed again, as it didn't exist before
        Assert.False(File.Exists(Marker));
    }

    [Fact]
    public void Puts_back_an_existing_frequency_value_exactly()
    {
        _reg.With(RegistryRoot.LocalMachine, RestorePointService.FrequencyKey, RestorePointService.FrequencyValue, 720);
        Service().Create("x");
        Assert.Equal(720, Frequency());
    }

    [Fact]
    public void Detects_windows_silently_skipping_the_restore_point()
    {
        _api.SilentlySkip = true;
        var r = Service().Create("x");

        Assert.True(r.Attempted);
        Assert.False(r.Created);
        Assert.Contains("none appeared", r.Message);
        Assert.Null(Frequency());
    }

    [Fact]
    public void Reports_an_error_code_plainly()
    {
        _api.CreateResult = 1058;
        var r = Service().Create("x");
        Assert.False(r.Created);
        Assert.Contains("1058", r.Message);
        Assert.Null(Frequency());
    }

    [Fact]
    public void Does_not_try_when_system_protection_is_off()
    {
        _api.Enabled = false;
        var r = Service().Create("x");
        Assert.False(r.Attempted);
        Assert.Contains("System Protection is off", r.Message);
        Assert.Empty(_api.Created);
    }

    [Fact]
    public void Enabling_protection_sets_the_size_cap()
    {
        _api.Enabled = false;
        Assert.Null(Service().EnableProtection());
        Assert.True(_api.Enabled);
        Assert.Equal(5, _api.MaxSizeSet);
    }

    [Fact]
    public void Enabling_protection_failure_is_explained()
    {
        _api.Enabled = false;
        _api.EnableResult = 5;
        Assert.Contains("policy", Service().EnableProtection());
    }

    [Fact]
    public void Recovers_the_original_setting_after_a_crash_mid_create()
    {
        _reg.With(RegistryRoot.LocalMachine, RestorePointService.FrequencyKey, RestorePointService.FrequencyValue, 1440);
        // Simulate a crash: marker written with the original, limit set to 0, then the process died.
        _api.DuringCreate = () => throw new InvalidOperationException("simulated crash");
        File.WriteAllText(Marker, """{"exists":true,"type":"DWord","data":1440}""");
        _reg.With(RegistryRoot.LocalMachine, RestorePointService.FrequencyKey, RestorePointService.FrequencyValue, 0);

        Service().RecoverAfterCrash();

        Assert.Equal(1440, Frequency());
        Assert.False(File.Exists(Marker));
    }

    [Fact]
    public void An_exception_during_create_still_restores_the_setting()
    {
        _api.DuringCreate = () => throw new InvalidOperationException("WMI broke");
        var r = Service().Create("x");
        Assert.False(r.Created);
        Assert.Contains("WMI broke", r.Message);
        Assert.Null(Frequency());
        Assert.False(File.Exists(Marker));
    }
}
