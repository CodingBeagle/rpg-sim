using RpgSim.World;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.WorldGeneration.Local;

/// <summary>What one tile of the world is, as <see cref="TerrainField"/> computes it.</summary>
/// <param name="ElevationMeters">Height above sea level; negative under the sea.</param>
/// <param name="TemperatureCelsius">Average yearly temperature.</param>
/// <param name="RainfallMillimeters">Yearly rainfall.</param>
/// <param name="Biome">The tile's biome, classified the same way as a region's.</param>
/// <param name="Terrain">What the tile's ground is.</param>
public readonly record struct TileGround(
    double ElevationMeters,
    double TemperatureCelsius,
    double RainfallMillimeters,
    Biome Biome,
    Terrain Terrain);
