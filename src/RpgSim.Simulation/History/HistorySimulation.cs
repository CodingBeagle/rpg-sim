using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.History;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.History;

/// <summary>
/// Runs the world's history: places the first settlements, then advances
/// the world one month at a time through a fixed order of phases. The full
/// plan is in docs/design/history-simulation.md, and a walkthrough of the
/// built phases in docs/design/history-by-example.md; phases are added step
/// by step.
/// </summary>
public sealed class HistorySimulation
{
    private readonly SeededRandom _random;

    // The first event the knowledge phase has not yet had witnessed.
    private EventId _firstUnwitnessed;

    private HistorySimulation(WorldState world, SeededRandom random)
    {
        World = world;
        _random = random;
    }

    /// <summary>The world being simulated.</summary>
    public WorldState World { get; }

    /// <summary>
    /// Generates the physical world for <paramref name="seed"/> and founds
    /// the first settlements, ready for <see cref="AdvanceMonth"/>.
    /// </summary>
    public static HistorySimulation Begin(
        ulong seed, WorldGenSettings worldSettings, HistorySettings historySettings, KindCatalog kinds)
    {
        ArgumentNullException.ThrowIfNull(worldSettings);
        ArgumentNullException.ThrowIfNull(historySettings);
        ArgumentNullException.ThrowIfNull(kinds);

        var map = RegionMapGenerator.Generate(seed, worldSettings);
        var world = new WorldState(map);
        var random = new SeededRandom(seed).Fork("history");

        FoundFirstSettlements(world, historySettings, kinds, random.Fork("first-settlements"));
        return new HistorySimulation(world, random);
    }

    /// <summary>Generates a world and runs its whole history, as set in <paramref name="historySettings"/>.</summary>
    public static WorldState Run(
        ulong seed, WorldGenSettings worldSettings, HistorySettings historySettings, KindCatalog kinds)
    {
        ArgumentNullException.ThrowIfNull(historySettings);

        var simulation = Begin(seed, worldSettings, historySettings, kinds);
        for (int month = 0; month < historySettings.Years * GameDate.MonthsPerYear; month++)
        {
            simulation.AdvanceMonth();
        }

        return simulation.World;
    }

    /// <summary>
    /// Simulates the current month, then moves the calendar to the next one.
    /// Phases run in a fixed order; later steps add more of them.
    /// </summary>
    public void AdvanceMonth()
    {
        SettlementPhase.Run(World, _random.Fork("settlements"));
        FigurePhase.Run(World, _random.Fork("figures"));
        DecisionPhase.Run(World, _random.Fork("decisions"));
        KnowledgePhase.Run(World, _firstUnwitnessed);
        _firstUnwitnessed = World.Events.NextId;
        World.Date = World.Date.Next();
    }

    // Peoples are taken in id order, so the first people does not always
    // get the best land just because its file was read first.
    private static void FoundFirstSettlements(
        WorldState world, HistorySettings settings, KindCatalog kinds, SeededRandom random)
    {
        foreach (var people in kinds.All.Where(kind => kind.Category == KindCategory.People))
        {
            var peopleRandom = random.Fork(people.Id);
            var sites = SettlementPlacement.InitialSites(world, people, settings.InitialSettlementsPerPeople, peopleRandom);
            foreach (var position in sites)
            {
                int settlers = peopleRandom.NextInt(80, 161);
                SettlementFounding.Found(world, people, position, settlers, origin: null, peopleRandom);
            }
        }
    }
}
