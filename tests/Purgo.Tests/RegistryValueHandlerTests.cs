using Purgo.Core.Changes;
using Purgo.Core.Platform;
using Purgo.Tests.Fakes;

namespace Purgo.Tests;

public class RegistryValueHandlerTests
{
    private const string Key = @"Software\Test";

    [Fact]
    public void Detects_missing_value_and_whether_key_exists()
    {
        var reg = new FakeRegistry();
        var h = new RegistryValueHandler(reg);
        var state = h.Detect(RegistryValueHandler.TargetFor(RegistryRoot.CurrentUser, Key, "X"));

        Assert.False(state["exists"]!.GetValue<bool>());
        Assert.False(state["keyExists"]!.GetValue<bool>());
    }

    [Fact]
    public void Round_trips_every_value_type_exactly()
    {
        var reg = new FakeRegistry();
        var h = new RegistryValueHandler(reg);
        reg.SetValue(RegistryRoot.CurrentUser, Key, "s", RegValueKind.String, "hello");
        reg.SetValue(RegistryRoot.CurrentUser, Key, "e", RegValueKind.ExpandString, "%TEMP%\\x");
        reg.SetValue(RegistryRoot.CurrentUser, Key, "d", RegValueKind.DWord, -5);
        reg.SetValue(RegistryRoot.CurrentUser, Key, "q", RegValueKind.QWord, 1L << 40);
        reg.SetValue(RegistryRoot.CurrentUser, Key, "m", RegValueKind.MultiString, new[] { "a", "b" });
        reg.SetValue(RegistryRoot.CurrentUser, Key, "b", RegValueKind.Binary, new byte[] { 1, 2, 255 });

        foreach (var name in new[] { "s", "e", "d", "q", "m", "b" })
        {
            var target = RegistryValueHandler.TargetFor(RegistryRoot.CurrentUser, Key, name);
            var before = h.Detect(target);
            var original = reg.GetValue(RegistryRoot.CurrentUser, Key, name);

            h.Write(target, RegistryValueHandler.DWord(1));
            h.Write(target, before);

            var restored = reg.GetValue(RegistryRoot.CurrentUser, Key, name);
            Assert.Equal(original.Kind, restored.Kind);
            Assert.Equivalent(original.Data, restored.Data);
            Assert.True(h.StatesMatch(before, h.Detect(target)));
        }
    }

    [Fact]
    public void Restoring_a_value_that_did_not_exist_deletes_it_and_the_key_purgo_created()
    {
        var reg = new FakeRegistry();
        var h = new RegistryValueHandler(reg);
        var target = RegistryValueHandler.TargetFor(RegistryRoot.CurrentUser, Key, "X");

        var before = h.Detect(target);
        h.Write(target, RegistryValueHandler.DWord(1));
        Assert.True(reg.KeyExists(RegistryRoot.CurrentUser, Key));

        h.Write(target, before);
        Assert.False(reg.GetValue(RegistryRoot.CurrentUser, Key, "X").Exists);
        Assert.False(reg.KeyExists(RegistryRoot.CurrentUser, Key));
    }

    [Fact]
    public void Restoring_a_missing_value_keeps_a_key_that_already_existed()
    {
        var reg = new FakeRegistry().With(RegistryRoot.CurrentUser, Key, "Other", 5);
        var h = new RegistryValueHandler(reg);
        var target = RegistryValueHandler.TargetFor(RegistryRoot.CurrentUser, Key, "X");

        var before = h.Detect(target);
        h.Write(target, RegistryValueHandler.DWord(1));
        h.Write(target, before);

        Assert.True(reg.KeyExists(RegistryRoot.CurrentUser, Key));
        Assert.True(reg.GetValue(RegistryRoot.CurrentUser, Key, "Other").Exists);
    }

    [Fact]
    public void Same_number_with_different_type_is_not_a_match()
    {
        var h = new RegistryValueHandler(new FakeRegistry());
        var dword = RegistryValueHandler.DWord(1);
        var str = RegistryValueHandler.String("1");
        Assert.False(h.StatesMatch(dword, str));
    }

    [Fact]
    public void Describes_targets_without_personal_data() =>
        Assert.Equal(@"HKLM\SOFTWARE\X\Y",
            new RegistryValueHandler(new FakeRegistry()).DescribeTarget(RegistryValueHandler.TargetFor(RegistryRoot.LocalMachine, @"SOFTWARE\X", "Y")));
}
