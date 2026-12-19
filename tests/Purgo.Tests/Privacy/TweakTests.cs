using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Platform;
using Purgo.Core.Privacy;
using Purgo.Tests.Fakes;

namespace Purgo.Tests.Privacy;

public class TweakTests : IDisposable
{
    private readonly TempDir _dir = new();
    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Embedded_list_loads_with_unique_ids_and_plain_text_for_everything()
    {
        var c = TweakCatalog.LoadEmbedded();
        Assert.True(c.Tweaks.Count >= 20);
        Assert.Equal(c.Tweaks.Count, c.Tweaks.Select(t => t.Id).Distinct().Count());
        foreach (var t in c.Tweaks)
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Name), t.Id);
            Assert.False(string.IsNullOrWhiteSpace(t.Description), t.Id);
            Assert.False(string.IsNullOrWhiteSpace(t.IfChanged), t.Id);
            Assert.False(string.IsNullOrWhiteSpace(t.Category), t.Id);
            Assert.All(t.Values, v => Assert.True(v.Key.StartsWith("Software", StringComparison.OrdinalIgnoreCase)
                                                  || v.Key.StartsWith(@"Control Panel\", StringComparison.OrdinalIgnoreCase), t.Id));
        }
    }

    [Fact]
    public void No_two_tweaks_write_the_same_value()
    {
        var all = TweakCatalog.LoadEmbedded().Tweaks.SelectMany(t => t.Values.Select(v => $"{v.Root}\\{v.Key}\\{v.Name}".ToLowerInvariant())).ToList();
        Assert.Equal(all.Count, all.Distinct().Count());
    }

    [Theory]
    [InlineData(TweakLevel.Recommended, true, true)]
    [InlineData(TweakLevel.Optional, true, false)]
    [InlineData(TweakLevel.YourCall, false, false)]
    public void Levels_decide_what_is_ticked(TweakLevel level, bool newPc, bool usedPc)
    {
        var t = new Tweak { Level = level };
        Assert.Equal(newPc, t.SelectNew);
        Assert.Equal(usedPc, t.SelectUsed);
    }

    [Theory]
    [InlineData("any", 19045, true)]
    [InlineData("11", 19045, false)]
    [InlineData("11", 26100, true)]
    [InlineData("10", 19045, true)]
    [InlineData("10", 22631, false)]
    public void Windows_version_filter(string windows, int build, bool applies) =>
        Assert.Equal(applies, new Tweak { Windows = windows }.AppliesTo(build));

    [Theory]
    [InlineData("""{ "tweaks": [ { "id": "x", "values": [ { "root": "classesRoot", "key": "Software\\X", "name": "A", "data": 0 } ] } ] }""")]
    [InlineData("""{ "tweaks": [ { "id": "x", "values": [ { "root": "currentUser", "key": "Software\\..\\X", "name": "A", "data": 0 } ] } ] }""")]
    [InlineData("""{ "tweaks": [ { "id": "x", "values": [] } ] }""")]
    [InlineData("""{ "tweaks": [ { "id": "x", "windows": "12", "values": [ { "root": "currentUser", "key": "Software\\X", "name": "A", "data": 0 } ] } ] }""")]
    public void Bad_entries_are_refused(string json) =>
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => TweakCatalog.Parse(json));

    private static TweakCatalog Two() => TweakCatalog.Parse("""
        { "tweaks": [
          { "id": "ad", "category": "Tracking", "name": "Ad ID", "description": "d", "ifChanged": "i", "level": "recommended",
            "values": [ { "root": "currentUser", "key": "Software\\Ad", "name": "Enabled", "data": 0 } ] },
          { "id": "tips", "category": "Ads", "name": "Tips", "description": "d", "ifChanged": "i", "level": "optional",
            "values": [ { "root": "currentUser", "key": "Software\\Cdm", "name": "A", "data": 0 },
                        { "root": "localMachine", "key": "SOFTWARE\\Pol", "name": "B", "data": 1 } ] }
        ] }
        """);

    [Fact]
    public void Scanner_reports_done_partly_done_and_not_done()
    {
        var reg = new FakeRegistry()
            .With(RegistryRoot.CurrentUser, @"Software\Ad", "Enabled", 0)
            .With(RegistryRoot.CurrentUser, @"Software\Cdm", "A", 0);
        var states = new TweakScanner(reg, Two()).Scan(26100);

        Assert.True(states.Single(s => s.Tweak.Id == "ad").IsDone);
        var tips = states.Single(s => s.Tweak.Id == "tips");
        Assert.False(tips.IsDone);
        Assert.Equal(1, tips.ValuesDone);
    }

    [Fact]
    public void A_string_with_the_same_digits_does_not_count_as_done()
    {
        var reg = new FakeRegistry().With(RegistryRoot.CurrentUser, @"Software\Ad", "Enabled", "0");
        Assert.False(new TweakScanner(reg, Two()).Scan(26100).Single(s => s.Tweak.Id == "ad").IsDone);
    }

    [Fact]
    public void Apply_and_undo_puts_every_value_back_including_ones_that_did_not_exist()
    {
        var reg = new FakeRegistry().With(RegistryRoot.CurrentUser, @"Software\Ad", "Enabled", 1);
        var engine = new ChangeEngine(new ChangeHandlerSet([new RegistryValueHandler(reg)]),
            new ChangeJournal(Path.Combine(_dir.Path, "journal")));
        var plan = Two().Tweaks.SelectMany(t => t.Plan()).ToList();

        Assert.Equal(3, plan.Count);
        Assert.Equal("Tips (1 of 2)", plan[1].Title);
        Assert.Equal("Tracking", plan[0].Group);

        var s = engine.Apply(plan, new ApplyOptions("Privacy settings", false, 26100, "0.5.0"), new RestorePointRecord());
        Assert.All(s.Entries, e => Assert.Equal(EntryStatus.Applied, e.Status));
        Assert.True(new TweakScanner(reg, Two()).Scan(26100).All(x => x.IsDone));

        Assert.True(engine.UndoSession(s.Id).AllOk);
        Assert.Equal(1, reg.GetInt(RegistryRoot.CurrentUser, @"Software\Ad", "Enabled"));
        Assert.False(reg.GetValue(RegistryRoot.CurrentUser, @"Software\Cdm", "A").Exists);
        Assert.False(reg.KeyExists(RegistryRoot.LocalMachine, @"SOFTWARE\Pol"));
    }
}
