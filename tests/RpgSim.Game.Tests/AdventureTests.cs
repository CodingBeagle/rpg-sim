using RpgSim.Simulation.WorldGeneration;
using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World;
using RpgSim.World.History;
using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.Game.Tests;

public sealed class AdventureTests
{
    // A tiny world: one grassland region in the middle of the sea.
    private static readonly TerrainField _field = IslandField();
    private static readonly GameDate _noon = GameDate.FromMonths(6000).AddMinutes(12 * 60);

    [Fact]
    public void A_step_moves_one_tile_and_takes_one_minute()
    {
        var (start, direction) = WalkableStep();
        var adventure = Adventure.Begin(_field, start, _noon);

        Assert.True(adventure.TryStep(direction));

        var (dx, dy) = direction.Offset();
        Assert.Equal(new TilePosition(start.X + dx, start.Y + dy), adventure.Position);
        Assert.Equal(_noon.AddMinutes(1), adventure.Clock);
    }

    [Fact]
    public void A_blocked_step_neither_moves_nor_takes_time()
    {
        var start = LastWalkableTileBeforeTheSea();
        var adventure = Adventure.Begin(_field, start, _noon);

        Assert.False(adventure.TryStep(Direction.West));

        Assert.Equal(start, adventure.Position);
        Assert.Equal(_noon, adventure.Clock);
    }

    [Fact]
    public void Nobody_can_start_in_deep_water()
    {
        Assert.Throws<ArgumentException>(() => Adventure.Begin(_field, new TilePosition(0, 0), _noon));
    }

    [Theory]
    [InlineData(Direction.NorthEast, 1, -1)]
    [InlineData(Direction.SouthWest, -1, 1)]
    [InlineData(Direction.South, 0, 1)]
    public void Directions_move_on_the_grid_with_y_growing_south(Direction direction, int dx, int dy)
    {
        Assert.Equal((dx, dy), direction.Offset());
    }

    [Fact]
    public void Play_starts_at_eight_in_the_morning_of_the_month_after_history()
    {
        var historyEnd = GameDate.FromMonths(6000);

        var start = Adventure.StartTime(historyEnd);

        Assert.Equal((501, 1, 1, 8, 0), (start.Year, start.Month, start.Day, start.Hour, start.Minute));
    }

    [Fact]
    public void Trees_rock_and_deep_water_block_and_everything_else_is_walkable()
    {
        Terrain[] blocking = [Terrain.Trees, Terrain.Rock, Terrain.DeepWater];

        foreach (var terrain in Enum.GetValues<Terrain>())
        {
            Assert.Equal(blocking.Contains(terrain), Passability.Blocks(terrain));
        }
    }

    internal static TerrainField IslandField()
    {
        var map = new RegionMap(3, 3);
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                map[x, y] = new Region(-2000, 15, 800, Biome.Ocean);
            }
        }

        map[1, 1] = new Region(200, 15, 600, Biome.Grassland);
        return new TerrainField(1, map, WorldGenSettings.Prototype);
    }

    // A walkable tile near the island's middle with a walkable tile east of it.
    private static (TilePosition Start, Direction Direction) WalkableStep()
    {
        int middle = WorldScale.TilesPerRegion + (WorldScale.TilesPerRegion / 2);
        for (int x = middle; x < middle + 100; x++)
        {
            var tile = new TilePosition(x, middle);
            if (Adventure.CanStandOn(_field, tile) && Adventure.CanStandOn(_field, new TilePosition(x + 1, middle)))
            {
                return (tile, Direction.East);
            }
        }

        throw new InvalidOperationException("No walkable step found.");
    }

    // Walking west from the middle of the island, the last tile before the first blocked one.
    private static TilePosition LastWalkableTileBeforeTheSea()
    {
        int middle = WorldScale.TilesPerRegion + (WorldScale.TilesPerRegion / 2);
        var previous = new TilePosition(middle, middle);
        for (int x = middle; x > 0; x--)
        {
            var tile = new TilePosition(x, middle);
            if (!Adventure.CanStandOn(_field, tile))
            {
                return previous;
            }

            previous = tile;
        }

        throw new InvalidOperationException("Never reached the sea.");
    }
}
