using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.History;

public sealed class HistoryTextTests
{
    private static readonly EntityKind _humans = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);

    [Fact]
    public void Each_event_type_reads_as_a_sentence()
    {
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", _humans, new RegionPosition(2, 3), 120, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Elmby", _humans, new RegionPosition(4, 3), 30, GameDate.FromMonths(28)));
        var log = world.Events;
        log.Add(new SettlementFounded(log.NextId, GameDate.Start, [], new SiteId(0), null, 120));
        log.Add(new SettlementFounded(log.NextId, GameDate.FromMonths(28), [], new SiteId(1), new SiteId(0), 30));
        log.Add(new TradeBegan(log.NextId, GameDate.FromMonths(28), [new EventId(1)], new SiteId(0), new SiteId(1)));
        log.Add(new FamineStruck(log.NextId, GameDate.FromMonths(40), [], new SiteId(1), 4));
        log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(50), [], new SiteId(1)));

        string[] lines = HistoryText.DescribeAll(world).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(
            [
                "#0 year 1, month 1: 120 humans founded Ashford at (2, 3).",
                "#1 year 3, month 5: 30 settlers from Ashford founded Elmby at (4, 3).",
                "#2 year 3, month 5: Ashford and Elmby began to trade. (because of #1)",
                "#3 year 4, month 5: Famine struck Elmby; 4 starved.",
                "#4 year 5, month 3: The last people of Elmby abandoned it.",
            ],
            lines);
    }
}
