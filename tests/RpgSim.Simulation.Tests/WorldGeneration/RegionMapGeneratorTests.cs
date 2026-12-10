using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.WorldGeneration;

public sealed class RegionMapGeneratorTests
{
    private static readonly WorldGenSettings _settings = WorldGenSettings.Prototype;

    [Fact]
    public void Map_has_the_size_from_the_settings()
    {
        var map = RegionMapGenerator.Generate(1, _settings with { Width = 40, Height = 30 });

        Assert.Equal(40, map.Width);
        Assert.Equal(30, map.Height);
    }

    [Fact]
    public void Same_seed_gives_an_identical_map()
    {
        var first = RegionMapGenerator.Generate(7, _settings);
        var second = RegionMapGenerator.Generate(7, _settings);

        Assert.Equal(Regions(first), Regions(second));
    }

    [Fact]
    public void Different_seeds_give_different_maps()
    {
        var first = RegionMapGenerator.Generate(1, _settings);
        var second = RegionMapGenerator.Generate(2, _settings);

        Assert.NotEqual(RegionMapText.Format(first), RegionMapText.Format(second));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Land_covers_the_requested_share_of_the_map(ulong seed)
    {
        var map = RegionMapGenerator.Generate(seed, _settings);

        double landShare = Regions(map).Count(region => region.IsLand) / (double)(map.Width * map.Height);

        Assert.InRange(landShare, _settings.LandFraction - 0.01, _settings.LandFraction + 0.01);
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Map_edges_are_always_ocean(ulong seed)
    {
        var map = RegionMapGenerator.Generate(seed, _settings);

        for (int x = 0; x < map.Width; x++)
        {
            Assert.Equal(Biome.Ocean, map[x, 0].Biome);
            Assert.Equal(Biome.Ocean, map[x, map.Height - 1].Biome);
        }

        for (int y = 0; y < map.Height; y++)
        {
            Assert.Equal(Biome.Ocean, map[0, y].Biome);
            Assert.Equal(Biome.Ocean, map[map.Width - 1, y].Biome);
        }
    }

    [Fact]
    public void Elevation_spans_from_the_deepest_sea_to_the_highest_peak()
    {
        var map = RegionMapGenerator.Generate(1, _settings);
        double[] elevations = [.. Regions(map).Select(region => region.ElevationMeters)];

        Assert.Equal(_settings.HighestPeakMeters, elevations.Max(), precision: 6);
        Assert.Equal(-_settings.DeepestSeaMeters, elevations.Min(), precision: 6);
    }

    [Fact]
    public void World_has_a_varied_mix_of_biomes()
    {
        var map = RegionMapGenerator.Generate(1, _settings);

        int distinctLandBiomes = Regions(map)
            .Where(region => region.IsLand)
            .Select(region => region.Biome)
            .Distinct()
            .Count();

        Assert.True(distinctLandBiomes >= 6, $"Only {distinctLandBiomes} land biomes");
    }

    [Fact]
    public void Prototype_world_for_seed_1_never_changes_unintentionally()
    {
        // The snapshot is the seed-1 world as text (see RegionMapText for the
        // characters), so a change shows up as a readable map diff. If you
        // changed world generation on purpose, regenerate the file and
        // review the diff like any other change.
        string snapshotPath = Path.Combine(AppContext.BaseDirectory, "WorldGeneration", "Snapshots", "seed-1-prototype.txt");
        string expected = File.ReadAllText(snapshotPath).ReplaceLineEndings("\n");

        string actual = RegionMapText.Format(RegionMapGenerator.Generate(1, _settings));

        Assert.Equal(expected, actual);
    }

    private static List<Region> Regions(RegionMap map)
    {
        var regions = new List<Region>(map.Width * map.Height);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                regions.Add(map[x, y]);
            }
        }

        return regions;
    }
}
