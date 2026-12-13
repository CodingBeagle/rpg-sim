using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.History;

public sealed class SettlementPlacementTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");
    private static readonly Region _grassland = new(100.0, 15.0, 800.0, Biome.Grassland);

    [Fact]
    public void Settlers_never_found_on_the_site_of_an_abandoned_settlement()
    {
        // Ocean everywhere but three grassland regions: home, a ruin, and one free region.
        var map = new RegionMap(8, 8);
        var home = new RegionPosition(0, 0);
        var ruin = new RegionPosition(4, 0);
        var free = new RegionPosition(6, 0);
        foreach (var position in new[] { home, ruin, free })
        {
            map[position.X, position.Y] = _grassland;
        }

        var world = new WorldState(map);
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", _humans, home, 300, GameDate.Start));
        var abandoned = new Settlement(new SiteId(1), "Elmby", _humans, ruin, 5, GameDate.Start);
        world.AddSettlement(abandoned);
        abandoned.Abandon(world.Events.Add(new SettlementAbandoned(world.Events.NextId, GameDate.Start, [], abandoned.Id)).Id);

        var destination = SettlementPlacement.SettlerDestination(world, _humans, home, new SeededRandom(1));

        Assert.Equal(free, destination);
    }
}
