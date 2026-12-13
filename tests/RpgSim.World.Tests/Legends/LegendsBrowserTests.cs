using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Legends;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Legends;

public sealed class LegendsBrowserTests
{
    private static LegendsBrowser NewBrowser()
    {
        var humans = new EntityKind(
            "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
            [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", humans, new RegionPosition(2, 3), 120, GameDate.Start));
        world.Events.Add(new SettlementFounded(world.Events.NextId, GameDate.Start, [], new SiteId(0), null, 120));
        var famine = world.Events.Add(new FamineStruck(world.Events.NextId, GameDate.Start, [], new SiteId(0), 30));
        world.AddTale(famine.Id);
        return new LegendsBrowser(WorldLegends.Build(world));
    }

    [Fact]
    public void Starts_at_the_world_overview_with_nowhere_to_go_back_to()
    {
        var browser = NewBrowser();

        Assert.Equal(LegendRef.World, browser.Current.Ref);
        Assert.False(browser.CanGoBack);
    }

    [Fact]
    public void Back_retraces_the_pages_opened()
    {
        var browser = NewBrowser();
        var ashford = LegendRef.ForSettlement(new SiteId(0));
        var humans = new LegendRef(LegendCategory.People, "human");

        browser.Open(ashford);
        browser.Open(humans);
        browser.Open(humans);

        Assert.Equal(humans, browser.Current.Ref);
        browser.Back();
        Assert.Equal(ashford, browser.Current.Ref);
        browser.Back();
        Assert.Equal(LegendRef.World, browser.Current.Ref);
        Assert.False(browser.CanGoBack);
        browser.Back();
        Assert.Equal(LegendRef.World, browser.Current.Ref);
    }

    [Fact]
    public void The_query_filters_the_list()
    {
        var browser = NewBrowser();

        browser.Query = "ash";

        Assert.Equal(["Ashford"], browser.Matches.Select(e => e.Title));
        browser.Query = string.Empty;
        Assert.Equal(3, browser.Matches.Count);
    }

    [Fact]
    public void Groups_start_collapsed_and_open_when_toggled()
    {
        var browser = NewBrowser();

        Assert.Equal(["The World", "People (1, collapsed)", "Settlement (1, collapsed)"], browser.Rows.Select(Describe));

        browser.ToggleGroup(LegendCategory.Settlement);

        Assert.Equal(["The World", "People (1, collapsed)", "Settlement (1)", "Ashford"], browser.Rows.Select(Describe));
    }

    [Fact]
    public void Searching_shows_matches_in_collapsed_groups()
    {
        var browser = NewBrowser();

        browser.Query = "ash";

        Assert.Equal(["Settlement (1)", "Ashford"], browser.Rows.Select(Describe));
        browser.Query = string.Empty;
        Assert.True(browser.IsCollapsed(LegendCategory.Settlement));
    }

    private static string Describe(LegendListRow row) => row.Entry is { } entry
        ? entry.Title
        : $"{row.Category} ({row.Count}{(row.IsCollapsed ? ", collapsed" : string.Empty)})";

    [Fact]
    public void The_tales_have_a_tab_of_their_own_that_starts_open()
    {
        var browser = NewBrowser();
        Assert.Equal(LegendsTab.Entries, browser.Tab);
        Assert.DoesNotContain(browser.Matches, entry => entry.Ref.Category == LegendCategory.Tale);

        browser.ShowTab(LegendsTab.Tales);

        Assert.Equal([LegendCategory.Tale], browser.Matches.Select(entry => entry.Ref.Category));
        Assert.False(browser.Rows[0].IsCollapsed);
        Assert.Equal(2, browser.Rows.Count);
        browser.Open(browser.Rows[1].Entry!.Ref);
        browser.Open(LegendRef.ForSettlement(new SiteId(0)));
        Assert.Equal(LegendsTab.Tales, browser.Tab);
    }
}
