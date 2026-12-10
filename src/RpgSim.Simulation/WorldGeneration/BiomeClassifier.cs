using RpgSim.World.Regions;

namespace RpgSim.Simulation.WorldGeneration;

/// <summary>
/// Last world generation stage: decides each region's <see cref="Biome"/>
/// from its elevation, temperature and rainfall, in the spirit of a Whittaker
/// biome chart.
/// </summary>
public static class BiomeClassifier
{
    /// <summary>The biome for one region.</summary>
    /// <param name="elevationMeters">Height above sea level; negative is sea.</param>
    /// <param name="temperatureCelsius">Average yearly temperature.</param>
    /// <param name="rainfallMillimeters">Yearly rainfall.</param>
    /// <param name="mountainMeters">Land at or above this height is mountain.</param>
    public static Biome Classify(
        double elevationMeters, double temperatureCelsius, double rainfallMillimeters, double mountainMeters)
    {
        if (elevationMeters < 0.0)
        {
            return Biome.Ocean;
        }

        // Permanent ice wins over mountain: a frozen peak is a glacier.
        if (temperatureCelsius < -10.0)
        {
            return Biome.Glacier;
        }

        if (elevationMeters >= mountainMeters)
        {
            return Biome.Mountain;
        }

        if (temperatureCelsius < 0.0)
        {
            return Biome.Tundra;
        }

        if (temperatureCelsius < 6.0)
        {
            return rainfallMillimeters < 300.0 ? Biome.Tundra : Biome.Taiga;
        }

        if (temperatureCelsius < 20.0)
        {
            return rainfallMillimeters switch
            {
                < 250.0 => Biome.Desert,
                < 700.0 => Biome.Grassland,
                _ => Biome.Forest,
            };
        }

        return rainfallMillimeters switch
        {
            < 300.0 => Biome.Desert,
            < 1200.0 => Biome.Savanna,
            _ => Biome.Jungle,
        };
    }
}
