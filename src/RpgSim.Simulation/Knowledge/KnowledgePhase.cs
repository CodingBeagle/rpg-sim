using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Knowledge;

/// <summary>
/// The monthly news phase, run last. First, the settlements where this
/// month's events happened learn of them first-hand, and of the other places
/// those events involved. Then every settlement passes its most interesting
/// facts that a trade partner lacks to that partner, one link a month: news
/// heard this month is passed on next month, not straight on. Nothing here
/// is random.
/// </summary>
public static class KnowledgePhase
{
    /// <summary>How many facts a settlement passes to each trade partner a month.</summary>
    public const int FactsPerTradeLink = 2;

    /// <summary>
    /// Runs one month: witnesses learn the events from <paramref name="firstNewEvent"/>
    /// on, then news moves along trade links.
    /// </summary>
    public static void Run(WorldState world, EventId firstNewEvent)
    {
        ArgumentNullException.ThrowIfNull(world);
        Witness(world, firstNewEvent);
        Share(world);
    }

    /// <summary>
    /// The settlements where each event from <paramref name="firstNewEvent"/>
    /// on happened learn of it first-hand, and of the other places it
    /// involved; a settlement never forgets its trade partners. An abandonment is also seen by the abandoned settlement's
    /// trade partners, where its survivors go; the settlement itself forgets
    /// everything.
    /// </summary>
    public static void Witness(WorldState world, EventId firstNewEvent)
    {
        ArgumentNullException.ThrowIfNull(world);

        for (int id = firstNewEvent.Value; id < world.Events.All.Count; id++)
        {
            var historyEvent = world.Events.All[id];
            int salience = Salience.Of(historyEvent, world);
            var sites = historyEvent.Sites.Distinct().ToList();
            var witnesses = historyEvent is SettlementAbandoned abandoned
                ? [.. world.SettlementById(abandoned.Settlement).TradePartners]
                : sites;

            foreach (var witness in witnesses.Select(world.SettlementById).Where(s => !s.IsAbandoned))
            {
                if (salience > 0)
                {
                    witness.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, salience, historyEvent.Id, historyEvent.Date));
                }

                foreach (var other in sites.Where(site => site != witness.Id))
                {
                    var seen = Seen(world, world.SettlementById(other));
                    if (witness.TradePartners.Contains(other))
                    {
                        witness.Knowledge.LearnPinned(seen);
                    }
                    else
                    {
                        witness.Knowledge.Learn(seen);
                    }
                }
            }

            if (historyEvent is SettlementAbandoned gone)
            {
                world.SettlementById(gone.Settlement).Knowledge.Clear();
            }
        }
    }

    /// <summary>
    /// Every inhabited settlement, in id order, passes up to
    /// <see cref="FactsPerTradeLink"/> of its most interesting facts that a
    /// trade partner would learn from to that partner. All tellings are
    /// chosen before any is heard, so news crosses one link a month.
    /// </summary>
    public static void Share(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);

        var tellings = new List<(Settlement Listener, Fact Fact)>();
        foreach (var teller in world.Settlements.Where(s => !s.IsAbandoned))
        {
            var source = FactSource.From(teller.Id);
            foreach (var listener in teller.TradePartners.Select(world.SettlementById).Where(s => !s.IsAbandoned))
            {
                var listenerItself = FactSubject.Of(listener.Id);
                int told = 0;
                foreach (var fact in teller.Knowledge.MostInteresting())
                {
                    if (told == FactsPerTradeLink)
                    {
                        break;
                    }

                    if (fact.Subject != listenerItself && listener.Knowledge.WouldLearnFrom(fact))
                    {
                        tellings.Add((listener, fact.RetoldBy(source, world.Date)));
                        told++;
                    }
                }
            }
        }

        foreach (var (listener, fact) in tellings)
        {
            listener.Knowledge.Learn(fact);
        }
    }

    /// <summary>A first-hand fact about <paramref name="settlement"/> as it is now.</summary>
    public static PlaceFact Seen(WorldState world, Settlement settlement)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settlement);
        return new PlaceFact(
            world.Date, FactSource.FirstHand, 0, Salience.Place, settlement.Id, settlement.Position, settlement.Population, settlement.Wealth, world.Date);
    }
}
