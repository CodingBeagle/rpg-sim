using RpgSim.World.Regions;

namespace RpgSim.World.Local;

/// <summary>
/// What a sub-region holds, measured from its local map: what a hover box on
/// the sub-region map describes.
/// </summary>
/// <param name="Position">The sub-region surveyed.</param>
/// <param name="BiomeShares">The share of its ground in each biome, from 0 to 1, largest first.</param>
/// <param name="TerrainShares">The share of its tiles of each terrain, from 0 to 1, largest first.</param>
/// <param name="AverageTemperatureCelsius">Its average yearly temperature.</param>
/// <param name="AverageElevationMeters">Its average height above sea level; negative under the sea.</param>
public sealed record SubRegionSurvey(
    SubRegionPosition Position,
    IReadOnlyList<KeyValuePair<Biome, double>> BiomeShares,
    IReadOnlyList<KeyValuePair<Terrain, double>> TerrainShares,
    double AverageTemperatureCelsius,
    double AverageElevationMeters)
{
    /// <summary>The biome that covers most of the sub-region.</summary>
    public Biome MainBiome => BiomeShares[0].Key;
}
