using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.History;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.History;

/// <summary>
/// Runs the world's history through its ages: in the Age of Legends only
/// legendary monsters such as dragons live; when it ends the peoples appear
/// and found their first settlements, and the Age of Peoples begins. The
/// world advances one month at a time through a fixed order of phases. The full
/// plan is in docs/design/history-simulation.md, and a walkthrough of the
/// built phases in docs/design/history-by-example.md; phases are added step
/// by step.
/// </summary>
public sealed class HistorySimulation
{
    /// <summary>The name of the age before any people lived.</summary>
    public const string AgeOfLegends = "Age of Legends";

    /// <summary>The name of the age that begins when the peoples appear.</summary>
    public const string AgeOfPeoples = "Age of Peoples";

    private readonly SeededRandom _random;
    private readonly HistorySettings _settings;
    private readonly KindCatalog _kinds;

    // The first event the knowledge phase has not yet had witnessed.
    private EventId _firstUnwitnessed;

    private HistorySimulation(WorldState world, SeededRandom random, HistorySettings settings, KindCatalog kinds)
    {
        World = world;
        _random = random;
        _settings = settings;
        _kinds = kinds;
    }

    /// <summary>The world being simulated.</summary>
    public WorldState World { get; }

    /// <summary>
    /// Generates the physical world for <paramref name="seed"/>, begins the
    /// first age and lets the first monsters appear (and, with no Age of
    /// Legends, the peoples found their first settlements), ready for
    /// <see cref="AdvanceMonth"/>.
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

        var simulation = new HistorySimulation(world, random, historySettings, kinds);
        if (historySettings.AgeOfLegendsYears > 0)
        {
            BeginAge(world, AgeOfLegends);
        }

        MonsterSpawning.AppearAtStart(world, kinds, historySettings.InitialMonstersPerKind, random.Fork("first-monsters"));
        if (historySettings.AgeOfLegendsYears <= 0)
        {
            simulation.PeoplesAppear();
        }

        return simulation;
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
        if (_settings.AgeOfLegendsYears > 0 && World.Date.MonthsSinceStart == _settings.AgeOfLegendsYears * GameDate.MonthsPerYear)
        {
            PeoplesAppear();
        }

        MonsterSpawning.Run(World, _kinds, _random.Fork("monsters"));
        SettlementPhase.Run(World, _random.Fork("settlements"));
        FigurePhase.Run(World, _random.Fork("figures"));
        DecisionPhase.Run(World, _random.Fork("decisions"));
        KnowledgePhase.Run(World, _firstUnwitnessed, _random.Fork("knowledge"));
        _firstUnwitnessed = World.Events.NextId;
        World.Date = World.Date.NextMonth();
    }

    // The Age of Peoples begins, and every people founds its first settlements.
    private void PeoplesAppear()
    {
        BeginAge(World, AgeOfPeoples);
        FoundFirstSettlements(World, _settings, _kinds, _random.Fork("first-settlements"));
    }

    private static void BeginAge(WorldState world, string name)
    {
        var began = world.Events.Add(new AgeBegan(world.Events.NextId, world.Date, [], name));
        world.BeginAge(new WorldAge(name, world.Date, began.Id));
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
