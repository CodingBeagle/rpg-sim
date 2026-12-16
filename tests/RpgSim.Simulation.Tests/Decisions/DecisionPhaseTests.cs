using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Decisions;

public sealed class DecisionPhaseTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");
    private static readonly SiteId _homeId = new(0);

    [Fact]
    public void An_adult_with_a_home_stays_home_for_the_reasons_its_personality_gives()
    {
        var world = NewWorld();
        var figure = AddFigure(world, ageYears: 30, loyalty: 90);

        DecisionPhase.Run(world, new SeededRandom(1));

        var decision = Assert.IsType<StayedHome>(Assert.Single(figure.Decisions.Entries).Decision);
        Assert.Equal(_homeId, decision.Home);
        Assert.Equal("protect home (loyalty 90)", decision.Reasons[0]);
        Assert.InRange(decision.Score, 0.9 + (GoalWeights.CalmSurvival * StayHomeAction.ServesSurvival), 1.1 + DecisionPhase.Nudge);
    }

    [Fact]
    public void Children_do_not_decide_yet()
    {
        var world = NewWorld();
        var child = AddFigure(world, ageYears: 5, loyalty: 50);

        DecisionPhase.Run(world, new SeededRandom(1));

        Assert.Empty(child.Decisions.Entries);
    }

    [Fact]
    public void A_year_at_home_is_a_single_entry_spanning_the_year()
    {
        var world = NewWorld();
        var figure = AddFigure(world, ageYears: 30, loyalty: 60);

        for (int month = 0; month < GameDate.MonthsPerYear; month++)
        {
            world.Date = GameDate.FromMonths(month);
            DecisionPhase.Run(world, new SeededRandom(1));
        }

        var entry = Assert.Single(figure.Decisions.Entries);
        Assert.Equal(GameDate.Start, entry.From);
        Assert.Equal(GameDate.FromMonths(GameDate.MonthsPerYear - 1), entry.Until);
    }

    private static WorldState NewWorld()
    {
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(_homeId, "Ashford", _humans, new RegionPosition(2, 2), 100, GameDate.Start));
        return world;
    }

    // A figure living in Ashford with every trait at 50 except loyalty.
    private static Figure AddFigure(WorldState world, int ageYears, int loyalty)
    {
        int[] traits = [50, 50, 50, 50, 50, loyalty];
        var born = GameDate.FromMonths(world.Date.MonthsSinceStart - (ageYears * GameDate.MonthsPerYear));
        var figure = new Figure(
            world.NextFigureId, "Ann", _homeId, "Ashford", _humans, born, 1000 * GameDate.MonthsPerYear, new Personality(traits), Sex.Female)
        {
            Home = _homeId,
            Position = world.SettlementById(_homeId).Position,
        };
        world.AddFigure(figure);
        world.SettlementById(_homeId).AddResident(figure.Id);
        return figure;
    }
}
