using RpgSim.Simulation.Noise;
using RpgSim.Simulation.Randomness;

namespace RpgSim.Simulation.WorldGeneration;

/// <summary>
/// Second world generation stage: temperature and rainfall for every region,
/// from latitude, elevation and distance to the sea.
/// </summary>
/// <remarks>
/// The map runs from a cold north to a warm south. This is deliberately
/// simple for the prototype: no winds, rain shadows or seasons yet.
/// </remarks>
public static class ClimateStage
{
    /// <summary>How much colder the air gets per metre of height (6.5 °C per km, as on Earth).</summary>
    public const double LapseRateCelsiusPerMeter = 0.0065;

    /// <summary>Rainfall in the wettest possible region, in millimetres per year.</summary>
    public const double MaxRainfallMillimeters = 3000.0;

    // Regions this many steps or more from the sea get no extra coastal rain.
    private const int CoastalReachInRegions = 8;

    private const double RainfallContrast = 2.0;

    // Random variation added on top of the latitude and height trend.
    private const double TemperatureVariationCelsius = 6.0;

    private const double ClimateFeatureSizeInRegions = 12.0;

    /// <summary>The average yearly temperature of every region, in °C, indexed [x, y].</summary>
    public static double[,] Temperatures(double[,] elevations, SeededRandom random, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(elevations);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(settings);

        var noise = new ValueNoise(random.Fork("temperature").NextUInt64());
        double[,] temperatures = new double[settings.Width, settings.Height];

        for (int y = 0; y < settings.Height; y++)
        {
            for (int x = 0; x < settings.Width; x++)
            {
                double variation = (noise.Fractal(x / ClimateFeatureSizeInRegions, y / ClimateFeatureSizeInRegions, 3) - 0.5)
                    * TemperatureVariationCelsius;
                temperatures[x, y] = BaseTemperature(y, elevations[x, y], settings) + variation;
            }
        }

        return temperatures;
    }

    /// <summary>
    /// The temperature from latitude and height alone, before random variation:
    /// warmer toward the south, colder higher up. Sea counts as sea level.
    /// </summary>
    public static double BaseTemperature(int y, double elevationMeters, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        double southness = settings.Height == 1 ? 0.5 : (double)y / (settings.Height - 1);
        double seaLevelTemperature = settings.NorthTemperatureCelsius
            + ((settings.SouthTemperatureCelsius - settings.NorthTemperatureCelsius) * southness);
        return seaLevelTemperature - (Math.Max(elevationMeters, 0.0) * LapseRateCelsiusPerMeter);
    }

    /// <summary>
    /// The yearly rainfall of every region, in millimetres, indexed [x, y].
    /// Coasts are wetter than inland regions, and cold air carries less rain.
    /// </summary>
    public static double[,] Rainfall(
        double[,] elevations, double[,] temperatures, SeededRandom random, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(elevations);
        ArgumentNullException.ThrowIfNull(temperatures);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(settings);

        var noise = new ValueNoise(random.Fork("rainfall").NextUInt64());
        int[,] distanceToSea = DistanceToSea(elevations);
        double[,] rainfall = new double[settings.Width, settings.Height];

        for (int y = 0; y < settings.Height; y++)
        {
            for (int x = 0; x < settings.Width; x++)
            {
                double coastal = Math.Max(0.0, 1.0 - ((double)distanceToSea[x, y] / CoastalReachInRegions));
                // Layered noise bunches around 0.5; stretching it gives real
                // dry and wet zones instead of uniformly moderate rain.
                double pattern = noise.Fractal(x / ClimateFeatureSizeInRegions, y / ClimateFeatureSizeInRegions, 4);
                double stretched = Math.Clamp(((pattern - 0.5) * RainfallContrast) + 0.5, 0.0, 1.0);
                double wetness = (0.6 * stretched) + (0.4 * coastal);

                // Below about -10 °C the air holds little moisture; above 25 °C it holds all it can.
                double warmth = Math.Clamp((temperatures[x, y] + 10.0) / 35.0, 0.2, 1.0);

                rainfall[x, y] = MaxRainfallMillimeters * wetness * warmth;
            }
        }

        return rainfall;
    }

    /// <summary>
    /// Steps from each region to the nearest sea region, moving north, south,
    /// east or west. Sea regions are 0. A map with no sea gives every region
    /// <see cref="int.MaxValue"/>.
    /// </summary>
    public static int[,] DistanceToSea(double[,] elevations)
    {
        ArgumentNullException.ThrowIfNull(elevations);

        int width = elevations.GetLength(0);
        int height = elevations.GetLength(1);
        int[,] distance = new int[width, height];
        var frontier = new Queue<(int X, int Y)>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (elevations[x, y] < 0.0)
                {
                    distance[x, y] = 0;
                    frontier.Enqueue((x, y));
                }
                else
                {
                    distance[x, y] = int.MaxValue;
                }
            }
        }

        // Breadth-first search outward from every sea region at once.
        (int Dx, int Dy)[] steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        while (frontier.Count > 0)
        {
            var (x, y) = frontier.Dequeue();
            foreach (var (dx, dy) in steps)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx >= 0 && nx < width && ny >= 0 && ny < height && distance[nx, ny] == int.MaxValue)
                {
                    distance[nx, ny] = distance[x, y] + 1;
                    frontier.Enqueue((nx, ny));
                }
            }
        }

        return distance;
    }
}
