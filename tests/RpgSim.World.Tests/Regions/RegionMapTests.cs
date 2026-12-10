using RpgSim.World.Regions;

namespace RpgSim.World.Tests.Regions;

public sealed class RegionMapTests
{
    [Fact]
    public void New_map_has_the_given_size()
    {
        var map = new RegionMap(3, 2);

        Assert.Equal(3, map.Width);
        Assert.Equal(2, map.Height);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void Map_size_must_be_positive(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegionMap(width, height));
    }

    [Fact]
    public void A_region_can_be_set_and_read_back()
    {
        var map = new RegionMap(3, 2);
        var region = new Region(120.0, 14.5, 800.0, Biome.Forest);

        map[2, 1] = region;

        Assert.Equal(region, map[2, 1]);
        Assert.Equal(default, map[1, 1]);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(3, 0)]
    [InlineData(0, 2)]
    public void Reading_outside_the_map_throws(int x, int y)
    {
        var map = new RegionMap(3, 2);

        Assert.False(map.Contains(x, y));
        Assert.Throws<ArgumentOutOfRangeException>(() => map[x, y]);
    }

    [Theory]
    [InlineData(-0.5, false)]
    [InlineData(0.0, true)]
    [InlineData(250.0, true)]
    public void Region_is_land_at_or_above_sea_level(double elevation, bool expected)
    {
        Assert.Equal(expected, new Region(elevation, 10.0, 500.0, Biome.Grassland).IsLand);
    }
}
