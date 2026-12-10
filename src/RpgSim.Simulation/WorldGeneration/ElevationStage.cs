using RpgSim.Simulation.Noise;
using RpgSim.Simulation.Randomness;

namespace RpgSim.Simulation.WorldGeneration;

/// <summary>
/// First world generation stage: the shape of the land. Produces an elevation
/// in metres for every region, with sea all around the map's edges so the
/// world is one or more continents in an ocean.
/// </summary>
public static class ElevationStage
{
    // How many regions one unit of noise spans, as a share of the map width.
    // Larger means bigger, smoother continents.
    private const double FeatureSizeShareOfWidth = 1.0 / 3.0;

    private const int NoiseOctaves = 5;

    // Distance from the centre (0 = centre, 1 = edge) where land starts to
    // sink, so that the map's border is always sea.
    private const double EdgeFalloffStart = 0.55;

    /// <summary>Returns the elevation of every region, in metres above sea level, indexed [x, y].</summary>
    public static double[,] Generate(SeededRandom random, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(settings);

        double[,] shape = RawShape(random, settings);
        double seaLevel = SeaLevelFor(shape, settings.LandFraction);
        return ToMeters(shape, seaLevel, settings);
    }

    private static double[,] RawShape(SeededRandom random, WorldGenSettings settings)
    {
        var noise = new ValueNoise(random.Fork("elevation").NextUInt64());
        double featureSize = settings.Width * FeatureSizeShareOfWidth;
        double[,] shape = new double[settings.Width, settings.Height];

        for (int y = 0; y < settings.Height; y++)
        {
            for (int x = 0; x < settings.Width; x++)
            {
                double height = noise.Fractal(x / featureSize, y / featureSize, NoiseOctaves);
                shape[x, y] = height - EdgePenalty(x, y, settings);
            }
        }

        return shape;
    }

    // Grows from 0 inside the falloff ring to 1 at the border. Noise never
    // exceeds 1, so border regions always end up below sea level.
    private static double EdgePenalty(int x, int y, WorldGenSettings settings)
    {
        double fromCentreX = Math.Abs((2.0 * x / (settings.Width - 1)) - 1.0);
        double fromCentreY = Math.Abs((2.0 * y / (settings.Height - 1)) - 1.0);
        double fromCentre = Math.Max(fromCentreX, fromCentreY);

        double ring = Math.Clamp((fromCentre - EdgeFalloffStart) / (1.0 - EdgeFalloffStart), 0.0, 1.0);
        return ring * ring;
    }

    // The value below which (1 - landFraction) of the regions lie.
    private static double SeaLevelFor(double[,] shape, double landFraction)
    {
        double[] sorted = [.. shape.Cast<double>()];
        Array.Sort(sorted);

        int firstLandIndex = (int)Math.Round(sorted.Length * (1.0 - landFraction));
        firstLandIndex = Math.Clamp(firstLandIndex, 1, sorted.Length - 1);
        return sorted[firstLandIndex];
    }

    private static double[,] ToMeters(double[,] shape, double seaLevel, WorldGenSettings settings)
    {
        double lowest = shape.Cast<double>().Min();
        double highest = shape.Cast<double>().Max();
        double[,] meters = new double[settings.Width, settings.Height];

        for (int y = 0; y < settings.Height; y++)
        {
            for (int x = 0; x < settings.Width; x++)
            {
                double value = shape[x, y];
                if (value >= seaLevel)
                {
                    // Squaring keeps most land low and leaves only the
                    // highest ground as mountains, as on real continents.
                    double landHeight = (value - seaLevel) / (highest - seaLevel);
                    meters[x, y] = landHeight * landHeight * settings.HighestPeakMeters;
                }
                else
                {
                    meters[x, y] = (value - seaLevel) / (seaLevel - lowest) * settings.DeepestSeaMeters;
                }
            }
        }

        return meters;
    }
}
