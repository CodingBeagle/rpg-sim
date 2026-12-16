using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Knowledge;

public sealed class TalesTests
{
    private static readonly EntityKind _humans = KindLoader.LoadBundled().Get("human");

    [Fact]
    public void Great_news_becomes_a_tale_and_lesser_news_does_not()
    {
        var world = ChainOfThree();
        var ashford = world.Settlements[0];
        ashford.Knowledge.Learn(News(40, Salience.Tale));
        ashford.Knowledge.Learn(News(41, Salience.Tale - 1));

        Tales.Remember(world, new SeededRandom(1));

        Assert.Equal([new EventId(40)], ashford.Tales.Facts.OfType<TaleFact>().Select(f => f.Event));
        Assert.Equal([new EventId(40)], world.Tales);
    }

    [Fact]
    public void A_tale_outlives_the_news_it_came_from()
    {
        var world = ChainOfThree();
        var ashford = world.Settlements[0];
        ashford.Knowledge.Learn(News(40, Salience.Tale));
        Tales.Remember(world, new SeededRandom(1));

        // A flood of greater news pushes the tale's news out of memory.
        for (int i = 0; i < Settlement.KnowledgeCapacity; i++)
        {
            ashford.Knowledge.Learn(News(100 + i, 99));
        }

        Assert.False(ashford.Knowledge.Knows(FactSubject.Of(new EventId(40))));
        Assert.True(ashford.Tales.Knows(FactSubject.Of(new EventId(40))));
    }

    [Fact]
    public void Tales_cross_one_trade_link_a_year_in_the_telling_month()
    {
        var world = ChainOfThree();
        world.Settlements[0].Tales.Learn(Tale(40, 90));
        var subject = FactSubject.Of(new EventId(40));

        world.Date = GameDate.FromMonths(1);
        Tales.Run(world, new SeededRandom(1));
        Assert.False(world.Settlements[1].Tales.Knows(subject));

        world.Date = GameDate.FromMonths(GameDate.MonthsPerYear);
        Tales.Run(world, new SeededRandom(1));
        var heard = Assert.IsType<TaleFact>(world.Settlements[1].Tales.About(subject));
        Assert.Equal((1, FactSource.From(new SiteId(0))), (heard.Hops, heard.Source));
        Assert.InRange(heard.Scale, TaleDrift.MinGrowth, TaleDrift.MaxGrowth);
        Assert.False(world.Settlements[2].Tales.Knows(subject));
    }

    [Fact]
    public void An_abandoned_settlements_people_carry_its_tales_to_its_first_standing_partner()
    {
        var world = ChainOfThree();
        var redford = world.Settlements[1];
        redford.Tales.Learn(Tale(40, 90));
        var ashfordGone = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], new SiteId(0)));
        world.Settlements[0].Abandon(ashfordGone.Id);
        var gone = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, [], redford.Id));
        redford.Abandon(gone.Id);

        KnowledgePhase.Witness(world, gone.Id, new SeededRandom(1));

        Assert.Empty(redford.Tales.Facts);
        var carried = Assert.IsType<TaleFact>(world.Settlements[2].Tales.About(FactSubject.Of(new EventId(40))));
        Assert.Equal(FactSource.From(redford.Id), carried.Source);
    }

    [Fact]
    public void A_tale_heard_after_retellings_has_grown_once_for_each_and_the_same_dice_give_the_same_tale()
    {
        TaleFact Heard()
        {
            var world = ChainOfThree();
            world.Settlements[0].Knowledge.Learn(News(40, 90) with { Hops = 12 });
            Tales.Remember(world, new SeededRandom(7));
            return Assert.IsType<TaleFact>(world.Settlements[0].Tales.About(FactSubject.Of(new EventId(40))));
        }

        var tale = Heard();
        Assert.InRange(tale.Scale, Math.Pow(TaleDrift.MinGrowth, 12), Math.Pow(TaleDrift.MaxGrowth, 12));
        Assert.NotEqual(1.0, tale.Scale);
        Assert.Equal(tale, Heard());
    }

    [Fact]
    public void A_tale_seen_first_hand_is_told_true()
    {
        var world = ChainOfThree();
        world.Settlements[0].Knowledge.Learn(News(40, 90));

        Tales.Remember(world, new SeededRandom(7));

        Assert.Equal(1.0, Assert.IsType<TaleFact>(world.Settlements[0].Tales.About(FactSubject.Of(new EventId(40)))).Scale);
    }

    private static TaleFact Tale(int id, int salience) =>
        new(GameDate.Start, FactSource.FirstHand, 0, salience, new EventId(id), GameDate.Start, 1.0);

    private static EventFact News(int id, int salience) =>
        new(GameDate.Start, FactSource.FirstHand, 0, salience, new EventId(id), GameDate.Start);

    // Ashford - Redford - Millby, trading in a line.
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
        }

        return world;
    }
}
