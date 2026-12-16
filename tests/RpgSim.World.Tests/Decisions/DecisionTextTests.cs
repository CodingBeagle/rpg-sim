using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Decisions;

public sealed class DecisionTextTests
{
    private static readonly EntityKind _people = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(60, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.GainWealth], [Biome.Grassland]);

    [Fact]
    public void Each_month_on_the_road_is_its_own_entry_saying_where_the_figure_went_and_what_it_saw()
    {
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(new SiteId(0), "Redford", _people, new RegionPosition(5, 1), 100, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Millby", _people, new RegionPosition(3, 2), 100, GameDate.Start));
        var log = new DecisionLog();

        log.Record(Trip(month: 0, setOut: true, from: new(1, 1), path: [new(2, 1), new(3, 1)], seen: [new SiteId(1)]));
        log.Record(Trip(month: 1, setOut: false, from: new(3, 1), path: [new(4, 1), new(5, 1)], seen: []));

        Assert.Equal(2, log.Entries.Count);
        Assert.Equal(
            "Set out for Redford to trade; went through (2, 1), (3, 1); saw Millby.",
            DecisionText.Sentence(log.Entries[0], world).PlainText);
        Assert.Equal(
            "Travelled on toward Redford; went through (4, 1), (5, 1); arrived.",
            DecisionText.Sentence(log.Entries[1], world).PlainText);
    }

    private static TravelledToTrade Trip(int month, bool setOut, RegionPosition from, RegionPosition[] path, SiteId[] seen) =>
        new(new FigureId(0), GameDate.FromMonths(month), 0.7, [], ["gain wealth (greed 90)"], setOut, from, path, seen, new SiteId(0));
}
