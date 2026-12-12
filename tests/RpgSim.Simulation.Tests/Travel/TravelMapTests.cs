using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Travel;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.Travel;

public sealed class TravelMapTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();
    private static readonly RegionPosition _west = new(1, 1);
    private static readonly RegionPosition _east = new(5, 1);

    [Fact]
    public void Walkers_go_around_the_sea_and_fliers_go_straight_over_it()
    {
        var map = MapWithSeaColumn(gapAtBottom: true);

        var walk = TravelMap.For(map).Route(_kinds.Get("human"), _west, _east)!;
        var flight = TravelMap.For(map).Route(_kinds.Get("dragon"), _west, _east)!;

        Assert.All(walk, at => Assert.True(map[at.X, at.Y].IsLand));
        Assert.Contains(new RegionPosition(3, 7), walk);
        Assert.Equal(_east, walk[^1]);
        Assert.Equal([new(2, 1), new(3, 1), new(4, 1), _east], flight);
    }

    [Fact]
    public void Walkers_cannot_reach_land_across_the_sea()
    {
        var map = MapWithSeaColumn(gapAtBottom: false);
        var humans = _kinds.Get("human");

        Assert.False(TravelMap.For(map).CanReach(humans, _west, _east));
        Assert.Null(TravelMap.For(map).Route(humans, _west, _east));
    }

    // An 8x8 land map cut by sea at x = 3, open at the bottom row if asked.
    private static RegionMap MapWithSeaColumn(bool gapAtBottom)
    {
        var map = new RegionMap(8, 8);
        for (int y = 0; y < (gapAtBottom ? 7 : 8); y++)
        {
            map[3, y] = new Region(-100.0, 10.0, 500.0, Biome.Ocean);
        }

        return map;
    }
}
