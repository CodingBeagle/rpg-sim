using RpgSim.Simulation.Conflict;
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

    private static Figure Add(WorldState world, int aggression = 50, int loyalty = 50, int courage = 50)
    {
        var figure = new Figure(
            world.NextFigureId, $"Figure{world.Figures.Count}", null, null, _humans, new GameDate(-360), 1000 * GameDate.MonthsPerYear,
            new Personality([aggression, 50, courage, 50, 50, loyalty]), Sex.Female);
        world.AddFigure(figure);
        return figure;
    }
}
