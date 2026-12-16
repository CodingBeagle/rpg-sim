using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Knowledge;

public sealed class KnowledgePhaseTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");

    [Fact]
    public void News_crosses_one_trade_link_a_month()
    {
        var world = ChainOfThree();
        var famine = world.Events.Add(new FamineStruck(world.Events.NextId, world.Date, [], new SiteId(0), 12));
        var subject = FactSubject.Of(famine.Id);

        RunMonth(world, firstNewEvent: famine.Id);
        Assert.True(world.Settlements[1].Knowledge.Knows(subject));
        Assert.False(world.Settlements[2].Knowledge.Knows(subject));

        RunMonth(world, firstNewEvent: world.Events.NextId);
        var heard = Assert.IsType<EventFact>(world.Settlements[2].Knowledge.About(subject));
        Assert.Equal(2, heard.Hops);
        Assert.Equal(FactSource.From(new SiteId(1)), heard.Source);
    }

    [Fact]
    public void Settlements_that_begin_to_trade_learn_of_each_other_and_never_forget_it()
    {
        var world = ChainOfThree();

        KnowledgePhase.Witness(world, new EventId(0), new SeededRandom(1));

        var ashford = world.Settlements[0].Knowledge;
        var place = Assert.IsType<PlaceFact>(ashford.About(FactSubject.Of(new SiteId(1))));
        Assert.Equal((0, 100), (place.Hops, place.Population));
        Assert.True(ashford.IsPinned(place.Subject));
        Assert.False(ashford.Knows(FactSubject.Of(new SiteId(2))));
    }

    [Fact]
    public void An_abandonment_is_seen_by_trade_partners_and_the_abandoned_settlement_forgets_everything()
    {
        var world = ChainOfThree();
        KnowledgePhase.Witness(world, new EventId(0), new SeededRandom(1));
        var abandoned = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], new SiteId(1)));
        world.Settlements[1].Abandon(abandoned.Id);

        KnowledgePhase.Witness(world, abandoned.Id, new SeededRandom(1));

        Assert.True(world.Settlements[0].Knowledge.Knows(FactSubject.Of(abandoned.Id)));
        Assert.True(world.Settlements[2].Knowledge.Knows(FactSubject.Of(abandoned.Id)));
        Assert.Empty(world.Settlements[1].Knowledge.Facts);
    }

    [Fact]
    public void A_figure_at_home_and_its_settlement_swap_one_fact_each_month()
    {
        var world = ChainOfThree();
        var ashford = world.Settlements[0];
        var figure = new Figure(
            world.NextFigureId, "Ann", ashford.Id, "Ashford", _humans, GameDate.FromMonths(-360), 900, new Personality([50, 50, 50, 50, 50, 50]), Sex.Female)
        {
            Home = ashford.Id,
            Position = ashford.Position,
        };
        world.AddFigure(figure);
        ashford.AddResident(figure.Id);
        figure.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, 60, new EventId(50), world.Date));
        ashford.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, 50, new EventId(51), world.Date));

        KnowledgePhase.Share(world);

        Assert.Equal(FactSource.From(figure.Id), ashford.Knowledge.About(FactSubject.Of(new EventId(50)))!.Source);
        Assert.Equal(FactSource.From(ashford.Id), figure.Knowledge.About(FactSubject.Of(new EventId(51)))!.Source);
    }

    // Ashford (0) trades with Redford (1), which trades with Millby (2); the two trade links are logged.
    private static WorldState ChainOfThree()
    {
        var world = new WorldState(new RegionMap(16, 4));
        string[] names = ["Ashford", "Redford", "Millby"];
        for (int i = 0; i < names.Length; i++)
        {
            world.AddSettlement(new Settlement(new SiteId(i), names[i], _humans, new RegionPosition(i * 5, 1), 100, GameDate.Start));
        }

        for (int i = 0; i + 1 < names.Length; i++)
        {
            world.Settlements[i].AddTradePartner(new SiteId(i + 1));
            world.Settlements[i + 1].AddTradePartner(new SiteId(i));
            world.Events.Add(new TradeBegan(world.Events.NextId, world.Date, [], new SiteId(i), new SiteId(i + 1)));
        }

        return world;
    }

    private static void RunMonth(WorldState world, EventId firstNewEvent)
    {
        KnowledgePhase.Run(world, firstNewEvent, new SeededRandom(1));
        world.Date = world.Date.NextMonth();
    }
}
