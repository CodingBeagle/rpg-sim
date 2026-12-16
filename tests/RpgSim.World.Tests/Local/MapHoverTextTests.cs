using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Local;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Local;

public sealed class MapHoverTextTests
{
    private static readonly EntityKind _humans = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);

    [Fact]
    public void A_region_box_names_the_region_its_biome_and_its_climate()
    {
        var world = WorldWithTown(out _);

        var lines = MapHoverText.ForRegion(world, new RegionPosition(1, 0), showSites: false);

        Assert.Equal(["Region (1, 0)", "Forest", "About 12 °C, 240 m high"], lines);
    }

    [Fact]
    public void Sites_show_only_when_asked_for()
    {
        var world = WorldWithTown(out var town);

        Assert.DoesNotContain(MapHoverText.ForRegion(world, town.Position, showSites: false), line => line.Contains("Elmby", StringComparison.Ordinal));
        Assert.Contains("Elmby, a human town of 30", MapHoverText.ForRegion(world, town.Position, showSites: true));
    }

    [Fact]
    public void A_sub_region_box_lists_its_biomes_and_terrain_largest_first_and_drops_slivers()
    {
        var survey = new SubRegionSurvey(
            new SubRegionPosition(9, 2),
            [new(Biome.Taiga, 0.75), new(Biome.Forest, 0.22), new(Biome.Ocean, 0.03)],
            [new(Terrain.Trees, 0.6), new(Terrain.TallGrass, 0.38), new(Terrain.Sand, 0.02)],
            5.6,
            113.4);

        var lines = MapHoverText.ForSubRegion(survey);

        Assert.Equal(
            ["Sub-region (9, 2) in region (1, 0)", "Taiga 75%, Forest 22%", "trees 60%, tall grass 38%", "About 6 °C, 113 m high"],
            lines);
    }

    [Fact]
    public void Under_the_sea_the_box_gives_the_depth()
    {
        var lines = MapHoverText.ForTile(new TilePosition(70, 3), Terrain.DeepWater, Biome.Ocean, 9.2, -312.0);

        Assert.Equal(["Tile (70, 3) in sub-region (1, 0)", "Deep water", "Ocean", "About 9 °C, 312 m deep"], lines);
    }

    private static WorldState WorldWithTown(out Settlement town)
    {
        var map = new RegionMap(2, 1);
        map[0, 0] = new Region(30, 14, 900, Biome.Grassland);
        map[1, 0] = new Region(240, 12.3, 1100, Biome.Forest);
        var world = new WorldState(map);
        town = new Settlement(new SiteId(0), "Elmby", _humans, new RegionPosition(0, 0), 30, GameDate.Start);
        world.AddSettlement(town);
        return world;
    }
}
