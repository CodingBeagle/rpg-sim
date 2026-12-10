using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.WorldGeneration;

public sealed class BiomeClassifierTests
{
    private const double MountainMeters = 2000.0;

    [Theory]
    [InlineData(-10.0, 25.0, 2000.0, Biome.Ocean)]
    [InlineData(100.0, -15.0, 500.0, Biome.Glacier)]
    [InlineData(3000.0, -15.0, 500.0, Biome.Glacier)]
    [InlineData(2500.0, 5.0, 500.0, Biome.Mountain)]
    [InlineData(100.0, -5.0, 800.0, Biome.Tundra)]
    [InlineData(100.0, 3.0, 100.0, Biome.Tundra)]
    [InlineData(100.0, 3.0, 800.0, Biome.Taiga)]
    [InlineData(100.0, 12.0, 100.0, Biome.Desert)]
    [InlineData(100.0, 12.0, 500.0, Biome.Grassland)]
    [InlineData(100.0, 12.0, 1500.0, Biome.Forest)]
    [InlineData(100.0, 26.0, 100.0, Biome.Desert)]
    [InlineData(100.0, 26.0, 800.0, Biome.Savanna)]
    [InlineData(100.0, 26.0, 2000.0, Biome.Jungle)]
    public void Biome_follows_elevation_temperature_and_rainfall(
        double elevation, double temperature, double rainfall, Biome expected)
    {
        Assert.Equal(expected, BiomeClassifier.Classify(elevation, temperature, rainfall, MountainMeters));
    }
}
