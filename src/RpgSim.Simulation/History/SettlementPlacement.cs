using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.History;

/// <summary>Chooses where settlements are founded: the first ones in year 1, and new ones founded by settlers later.</summary>
public static class SettlementPlacement
{
    /// <summary>The first settlements of different peoples start at least this many steps apart.</summary>
    public const int InitialSpacing = 10;

    /// <summary>No settlement is founded closer than this to another.</summary>
    public const int MinimumSpacing = 3;

    /// <summary>Settlers travel at most this many steps from home.</summary>
    public const int MaximumSettlerDistance = 8;

    /// <summary>
    /// Picks up to <paramref name="count"/> regions for a people's first
    /// settlements: the most fertile regions of its habitats, spread apart.
    /// </summary>
    public static List<RegionPosition> InitialSites(
        WorldState world, EntityKind people, int count, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(random);

        var candidates = HabitableRegions(world.Map, people)
            .Select(position => (Position: position, Score: FertilityScore(world.Map, position, random)))
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Position.Y)
            .ThenBy(candidate => candidate.Position.X)
            .ToList();

        var chosen = new List<RegionPosition>();
        foreach (var (position, _) in candidates)
        {
            if (chosen.Count == count)
            {
                break;
            }

            // A lair's region is taken, but nobody knows to keep away from it.
            bool farFromOthers = world.SiteAt(position) is null
                && world.Settlements.All(s => s.Position.StepsTo(position) >= InitialSpacing)
                && chosen.All(other => other.StepsTo(position) >= InitialSpacing);
            if (farFromOthers)
            {
                chosen.Add(position);
            }
        }

        return chosen;
    }

    /// <summary>
    /// The best region near <paramref name="home"/> for settlers of
    /// <paramref name="people"/> to found a new settlement, or none if every
    /// suitable region nearby is taken. The site of an abandoned settlement
    /// is taken too, though the land around it is free again.
    /// </summary>
    public static RegionPosition? SettlerDestination(
        WorldState world, EntityKind people, RegionPosition home, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(random);

        RegionPosition? best = null;
        double bestScore = double.MinValue;

        // Scanned in row order, so ties always resolve the same way.
        foreach (var position in HabitableRegions(world.Map, people))
        {
            int distance = home.StepsTo(position);
            if (distance > MaximumSettlerDistance || !IsFree(world, position))
            {
                continue;
            }

            // Settlers prefer fertile land and a shorter journey.
            double score = FertilityScore(world.Map, position, random) - (0.05 * distance);
            if (score > bestScore)
            {
                best = position;
                bestScore = score;
            }
        }

        return best;
    }

    // Regions of the people's habitat biomes that can feed a settlement.
    private static IEnumerable<RegionPosition> HabitableRegions(RegionMap map, EntityKind people)
    {
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                var biome = map[x, y].Biome;
                if (people.Habitats.Contains(biome) && RegionFood.StablePopulation(biome) > 0)
                {
                    yield return new RegionPosition(x, y);
                }
            }
        }
    }

    // Fertility with a little randomness, so the most fertile biome does
    // not always win and settlement patterns vary between seeds.
    private static double FertilityScore(RegionMap map, RegionPosition position, SeededRandom random) =>
        RegionFood.Yield(map[position.X, position.Y].Biome) + (random.NextDouble() * 0.2);

    // Far enough from every standing settlement. Abandoned ones do not keep
    // settlers away, but their own region stays theirs: a region holds at
    // most one site, abandoned or not. Lairs only take their own region.
    private static bool IsFree(WorldState world, RegionPosition position) =>
        world.SiteAt(position) is null
        && world.Settlements.All(s => s.IsAbandoned || s.Position.StepsTo(position) >= MinimumSpacing);
}
