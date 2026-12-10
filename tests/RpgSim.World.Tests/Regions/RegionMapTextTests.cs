using RpgSim.World.Regions;

namespace RpgSim.World.Tests.Regions;

public sealed class RegionMapTextTests
{
    [Fact]
    public void Each_region_becomes_one_character_row_by_row()
    {
        var map = new RegionMap(3, 2);
        map[0, 0] = new Region(-100.0, 10.0, 500.0, Biome.Ocean);
        map[1, 0] = new Region(100.0, 10.0, 1000.0, Biome.Forest);
        map[2, 0] = new Region(2500.0, 0.0, 500.0, Biome.Mountain);
        map[0, 1] = new Region(100.0, 25.0, 100.0, Biome.Desert);
        map[1, 1] = new Region(100.0, 25.0, 2000.0, Biome.Jungle);
        map[2, 1] = new Region(100.0, -20.0, 100.0, Biome.Glacier);

        Assert.Equal("~T^\n:J*\n", RegionMapText.Format(map));
    }

    [Fact]
    public void Every_biome_has_its_own_character()
    {
        char[] symbols = [.. Enum.GetValues<Biome>().Select(RegionMapText.SymbolFor)];

        Assert.Equal(symbols.Length, symbols.Distinct().Count());
    }
}
