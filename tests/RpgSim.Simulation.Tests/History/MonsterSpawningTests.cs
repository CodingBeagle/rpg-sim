using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.History;

public sealed class MonsterSpawningTests
{
    private static readonly EntityKind _dragon = KindLoader.LoadBundled().Get("dragon");

    [Fact]
    public void A_monster_appears_grown_in_its_habitat_and_makes_an_empty_lair_there()
    {
        var world = WorldWithMountains(new RegionPosition(5, 2));

        var dragon = MonsterSpawning.Appear(world, _dragon, new SeededRandom(1));

        Assert.NotNull(dragon);
        Assert.True(dragon.IsAdult(world.Date));
        Assert.Equal(new RegionPosition(5, 2), dragon.Position);
        var lair = Assert.Single(world.Lairs);
        Assert.Equal(lair.Id, dragon.Home);
        Assert.Equal(dragon.Id, lair.Owner);
        Assert.Equal(new RegionPosition(5, 2), lair.Position);
        Assert.Equal(0.0, lair.Hoard);

        var appeared = Assert.IsType<MonsterAppeared>(world.Events.All[0]);
        var made = Assert.IsType<LairMade>(world.Events.All[1]);
        Assert.Equal([appeared.Id], made.Causes);
        Assert.Null(made.Former);
    }

    [Fact]
    public void No_monster_appears_where_it_would_be_too_close_to_a_lived_in_lair()
    {
        var world = WorldWithMountains(new RegionPosition(1, 1), new RegionPosition(3, 1));

        Assert.NotNull(MonsterSpawning.Appear(world, _dragon, new SeededRandom(1)));
        Assert.Null(MonsterSpawning.Appear(world, _dragon, new SeededRandom(2)));
    }

    [Fact]
    public void A_monster_that_moves_takes_its_hoard_and_leaves_its_old_lair_empty()
    {
        var world = WorldWithMountains(new RegionPosition(1, 1), new RegionPosition(30, 1));
        var dragon = MonsterSpawning.Appear(world, _dragon, new SeededRandom(1))!;
        var oldLair = world.LairById(dragon.Home!.Value);
        oldLair.Hoard = 500.0;
        var newPosition = oldLair.Position == new RegionPosition(1, 1) ? new RegionPosition(30, 1) : new RegionPosition(1, 1);

        var made = MonsterSpawning.MakeLair(world, dragon, newPosition, []);

        var newLair = world.LairById(made.Lair);
        Assert.Equal(oldLair.Id, made.Former);
        Assert.Equal(made.Id, oldLair.LeftBy);
        Assert.Equal(0.0, oldLair.Hoard);
        Assert.Equal(500.0, newLair.Hoard);
        Assert.Equal(newLair.Id, dragon.Home);
    }

    [Fact]
    public void A_new_monster_can_only_appear_when_its_kinds_chance_comes_round()
    {
        // A kind whose member is sure to appear every year, on a map with room for three lairs.
        var certain = new EntityKind(
            "test-dragon", "Test dragon", "Test dragons", KindCategory.Monster, _dragon.LifespanYears, _dragon.AdultAgeYears,
            _dragon.Strength, [.. Enum.GetValues<Trait>().Select(_dragon.RangeOf)], _dragon.Goals, _dragon.Habitats,
            figureNames: _dragon.FigureNames, actions: _dragon.Actions, travel: _dragon.Travel, spawning: new KindSpawning(1, 1.0));
        var world = WorldWithMountains(new RegionPosition(0, 1), new RegionPosition(20, 1), new RegionPosition(40, 1));
        var kinds = new KindCatalog([certain]);

        for (int month = 0; month <= 24; month++)
        {
            world.Date = GameDate.FromMonths(month);
            MonsterSpawning.Run(world, kinds, new SeededRandom(1));
        }

        Assert.Equal([GameDate.FromMonths(12), GameDate.FromMonths(24)], world.Events.All.OfType<MonsterAppeared>().Select(e => e.Date));
    }

    [Fact]
    public void The_peoples_appear_when_the_Age_of_Legends_ends()
    {
        var settings = new HistorySettings(Years: 3, AgeOfLegendsYears: 2);
        var simulation = HistorySimulation.Begin(1, WorldGenSettings.Prototype, settings, KindLoader.LoadBundled());
        var world = simulation.World;

        Assert.Equal([HistorySimulation.AgeOfLegends], world.Ages.Select(a => a.Name));
        Assert.Single(world.Figures, f => f.Kind.Id == "dragon");
        Assert.Empty(world.Settlements);

        while (world.Date.MonthsSinceStart <= 2 * GameDate.MonthsPerYear)
        {
            simulation.AdvanceMonth();
        }

        Assert.Equal([HistorySimulation.AgeOfLegends, HistorySimulation.AgeOfPeoples], world.Ages.Select(a => a.Name));
        Assert.Equal(3, world.Ages[1].Began.Year);
        Assert.NotEmpty(world.Settlements);
        Assert.All(world.Settlements, s => Assert.Equal(world.Ages[1].Began, s.Founded));
    }

    // A flat land map where only the given regions are mountains (dragon habitat).
    private static WorldState WorldWithMountains(params RegionPosition[] mountains)
    {
        var map = new RegionMap(48, 8);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                map[x, y] = new Region(100.0, 15.0, 800.0, Biome.Grassland);
            }
        }

        foreach (var mountain in mountains)
        {
            map[mountain.X, mountain.Y] = new Region(2000.0, 0.0, 800.0, Biome.Mountain);
        }

        return new WorldState(map);
    }
}
