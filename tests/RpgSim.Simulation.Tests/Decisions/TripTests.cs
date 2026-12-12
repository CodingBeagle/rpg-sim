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

public sealed class TripTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();
    private static readonly EntityKind _humans = _kinds.Get("human");
    private static readonly SiteId _ashfordId = new(0);
    private static readonly SiteId _redfordId = new(1);
    private static readonly RegionPosition _ashford = new(1, 4);

    [Fact]
    public void A_trading_trip_is_a_decision_every_month_and_pays_the_figure_and_its_home()
    {
        var world = NewWorld(redford: new RegionPosition(7, 4));
        var trader = AddFigure(world, greed: 100, glory: 0, loyalty: 0);
        double homeWealth = world.SettlementById(_ashfordId).Wealth;

        RunMonths(world, 3);

        var months = trader.Decisions.Entries.Select(e => Assert.IsType<TravelledToTrade>(e.Decision)).ToList();
        Assert.Equal([true, false, false], months.Select(d => d.SetOut));
        Assert.All(months, d => Assert.Equal(_humans.Travel.RegionsPerMonth, d.Path.Count));
        Assert.Equal(new RegionPosition(7, 4), trader.Position);

        var traded = Assert.Single(world.Events.All.OfType<FigureTraded>());
        double gold = world.SettlementById(_redfordId).Wealth * VisitAction.TradeShareOfWealth;
        Assert.Equal(gold, traded.Gold, 6);
        Assert.Equal(gold, trader.Wealth, 6);
        Assert.Equal(homeWealth + gold, world.SettlementById(_ashfordId).Wealth, 6);
        Assert.Equal([new DecisionRef(trader.Id, 0), new DecisionRef(trader.Id, 2)], traded.Decisions);
    }

    [Fact]
    public void After_trading_the_figure_heads_home_and_its_return_is_logged()
    {
        var world = NewWorld(redford: new RegionPosition(7, 4));
        var trader = AddFigure(world, greed: 100, glory: 0, loyalty: 0);

        RunMonths(world, 6);

        var homeward = trader.Decisions.Entries.Skip(3).Select(e => Assert.IsType<TravelledHome>(e.Decision)).ToList();
        Assert.Equal(3, homeward.Count);
        Assert.Equal(_ashford, trader.Position);
        Assert.Null(trader.Journey);
        Assert.Equal(new GameDate(5), trader.CameHome);
        var returned = Assert.Single(world.Events.All.OfType<FigureReturned>());
        Assert.Equal([new DecisionRef(trader.Id, 3), new DecisionRef(trader.Id, 5)], returned.Decisions);
    }

    [Fact]
    public void A_leader_stays_home_however_much_it_wants_to_trade()
    {
        var world = NewWorld(redford: new RegionPosition(7, 4));
        var leader = AddFigure(world, greed: 100, glory: 0, loyalty: 0);
        world.SettlementById(_ashfordId).SetLeader(leader.Id);

        RunMonths(world, 1);

        Assert.IsType<StayedHome>(Assert.Single(leader.Decisions.Entries).Decision);
    }

    [Fact]
    public void Travellers_learn_of_the_settlements_they_pass()
    {
        var world = NewWorld(redford: new RegionPosition(7, 4));
        var orcs = _kinds.Get("orc");
        var bogwater = new Settlement(new SiteId(2), "Bogwater", orcs, new RegionPosition(4, 5), 100, GameDate.Start);
        world.AddSettlement(bogwater);
        var trader = AddFigure(world, greed: 100, glory: 0, loyalty: 0);

        RunMonths(world, 1);

        var month = Assert.IsType<TravelledToTrade>(Assert.Single(trader.Decisions.Entries).Decision);
        Assert.Equal([bogwater.Id], month.Seen);
        Assert.Contains(bogwater.Id, trader.KnownSites);
    }

    [Fact]
    public void A_trip_to_a_settlement_that_was_abandoned_is_given_up()
    {
        var world = NewWorld(redford: new RegionPosition(7, 4));
        var trader = AddFigure(world, greed: 100, glory: 0, loyalty: 0);
        RunMonths(world, 1);

        var abandoned = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], _redfordId));
        world.SettlementById(_redfordId).Abandon(abandoned.Id);
        world.Date = world.Date.Next();
        DecisionPhase.Run(world, new SeededRandom(1));

        var turned = Assert.IsType<TravelledHome>(trader.Decisions.Entries[^1].Decision);
        Assert.True(turned.SetOut);
    }

    [Fact]
    public void A_restless_figure_without_a_partner_moves_to_a_bigger_richer_settlement_it_knows()
    {
        var world = NewWorld(redford: new RegionPosition(3, 4));
        world.SettlementById(_redfordId).Population = 300;
        world.SettlementById(_redfordId).Wealth = 3000;
        var mover = AddFigure(world, greed: 100, glory: 100, loyalty: 0);

        RunMonths(world, 1);

        Assert.IsType<TravelledToSettle>(Assert.Single(mover.Decisions.Entries).Decision);
        var moved = Assert.Single(world.Events.All.OfType<FigureMoved>());
        Assert.Equal((_ashfordId, _redfordId), (moved.From, moved.To));
        Assert.Equal(_redfordId, mover.Home);
        Assert.Contains(mover.Id, world.SettlementById(_redfordId).Residents);
        Assert.DoesNotContain(mover.Id, world.SettlementById(_ashfordId).Residents);
    }

    [Fact]
    public void A_figure_with_a_partner_does_not_consider_moving_home()
    {
        var world = NewWorld(redford: new RegionPosition(3, 4));
        var mover = AddFigure(world, greed: 100, glory: 100, loyalty: 0);
        var partner = AddFigure(world, greed: 50, glory: 50, loyalty: 50);
        Figure.Link(mover, RelationshipType.Partner, partner, RelationshipType.Partner);

        var context = new DecisionContext(world, mover, GoalWeights.For(mover), new SeededRandom(1));

        Assert.Empty(new MoveHomeAction().Options(context));
        Assert.NotEmpty(new VisitAction().Options(context));
    }

    // Ashford at (1, 4), where figures live, and Redford, its trade partner; all land.
    private static WorldState NewWorld(RegionPosition redford)
    {
        var world = new WorldState(new RegionMap(16, 8));
        var ashford = new Settlement(_ashfordId, "Ashford", _humans, _ashford, 100, GameDate.Start) { Wealth = 500 };
        var other = new Settlement(_redfordId, "Redford", _humans, redford, 100, GameDate.Start) { Wealth = 1000 };
        world.AddSettlement(ashford);
        world.AddSettlement(other);
        ashford.AddTradePartner(other.Id);
        other.AddTradePartner(ashford.Id);
        return world;
    }

    // An adult of Ashford with the given greed, ambition and courage (glory) and loyalty; other traits 50.
    private static Figure AddFigure(WorldState world, int greed, int glory, int loyalty)
    {
        int[] traits = [50, greed, glory, glory, 50, loyalty];
        var figure = new Figure(
            world.NextFigureId, $"Figure{world.Figures.Count}", _ashfordId, "Ashford", _humans,
            new GameDate(-30 * GameDate.MonthsPerYear), 1000 * GameDate.MonthsPerYear, new Personality(traits), Sex.Female)
        {
            Home = _ashfordId,
            Position = _ashford,
        };
        figure.Learn(_ashfordId);
        world.AddFigure(figure);
        world.SettlementById(_ashfordId).AddResident(figure.Id);
        return figure;
    }

    // Runs the decision phase alone, one month at a time from the start.
    private static void RunMonths(WorldState world, int months)
    {
        for (int month = 0; month < months; month++)
        {
            world.Date = new GameDate(month);
            DecisionPhase.Run(world, new SeededRandom(1));
        }
    }
}
