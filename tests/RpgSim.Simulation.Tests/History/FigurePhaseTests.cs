using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.History;

public sealed class FigurePhaseTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");
    private static readonly SiteId _ashfordId = new(0);
    private static readonly SiteId _elmbyId = new(1);

    [Fact]
    public void A_new_settlement_gets_a_first_leader_who_rises_from_its_people()
    {
        var world = NewWorld();

        FigurePhase.Run(world, new SeededRandom(1));

        var ashford = world.SettlementById(_ashfordId);
        var leader = Assert.Single(world.Events.All.OfType<BecameLeader>(), e => e.Settlement == _ashfordId);
        Assert.Equal(ashford.LeaderId, leader.Figure);
        Assert.Equal(Succession.First, leader.How);
        Assert.Contains(new EventId(0), leader.Causes);
        Assert.Contains(world.Events.All.OfType<FigureEmerged>(), e => e.Figure == leader.Figure && leader.Causes.Contains(e.Id));
        Assert.True(world.FigureById(leader.Figure).IsAdult(world.Date));
    }

    [Fact]
    public void A_dead_leader_is_succeeded_by_the_eldest_adult_child()
    {
        var world = NewWorld();
        var (leader, partner) = Couple(world);
        var younger = AddFigure(world, Sex.Male, ageYears: 18);
        var elder = AddFigure(world, Sex.Female, ageYears: 20);
        var baby = AddFigure(world, Sex.Male, ageYears: 1);
        foreach (var child in new[] { younger, elder, baby })
        {
            Figure.Link(child, RelationshipType.Parent, leader, RelationshipType.Child);
            Figure.Link(child, RelationshipType.Parent, partner, RelationshipType.Child);
        }

        var succession = KillLeaderAndRun(world, leader);

        Assert.Equal(elder.Id, succession.Figure);
        Assert.Equal(Succession.Child, succession.How);
    }

    [Fact]
    public void A_childless_leader_is_succeeded_by_the_surviving_partner()
    {
        var world = NewWorld();
        var (leader, partner) = Couple(world);
        AddFigure(world, Sex.Male, ageYears: 30, ambition: 100);

        var succession = KillLeaderAndRun(world, leader);

        Assert.Equal(partner.Id, succession.Figure);
        Assert.Equal(Succession.Partner, succession.How);
    }

    [Fact]
    public void Without_family_the_most_ambitious_and_loyal_figure_is_chosen()
    {
        var world = NewWorld();
        var leader = AddFigure(world, Sex.Male, ageYears: 60);
        AddFigure(world, Sex.Female, ageYears: 30, ambition: 40);
        var keen = AddFigure(world, Sex.Male, ageYears: 30, ambition: 90);

        var succession = KillLeaderAndRun(world, leader);

        Assert.Equal(keen.Id, succession.Figure);
        Assert.Equal(Succession.Chosen, succession.How);
        Assert.Equal(leader.Id, succession.Predecessor);
        Assert.IsType<FigureDied>(world.Events[succession.Causes[0]]);
    }

    [Fact]
    public void Figures_of_an_abandoned_settlement_move_to_its_trade_partner()
    {
        var world = NewWorld();
        var figure = AddFigure(world, Sex.Female, ageYears: 30);
        var ashford = world.SettlementById(_ashfordId);
        var abandoned = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], _ashfordId));
        ashford.Abandon(abandoned.Id);

        FigurePhase.Run(world, new SeededRandom(1));

        Assert.Equal(_elmbyId, figure.Home);
        Assert.Empty(ashford.Residents);
        Assert.Contains(figure.Id, world.SettlementById(_elmbyId).Residents);
        var moved = Assert.Single(world.Events.All.OfType<FigureMoved>());
        Assert.Equal([abandoned.Id], moved.Causes);
    }

    [Fact]
    public void Only_partners_of_opposite_sex_have_children_and_not_everyone_pairs_up()
    {
        // Thirty years of social life in a settlement that starts with two
        // women and two men, all young and very sociable.
        var world = NewWorld();
        var women = new[] { AddFigure(world, Sex.Female, 18, sociability: 90), AddFigure(world, Sex.Female, 18, sociability: 90) };
        var men = new[] { AddFigure(world, Sex.Male, 18, sociability: 90), AddFigure(world, Sex.Male, 18, sociability: 90) };

        for (int year = 0; year < 30; year++)
        {
            world.Date = GameDate.FromMonths(year * GameDate.MonthsPerYear);
            FigurePhase.Run(world, new SeededRandom(7));
            if (year == 0)
            {
                Assert.False(women.Concat(men).All(f => f.Related(RelationshipType.Partner).Any()), "Everyone paired up in the first year");
            }
        }

        Assert.All(world.Events.All.OfType<PartnersJoined>(), e =>
            Assert.NotEqual(world.FigureById(e.First).Sex, world.FigureById(e.Second).Sex));
        Assert.All(world.Events.All.OfType<FigureBorn>(), e =>
        {
            var mother = world.FigureById(e.Mother);
            Assert.Equal(Sex.Female, mother.Sex);
            Assert.Equal(Sex.Male, world.FigureById(e.Father).Sex);
            Assert.Contains(e.Father, mother.Related(RelationshipType.Partner));
        });
        Assert.NotEmpty(world.Events.All.OfType<FigureBorn>());
    }

    [Fact]
    public void Children_take_after_their_parents_within_the_range_of_their_kind()
    {
        var world = NewWorld();
        var mother = AddFigure(world, Sex.Female, ageYears: 25, ambition: 90);
        var father = AddFigure(world, Sex.Male, ageYears: 25, ambition: 70);

        for (ulong seed = 0; seed < 50; seed++)
        {
            var child = FigureCreation.InheritPersonality(_humans, mother, father, new SeededRandom(seed));

            Assert.InRange(child[Trait.Ambition], 80 - FigureCreation.InheritedTraitVariation, _humans.RangeOf(Trait.Ambition).Max);
        }
    }

    // Ashford (just founded, no leader yet) trades with Elmby.
    private static WorldState NewWorld()
    {
        var world = new WorldState(new RegionMap(8, 8));
        foreach (var (id, name) in new[] { (_ashfordId, "Ashford"), (_elmbyId, "Elmby") })
        {
            var settlement = new Settlement(id, name, _humans, new RegionPosition(id.Value * 3, 2), 100, GameDate.Start);
            world.AddSettlement(settlement);
            var founded = world.Events.Add(new SettlementFounded(world.Events.NextId, GameDate.Start, [], id, null, 100));
            settlement.OpenLeadership(founded.Id);
        }

        world.SettlementById(_ashfordId).AddTradePartner(_elmbyId);
        world.SettlementById(_elmbyId).AddTradePartner(_ashfordId);
        world.Date = GameDate.FromMonths(5);
        return world;
    }

    private static (Figure Leader, Figure Partner) Couple(WorldState world)
    {
        var leader = AddFigure(world, Sex.Male, ageYears: 60);
        var partner = AddFigure(world, Sex.Female, ageYears: 55);
        Figure.Link(leader, RelationshipType.Partner, partner, RelationshipType.Partner);
        return (leader, partner);
    }

    // Makes the first figure added the leader, lets it die of old age and returns the succession.
    private static BecameLeader KillLeaderAndRun(WorldState world, Figure leader)
    {
        var ashford = world.SettlementById(_ashfordId);
        ashford.SetLeader(leader.Id);
        world.Date = GameDate.FromMonths(leader.Born.MonthsSinceStart + leader.LifespanMonths);

        FigurePhase.Run(world, new SeededRandom(1));

        Assert.False(leader.IsAlive);
        return Assert.Single(world.Events.All.OfType<BecameLeader>(), e => e.Settlement == _ashfordId);
    }

    // A figure living in Ashford with every trait at 50 except those given.
    // Everyone but the first figure lives long, so only the leader dies in the tests.
    private static Figure AddFigure(WorldState world, Sex sex, int ageYears, int ambition = 50, int sociability = 50)
    {
        int[] traits = [50, 50, 50, ambition, sociability, 50];
        int lifespanMonths = world.Figures.Count == 0 ? (ageYears + 1) * GameDate.MonthsPerYear : 1000 * GameDate.MonthsPerYear;
        var born = GameDate.FromMonths(world.Date.MonthsSinceStart - (ageYears * GameDate.MonthsPerYear));
        var figure = new Figure(world.NextFigureId, $"Figure{world.Figures.Count}", _ashfordId, "Ashford", _humans, born, lifespanMonths, new Personality(traits), sex)
        {
            Home = _ashfordId,
            Position = world.SettlementById(_ashfordId).Position,
        };
        world.AddFigure(figure);
        world.SettlementById(_ashfordId).AddResident(figure.Id);
        return figure;
    }
}
