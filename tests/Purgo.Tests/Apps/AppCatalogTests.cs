using Purgo.Core.Apps;

namespace Purgo.Tests.Apps;

public class AppCatalogTests
{
    private static InstalledApp Store(string id) => new() { Source = AppSource.Store, Id = id, DisplayName = id };
    private static InstalledApp Program(string name, string publisher = "") =>
        new() { Source = AppSource.Program, Id = name, DisplayName = name, Publisher = publisher };

    [Fact]
    public void Embedded_catalog_loads_and_every_entry_is_well_formed()
    {
        var catalog = AppCatalog.LoadEmbedded();

        Assert.True(catalog.Apps.Count >= 50);
        Assert.Equal(catalog.Apps.Count, catalog.Apps.Select(a => a.Id).Distinct().Count());
        foreach (var e in catalog.Apps)
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Name), e.Id);
            Assert.False(string.IsNullOrWhiteSpace(e.Description), e.Id);
            Assert.False(string.IsNullOrWhiteSpace(e.IfRemoved), e.Id);
            Assert.True(e.Match.Store is not null || e.Match.Program is not null, e.Id + " has nothing to match");
            if (e.Reinstall?.StoreId is { } sid) Assert.True(Winget.LooksLikeId(sid), e.Id);
            if (e.Reinstall?.WingetId is { } wid) Assert.True(Winget.LooksLikeId(wid), e.Id);
        }
    }

    [Fact]
    public void No_catalog_entry_points_at_a_protected_app()
    {
        foreach (var e in AppCatalog.LoadEmbedded().Apps.Where(a => a.Match.Store is not null))
        {
            var id = e.Match.Store!.TrimEnd('*');
            Assert.True(ProtectedApps.ReasonFor(Store(id)) is null || e.Risk == RiskLevel.Protected,
                $"{e.Id} matches protected package {id}");
        }
    }

    [Fact]
    public void Used_pc_preselects_only_safe_and_your_call_is_never_preselected()
    {
        foreach (var e in AppCatalog.LoadEmbedded().Apps)
        {
            if (e.SelectUsed) Assert.Equal(RiskLevel.Safe, e.Risk);
            if (e.Risk is RiskLevel.YourCall or RiskLevel.Protected) Assert.False(e.SelectNew, e.Id);
        }
    }

    [Fact]
    public void Parse_enforces_selection_rules_whatever_the_file_says()
    {
        var c = AppCatalog.Parse("""
            { "schemaVersion": 1, "apps": [
              { "id": "a", "match": { "store": "X.A" }, "name": "A", "risk": "probablyJunk", "selectNew": true, "selectUsed": true },
              { "id": "b", "match": { "store": "X.B" }, "name": "B", "risk": "yourCall", "selectNew": true, "selectUsed": true }
            ] }
            """);

        Assert.True(c.Apps[0].SelectNew);
        Assert.False(c.Apps[0].SelectUsed);
        Assert.False(c.Apps[1].SelectNew);
        Assert.False(c.Apps[1].SelectUsed);
    }

    [Fact]
    public void Store_match_is_exact_unless_it_ends_with_a_star()
    {
        var c = AppCatalog.Parse("""
            { "apps": [
              { "id": "exact", "match": { "store": "Microsoft.BingNews" }, "name": "News" },
              { "id": "prefix", "match": { "store": "DellInc.*" }, "name": "Dell" }
            ] }
            """);

        Assert.Equal("exact", c.Find(Store("microsoft.bingnews"))?.Id);
        Assert.Null(c.Find(Store("Microsoft.BingNewsExtra")));
        Assert.Equal("prefix", c.Find(Store("DellInc.DellSupportAssistforPCs"))?.Id);
    }

    [Fact]
    public void Program_match_uses_name_and_optional_publisher()
    {
        var c = AppCatalog.Parse("""
            { "apps": [
              { "id": "mcafee", "match": { "program": "^McAfee", "publisher": "McAfee" }, "name": "McAfee" }
            ] }
            """);

        Assert.NotNull(c.Find(Program("McAfee LiveSafe", "McAfee, LLC")));
        Assert.Null(c.Find(Program("McAfee LiveSafe", "Someone else")));
        Assert.Null(c.Find(Store("McAfee")));
    }
}
