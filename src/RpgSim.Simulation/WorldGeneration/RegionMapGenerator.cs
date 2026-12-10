using RpgSim.Simulation.Randomness;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.WorldGeneration;

/// <summary>
/// Builds the physical world map from a seed: elevation, then climate, then
/// biomes. Each stage is its own class with plain inputs and outputs, so it
/// can be tested and tuned on its own.
/// </summary>
public static class RegionMapGenerator
{
    /// <summary>Generates a region map. The same seed and settings always give the same map.</summary>
    public static RegionMap Generate(ulong seed, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var random = new SeededRandom(seed).Fork("world-generation");

        double[,] elevations = ElevationStage.Generate(random, settings);
        double[,] temperatures = ClimateStage.Temperatures(elevations, random, settings);
        double[,] rainfall = ClimateStage.Rainfall(elevations, temperatures, random, settings);

        var map = new RegionMap(settings.Width, settings.Height);
        for (int y = 0; y < settings.Height; y++)
        {
            for (int x = 0; x < settings.Width; x++)
            {
                var biome = BiomeClassifier.Classify(
                    elevations[x, y], temperatures[x, y], rainfall[x, y], settings.MountainMeters);
                map[x, y] = new Region(elevations[x, y], temperatures[x, y], rainfall[x, y], biome);
            }
        }

        return map;
    }
}
