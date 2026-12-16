using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Knowledge;

/// <summary>
/// The tales settlements keep telling: news of an event at least
/// <see cref="Salience.Tale"/> interesting becomes a tale in every settlement
/// that hears it, and stays told for generations, apart from the news.
/// Tales spread slowly along trade links, once a year, so a tale reaches far-off
/// settlements decades later, as a legend or a myth. When a settlement is
/// abandoned, the people who leave carry its tales away. Each retelling
/// makes a tale's numbers grow by a random factor (see <see cref="TaleDrift"/>);
/// the dice depend only on the event, the listener and the retelling, so
/// the order settlements are handled in changes nothing.
/// </summary>
public static class Tales
{
    /// <summary>How many tales a settlement tells each trade partner a year.</summary>
    public const int TalesPerTradeLinkPerYear = 1;

    /// <summary>The month of the year in which settlements tell each other tales.</summary>
    public const int TellingMonth = 1;

    /// <summary>
    /// Runs one month: news turns into tales, and in <see cref="TellingMonth"/>
    /// tales are told to trade partners. <paramref name="random"/> is the
    /// stream the drift dice are forked from.
    /// </summary>
    public static void Run(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);
        Remember(world, random);
        if (world.Date.Month == TellingMonth)
        {
            Share(world, random);
        }
    }

    /// <summary>
    /// Every inhabited settlement starts telling, as a tale, each event in its
    /// news at least <see cref="Salience.Tale"/> interesting that it does not
    /// tell yet. The news was true, but a tale heard after several retellings
    /// has grown with each of them.
    /// </summary>
    public static void Remember(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);
        foreach (var settlement in world.Settlements.Where(s => !s.IsAbandoned))
        {
            foreach (var fact in settlement.Knowledge.MostInteresting())
            {
                // Most interesting first, so the rest are duller still.
                if (fact.Salience < Salience.Tale)
                {
                    break;
                }

                if (fact is not EventFact news || settlement.Tales.Knows(news.Subject))
                {
                    continue;
                }

                double scale = 1.0;
                for (int hop = 1; hop <= news.Hops; hop++)
                {
                    scale *= Growth(random, news.Event, settlement.Id, hop);
                }

                var tale = new TaleFact(news.LearnedOn, news.Source, news.Hops, news.Salience, news.Event, news.Happened, scale);
                if (settlement.Tales.Learn(tale))
                {
                    world.AddTale(news.Event);
                }
            }
        }
    }

    /// <summary>
    /// Every inhabited settlement, in id order, tells each trade partner up to
    /// <see cref="TalesPerTradeLinkPerYear"/> of its tales that the partner
    /// does not tell yet, most interesting first. All tellings are chosen
    /// before any is heard.
    /// </summary>
    public static void Share(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);

        var tellings = new List<(Settlement Listener, Fact Fact)>();
        foreach (var teller in world.Settlements.Where(s => !s.IsAbandoned))
        {
            var source = FactSource.From(teller.Id);
            foreach (var listener in teller.TradePartners.Select(world.SettlementById).Where(s => !s.IsAbandoned))
            {
                var told = Gossip.Tellings(teller.Tales, source, listener.Tales, null, TalesPerTradeLinkPerYear, world.Date);
                tellings.AddRange(told.Select(fact => (listener, fact)));
            }
        }

        foreach (var (listener, fact) in tellings)
        {
            listener.Tales.Learn(Grown(random, (TaleFact)fact, listener.Id));
        }
    }

    /// <summary>
    /// The tales of <paramref name="abandoned"/> go with its people to its
    /// first trade partner still standing (where the last survivors of a
    /// ruined settlement go), retold once; then it tells none. If no partner
    /// stands, its tales are lost.
    /// </summary>
    public static void CarryAway(WorldState world, Settlement abandoned, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(abandoned);
        ArgumentNullException.ThrowIfNull(random);

        var refuge = abandoned.TradePartners.Select(world.SettlementById).FirstOrDefault(s => !s.IsAbandoned);
        if (refuge is not null)
        {
            var source = FactSource.From(abandoned.Id);
            foreach (var tale in abandoned.Tales.MostInteresting().Cast<TaleFact>().ToList())
            {
                refuge.Tales.Learn(Grown(random, (TaleFact)tale.RetoldBy(source, world.Date), refuge.Id));
            }
        }

        abandoned.Tales.Clear();
    }

    // A retold tale (its hops already counted) grown by one more factor.
    private static TaleFact Grown(SeededRandom random, TaleFact retold, SiteId listener) =>
        retold with { Scale = retold.Scale * Growth(random, retold.Event, listener, retold.Hops) };

    // The factor the hop-th retelling of an event, as heard by a listener, grows its numbers by.
    private static double Growth(SeededRandom random, EventId historyEvent, SiteId listener, int hop)
    {
        var dice = random.Fork(StableHash.Combine((ulong)historyEvent.Value, (ulong)listener.Value, (ulong)hop));
        return TaleDrift.MinGrowth + (dice.NextDouble() * (TaleDrift.MaxGrowth - TaleDrift.MinGrowth));
    }
}
