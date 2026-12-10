using RpgSim.World.Regions;

namespace RpgSim.Simulation.History;

/// <summary>
/// How well land feeds the people who work it. A settlement's food, and so
/// its size, depends on the biome it was founded in.
/// </summary>
public static class RegionFood
{
    /// <summary>
    /// How many people a region can feed at most: settlements level off well
    /// below this, where each worker's harvest just covers what they eat.
    /// Scaled by <see cref="Yield"/>.
    /// </summary>
    public const double BaseCapacity = 400.0;

    /// <summary>
    /// How fertile a biome is, where 1 means one worker roughly feeds one
    /// person. Below about 0.78 a settlement cannot feed itself at all.
    /// </summary>
    public static double Yield(Biome biome) => biome switch
    {
        Biome.Grassland => 1.3,
        Biome.Forest => 1.1,
        Biome.Savanna => 1.1,
        Biome.Jungle => 1.0,
        Biome.Taiga => 0.95,
        Biome.Tundra => 0.8,
        Biome.Mountain => 0.8,
        Biome.Desert => 0.5,
        Biome.Glacier => 0.1,
        Biome.Ocean => 0.0,
        _ => throw new ArgumentOutOfRangeException(nameof(biome), biome, "No food yield for this biome."),
    };

    /// <summary>The most people a region of this biome could ever feed.</summary>
    public static double Capacity(Biome biome) => BaseCapacity * Yield(biome);

    /// <summary>
    /// Food one person produces in a month, in person-months. Each extra
    /// person adds a little less, because the best land is used first; this
    /// is what makes a settlement level off instead of growing forever.
    /// </summary>
    public static double HarvestPerPerson(Biome biome, int population)
    {
        double capacity = Capacity(biome);
        if (capacity <= 0.0)
        {
            return 0.0;
        }

        double crowding = population / capacity;
        return Math.Max(0.0, Yield(biome) * (1.4 - (0.8 * crowding)));
    }

    /// <summary>
    /// The population at which a settlement's harvest exactly feeds it, or 0
    /// if the biome cannot feed a settlement at all.
    /// </summary>
    public static int StablePopulation(Biome biome)
    {
        double yield = Yield(biome);
        if (yield <= 0.0)
        {
            return 0;
        }

        // Solve yield * (1.4 - 0.8 * population / capacity) = 1 for population.
        double crowding = (1.4 - (1.0 / yield)) / 0.8;
        return Math.Max(0, (int)(crowding * Capacity(biome)));
    }
}
