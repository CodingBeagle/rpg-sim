namespace RpgSim.Simulation.WorldGeneration;

/// <summary>
/// The knobs for generating the physical world. The same settings and seed
/// always produce the same world.
/// </summary>
/// <param name="Width">Width of the region map, in regions.</param>
/// <param name="Height">Height of the region map, in regions.</param>
/// <param name="LandFraction">Share of regions above sea level, between 0 and 1.</param>
/// <param name="HighestPeakMeters">Elevation of the highest point on the map.</param>
/// <param name="DeepestSeaMeters">Depth of the deepest sea, as a positive number.</param>
/// <param name="MountainMeters">Land at or above this elevation is <see cref="World.Regions.Biome.Mountain"/>.</param>
/// <param name="NorthTemperatureCelsius">Sea-level temperature along the northern edge.</param>
/// <param name="SouthTemperatureCelsius">Sea-level temperature along the southern edge.</param>
public sealed record WorldGenSettings(
    int Width,
    int Height,
    double LandFraction = 0.4,
    double HighestPeakMeters = 5000.0,
    double DeepestSeaMeters = 4000.0,
    double MountainMeters = 2000.0,
    double NorthTemperatureCelsius = -12.0,
    double SouthTemperatureCelsius = 32.0)
{
    /// <summary>The settings agreed for the history prototype: a 64×64 region world.</summary>
    public static WorldGenSettings Prototype { get; } = new(64, 64);
}
