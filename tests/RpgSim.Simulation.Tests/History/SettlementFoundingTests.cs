using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.History;

public sealed class SettlementFoundingTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");

    [Fact]
    public void A_settlement_with_nobody_in_range_trades_with_the_nearest_it_can_reach()
    {
        var world = new WorldState(LandMap());
        var near = Found(world, new RegionPosition(1, 1));
        var middle = Found(world, new RegionPosition(15, 1));

        var far = Found(world, new RegionPosition(30, 1));

        Assert.Equal([middle.Id], near.TradePartners);
        Assert.Equal([near.Id, far.Id], middle.TradePartners);
        Assert.Equal([middle.Id], far.TradePartners);
    }

    [Fact]
    public void No_trade_opens_with_a_settlement_across_the_sea()
    {
        var map = LandMap();
        for (int y = 0; y < map.Height; y++)
        {
            map[10, y] = new Region(-200.0, 15.0, 800.0, Biome.Ocean);
        }

        var world = new WorldState(map);
        Found(world, new RegionPosition(1, 1));

        var island = Found(world, new RegionPosition(20, 1));

        Assert.Empty(island.TradePartners);
    }

    [Fact]
    public void A_settlement_whose_only_partner_is_abandoned_trades_with_the_next_nearest()
    {
        var world = new WorldState(LandMap());
        var ashford = Found(world, new RegionPosition(1, 1));
        var elmby = Found(world, new RegionPosition(4, 1));
        var farholm = Found(world, new RegionPosition(30, 1));
        Assert.Equal([elmby.Id], ashford.TradePartners);

        var abandoned = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], elmby.Id));
        elmby.Abandon(abandoned.Id);
        SettlementFounding.RelinkLonelyPartners(world, elmby, abandoned.Id);

        Assert.Contains(farholm.Id, ashford.TradePartners);
        var trade = Assert.Single(world.Events.All.OfType<TradeBegan>(), e => e.Causes.Contains(abandoned.Id));
        Assert.Equal([ashford.Id, farholm.Id], new[] { trade.First, trade.Second }.OrderBy(id => id.Value));
    }

    private static Settlement Found(WorldState world, RegionPosition position) =>
        SettlementFounding.Found(world, _humans, position, 100, origin: null, new SeededRandom((ulong)world.Settlements.Count + 1));

    // A flat grassland map, wide enough for settlements far out of trade range.
    private static RegionMap LandMap()
    {
        var map = new RegionMap(40, 4);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                map[x, y] = new Region(100.0, 15.0, 800.0, Biome.Grassland);
            }
        }

        return map;
    }
}
