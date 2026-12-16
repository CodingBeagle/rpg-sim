using RpgSim.Simulation.Conflict;
using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.Kinds;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.Conflict;

public sealed class GrudgesTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");
    private static readonly EventId _cause = new(0);

    [Fact]
    public void The_family_and_friends_of_a_killed_figure_hold_grudges_against_the_killer()
    {
        var world = new WorldState(new RegionMap(4, 4));
        var killer = Add(world);
        var killed = Add(world);
        var partner = Add(world);
        var mother = Add(world);
        var son = Add(world);
        var friend = Add(world, aggression: 100, loyalty: 100, courage: 100);
        Figure.Link(killed, RelationshipType.Partner, partner, RelationshipType.Partner);
        Figure.Link(killed, RelationshipType.Parent, mother, RelationshipType.Child);
        Figure.Link(son, RelationshipType.Parent, killed, RelationshipType.Child);
        Figure.Link(killed, RelationshipType.Friend, friend, RelationshipType.Friend);
        killed.Died = world.Date;

        Grudges.Killed(world, killed, killer.Id, _cause);

        Assert.Equal(new Grudge(killer.Id, Harm.PartnerKilled, _cause, 100), Assert.Single(partner.Grudges));
        Assert.Equal(new Grudge(killer.Id, Harm.ChildKilled, _cause, 100), Assert.Single(mother.Grudges));
        Assert.Equal(new Grudge(killer.Id, Harm.ParentKilled, _cause, 80), Assert.Single(son.Grudges));

        // A fierce, loyal, brave friend feels it twice as strongly as an average one would (60).
        Assert.Equal(new Grudge(killer.Id, Harm.FriendKilled, _cause, 100), Assert.Single(friend.Grudges));
        Assert.Empty(killer.Grudges);
    }

    [Fact]
    public void A_mild_figure_feels_a_harm_less_and_no_grudge_is_held_against_the_dead()
    {
        var world = new WorldState(new RegionMap(4, 4));
        var offender = Add(world);
        var mild = Add(world, aggression: 10, loyalty: 20, courage: 30);

        Grudges.Harmed(world, mild.Id, offender.Id, _cause, Harm.HomeDestroyed);
        offender.Died = world.Date;
        Grudges.Harmed(world, mild.Id, offender.Id, _cause, Harm.PartnerKilled);

        Assert.Equal(new Grudge(offender.Id, Harm.HomeDestroyed, _cause, 16), Assert.Single(mild.Grudges));
    }

    [Fact]
    public void A_figure_wants_revenge_as_much_as_its_strongest_grudge_against_the_living()
    {
        var world = new WorldState(new RegionMap(4, 4));
        var holder = Add(world);
        var dead = Add(world);
        var living = Add(world);
        Assert.Equal(0.0, Revenge(world, holder).Weight);

        holder.AddGrudge(new Grudge(dead.Id, Harm.PartnerKilled, _cause, 90));
        holder.AddGrudge(new Grudge(living.Id, Harm.FriendKilled, _cause, 40));
        dead.Died = world.Date;

        var revenge = Revenge(world, holder);
        Assert.Equal(0.4, revenge.Weight, 9);
        Assert.Equal("grudge against Figure2, 40", revenge.Because);
    }

    private static GoalWeight Revenge(WorldState world, Figure figure) =>
        GoalWeights.For(world, figure).Single(g => g.Goal == Goal.TakeRevenge);

    private static Figure Add(WorldState world, int aggression = 50, int loyalty = 50, int courage = 50)
    {
        var figure = new Figure(
            world.NextFigureId, $"Figure{world.Figures.Count}", null, null, _humans, GameDate.FromMonths(-360), 1000 * GameDate.MonthsPerYear,
            new Personality([aggression, 50, courage, 50, 50, loyalty]), Sex.Female);
        world.AddFigure(figure);
        return figure;
    }
}
