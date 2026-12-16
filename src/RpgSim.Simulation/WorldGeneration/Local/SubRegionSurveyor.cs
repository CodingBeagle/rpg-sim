using RpgSim.World;
using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.WorldGeneration.Local;

/// <summary>
/// Measures what a sub-region holds (its biomes, terrain, temperature and
/// height) for the hover boxes of the sub-region map.
/// </summary>
public static class SubRegionSurveyor
{
    // Every 4th tile in each direction: 256 samples a sub-region, plenty for
    // shares rounded to a few percent, and fast enough to survey a whole region
    // (64 sub-regions) when its map opens.
    private const int SampleStep = 4;

    /// <summary>Surveys <paramref name="subRegion"/> by sampling its tiles.</summary>
    public static SubRegionSurvey Survey(TerrainField field, SubRegionPosition subRegion)
    {
        ArgumentNullException.ThrowIfNull(field);

        var biomes = new Dictionary<Biome, int>();
        var terrains = new Dictionary<Terrain, int>();
        double temperatureSum = 0.0;
        double elevationSum = 0.0;
        int samples = 0;

        var first = subRegion.FirstTile;
        for (int y = SampleStep / 2; y < WorldScale.TilesPerSubRegion; y += SampleStep)
        {
            for (int x = SampleStep / 2; x < WorldScale.TilesPerSubRegion; x += SampleStep)
            {
                var ground = field.At(new TilePosition(first.X + x, first.Y + y));
                biomes[ground.Biome] = biomes.GetValueOrDefault(ground.Biome) + 1;
                terrains[ground.Terrain] = terrains.GetValueOrDefault(ground.Terrain) + 1;
                temperatureSum += ground.TemperatureCelsius;
                elevationSum += ground.ElevationMeters;
                samples++;
            }
        }

        return new SubRegionSurvey(
            subRegion,
            Shares(biomes, samples),
            Shares(terrains, samples),
            temperatureSum / samples,
            elevationSum / samples);
    }

    // Largest share first; ties in enum order, so the result never depends on
    // dictionary order.
    private static KeyValuePair<T, double>[] Shares<T>(Dictionary<T, int> counts, int total)
        where T : struct, Enum =>
        [.. counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .Select(pair => new KeyValuePair<T, double>(pair.Key, (double)pair.Value / total))];
}
