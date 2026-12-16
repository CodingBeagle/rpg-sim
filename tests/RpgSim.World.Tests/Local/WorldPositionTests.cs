using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.World.Tests.Local;

public sealed class WorldPositionTests
{
    [Theory]
    [InlineData(0, 0, 0, 0, 0, 0)]
    [InlineData(63, 63, 0, 0, 0, 0)]
    [InlineData(64, 0, 1, 0, 0, 0)]
    [InlineData(511, 511, 7, 7, 0, 0)]
    [InlineData(512, 1030, 8, 16, 1, 2)]
    [InlineData(-1, -1, -1, -1, -1, -1)]
    public void A_tile_knows_its_sub_region_and_region(int x, int y, int subX, int subY, int regionX, int regionY)
    {
        var tile = new TilePosition(x, y);

        Assert.Equal(new SubRegionPosition(subX, subY), tile.SubRegion);
        Assert.Equal(new RegionPosition(regionX, regionY), tile.Region);
    }

    [Fact]
    public void A_sub_region_within_a_region_starts_at_the_right_tile()
    {
        var subRegion = SubRegionPosition.Within(new RegionPosition(2, 3), 1, 7);

        Assert.Equal(new SubRegionPosition(17, 31), subRegion);
        Assert.Equal(new RegionPosition(2, 3), subRegion.Region);
        Assert.Equal(new TilePosition(17 * 64, 31 * 64), subRegion.FirstTile);
    }

    [Fact]
    public void Sub_regions_within_a_region_are_counted_from_0_to_7()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SubRegionPosition.Within(new RegionPosition(0, 0), 8, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SubRegionPosition.Within(new RegionPosition(0, 0), 0, -1));
    }
}
