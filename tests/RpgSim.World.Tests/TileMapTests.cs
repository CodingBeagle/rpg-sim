namespace RpgSim.World.Tests;

public sealed class TileMapTests
{
    [Fact]
    public void New_map_has_the_given_size_and_fill()
    {
        var map = new TileMap(3, 2, Terrain.ShallowWater);

        Assert.Equal(3, map.Width);
        Assert.Equal(2, map.Height);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Assert.Equal(Terrain.ShallowWater, map[x, y]);
            }
        }
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void Map_size_must_be_positive(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap(width, height));
    }

    [Fact]
    public void Setting_a_tile_changes_only_that_tile()
    {
        var map = new TileMap(3, 3);

        map[2, 1] = Terrain.Rock;

        Assert.Equal(Terrain.Rock, map[2, 1]);
        Assert.Equal(Terrain.Grass, map[1, 2]);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(3, 1, true)]
    [InlineData(4, 0, false)]
    [InlineData(0, 2, false)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    public void Contains_is_true_only_inside_the_map(int x, int y, bool expected)
    {
        var map = new TileMap(4, 2);

        Assert.Equal(expected, map.Contains(x, y));
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(0, 2)]
    [InlineData(-1, 0)]
    public void Tiles_outside_the_map_cannot_be_read_or_written(int x, int y)
    {
        var map = new TileMap(4, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => map[x, y]);
        Assert.Throws<ArgumentOutOfRangeException>(() => map[x, y] = Terrain.Sand);
    }
}
