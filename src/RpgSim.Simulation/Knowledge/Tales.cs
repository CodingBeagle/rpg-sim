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
/// abandoned, the people who leave carry its tales away. Nothing here is random.
/// </summary>
public static class Tales
{
    /// <summary>How many tales a settlement tells each trade partner a year.</summary>
    public const int TalesPerTradeLinkPerYear = 1;

    /// <summary>The month of the year in which settlements tell each other tales.</summary>
    public const int TellingMonth = 1;

    /// <summary>Runs one month: news turns into tales, and in <see cref="TellingMonth"/> tales are told to trade partners.</summary>
    public static void Run(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        Remember(world);
        if (world.Date.Month == TellingMonth)
        {
            Share(world);
        }
    }

    /// <summary>
    /// Every inhabited settlement starts telling, as a tale, each event in its
    /// news at least <see cref="Salience.Tale"/> interesting that it does not
    /// tell yet, as it heard it.
    /// </summary>
    public static void Remember(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        foreach (var settlement in world.Settlements.Where(s => !s.IsAbandoned))
        {
            foreach (var fact in settlement.Knowledge.MostInteresting())
            {
                // Most interesting first, so the rest are duller still.
                if (fact.Salience < Salience.Tale)
                {
                    break;
                }

                if (fact is EventFact told && !settlement.Tales.Knows(told.Subject) && settlement.Tales.Learn(told))
                {
                    world.AddTale(told.Event);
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
    public static void Share(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);

        var tellings = new List<(KnowledgeStore Listener, Fact Fact)>();
        foreach (var teller in world.Settlements.Where(s => !s.IsAbandoned))
        {
            var source = FactSource.From(teller.Id);
            foreach (var listener in teller.TradePartners.Select(world.SettlementById).Where(s => !s.IsAbandoned))
            {
                var told = Gossip.Tellings(teller.Tales, source, listener.Tales, null, TalesPerTradeLinkPerYear, world.Date);
                tellings.AddRange(told.Select(fact => (listener.Tales, fact)));
            }
        }

        foreach (var (listener, fact) in tellings)
        {
            listener.Learn(fact);
        }
    }

    /// <summary>
    /// The tales of <paramref name="abandoned"/> go with its people to its
    /// first trade partner still standing (where the last survivors of a
    /// ruined settlement go), retold once; then it tells none. If no partner
    /// stands, its tales are lost.
    /// </summary>
    public static void CarryAway(WorldState world, Settlement abandoned)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(abandoned);

        var refuge = abandoned.TradePartners.Select(world.SettlementById).FirstOrDefault(s => !s.IsAbandoned);
        if (refuge is not null)
        {
            var source = FactSource.From(abandoned.Id);
            foreach (var tale in abandoned.Tales.MostInteresting().ToList())
            {
                refuge.Tales.Learn(tale.RetoldBy(source, world.Date));
            }
        }

        abandoned.Tales.Clear();
    }
}
