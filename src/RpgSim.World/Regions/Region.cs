namespace RpgSim.World.Regions;

/// <summary>
/// One cell of the coarse world map, standing for a few square kilometres.
/// History is simulated region by region; a detailed tile map for a region is
/// only generated when it is needed.
/// </summary>
/// <param name="ElevationMeters">Height above sea level; negative under the sea.</param>
/// <param name="TemperatureCelsius">Average yearly temperature.</param>
/// <param name="RainfallMillimeters">Yearly rainfall.</param>
/// <param name="Biome">The kind of land, derived from the three values above.</param>
public readonly record struct Region(
    double ElevationMeters,
    double TemperatureCelsius,
    double RainfallMillimeters,
    Biome Biome)
{
    /// <summary>Whether the region is above sea level.</summary>
    public bool IsLand => ElevationMeters >= 0.0;
}
