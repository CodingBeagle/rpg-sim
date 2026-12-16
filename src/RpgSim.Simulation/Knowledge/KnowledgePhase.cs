using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Knowledge;

/// <summary>
/// The monthly news phase, run last. First, the settlements where this
/// month's events happened, and the figures in them, learn of them
/// first-hand, and of the other places those events involved. Then every
/// settlement passes its most interesting facts that a trade partner lacks
/// to that partner, and figures at home swap news with their settlement:
/// news heard this month is passed on next month, not straight on. Last,
/// great news becomes tales (see <see cref="Tales"/>).
/// (Travellers swap news when they arrive somewhere, in the decision phase.)
/// News is not random; only how tales drift is.
/// </summary>
public static class KnowledgePhase
{
    /// <summary>How many facts a settlement passes to each trade partner a month.</summary>
    public const int FactsPerTradeLink = 2;

    /// <summary>How many facts a figure at home and its settlement tell each other a month, each way.</summary>
    public const int FactsSwappedAtHome = 1;

    /// <summary>A monster in its lair sees the settlements this many regions around it.</summary>
    public const int LairSightRange = 3;

    /// <summary>How many facts a traveller and the settlement it arrives in tell each other, each way.</summary>
    public const int FactsSwappedOnArrival = 2;

    /// <summary>
    /// Runs one month: witnesses learn the events from <paramref name="firstNewEvent"/>
    /// on, then news moves along trade links, then great news becomes tales.
    /// <paramref name="random"/> is used only for how tales drift.
    /// </summary>
    public static void Run(WorldState world, EventId firstNewEvent, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);
        Witness(world, firstNewEvent, random);
        WatchFromLairs(world);
        Share(world);
        Tales.Run(world, random);
    }

    /// <summary>
    /// Every living monster in its lair sees the settlements within
    /// <see cref="LairSightRange"/> regions of it, as they are now: the
    /// places it may raid.
    /// </summary>
    public static void WatchFromLairs(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        foreach (var monster in world.Figures.Where(f => f.IsAlive && f.Home is not null))
        {
            if (world.SiteById(monster.Home!.Value) is not Lair lair || lair.Position != monster.Position)
            {
                continue;
            }

            for (int dy = -LairSightRange; dy <= LairSightRange; dy++)
            {
                for (int dx = -LairSightRange; dx <= LairSightRange; dx++)
                {
                    if (world.SettlementAt(new RegionPosition(lair.Position.X + dx, lair.Position.Y + dy)) is { } settlement)
                    {
                        Beliefs.Sees(world, monster, settlement);
                    }
                }
            }
        }
    }

    /// <summary>
    /// The settlements where each event from <paramref name="firstNewEvent"/>
    /// on happened learn of it first-hand, and of the other places it
    /// involved; a settlement never forgets its trade partners. An abandonment is also seen by the abandoned settlement's
    /// trade partners, where its survivors go; the settlement itself forgets
    /// everything. A raided settlement also learns where its raider's lair is.
    /// </summary>
    public static void Witness(WorldState world, EventId firstNewEvent, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);

        for (int id = firstNewEvent.Value; id < world.Events.All.Count; id++)
        {
            var historyEvent = world.Events.All[id];
            int salience = Salience.Of(historyEvent, world);
            // Only settlements witness and are learned of; lairs are not (yet) known to anyone.
            var sites = historyEvent.Sites.Distinct().Where(site => world.SiteById(site) is Settlement).ToList();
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

            foreach (var figure in historyEvent.Figures.Distinct().Select(world.FigureById).Where(f => f.IsAlive))
            {
                if (salience > 0)
                {
                    figure.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, salience, historyEvent.Id, historyEvent.Date));
                }

                foreach (var site in sites.Where(site => site != figure.Home))
                {
                    figure.Knowledge.Learn(Seen(world, world.SettlementById(site)));
                }
            }

            switch (historyEvent)
            {
                case SettlementAbandoned gone:
                    world.SettlementById(gone.Settlement).Knowledge.Clear();
                    Tales.CarryAway(world, world.SettlementById(gone.Settlement), random);
                    break;
                case FigureDied died:
                    world.FigureById(died.Figure).Knowledge.Clear();
                    break;
                case FigureKilled killed:
                    world.FigureById(killed.Figure).Knowledge.Clear();
                    break;
                case SettlementRaided raided when world.FigureById(raided.Raider).Home is { } lairId
                    && world.SiteById(lairId) is Lair lair
                    && world.SettlementById(raided.Settlement) is { IsAbandoned: false } victim:
                    // The raided people watched where the raider flew home.
                    victim.Knowledge.Learn(SeenLair(world, lair));
                    break;
            }
        }
    }

    /// <summary>
    /// Every inhabited settlement, in id order, passes up to
    /// <see cref="FactsPerTradeLink"/> of its most interesting facts that a
    /// trade partner would learn from to that partner; then every living
    /// adult figure at home and its settlement tell each other
    /// <see cref="FactsSwappedAtHome"/>. All tellings are chosen before any
    /// is heard, so news moves one step a month.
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
                var told = Gossip.Tellings(teller.Knowledge, source, listener.Knowledge, FactSubject.Of(listener.Id), FactsPerTradeLink, world.Date);
                tellings.AddRange(told.Select(fact => (listener.Knowledge, fact)));
            }
        }

        foreach (var figure in world.Figures.Where(f => f.IsAlive && f.IsAdult(world.Date) && f.Home is not null))
        {
            if (world.SiteById(figure.Home!.Value) is not Settlement home || home.Position != figure.Position)
            {
                continue;
            }

            var toHome = Gossip.Tellings(figure.Knowledge, FactSource.From(figure.Id), home.Knowledge, FactSubject.Of(home.Id), FactsSwappedAtHome, world.Date);
            var toFigure = Gossip.Tellings(home.Knowledge, FactSource.From(home.Id), figure.Knowledge, null, FactsSwappedAtHome, world.Date);
            tellings.AddRange(toHome.Select(fact => (home.Knowledge, fact)));
            tellings.AddRange(toFigure.Select(fact => (figure.Knowledge, fact)));
        }

        foreach (var (listener, fact) in tellings)
        {
            listener.Learn(fact);
        }
    }

    /// <summary>A first-hand fact about <paramref name="lair"/> as it is now: where it is, and its hoard.</summary>
    public static PlaceFact SeenLair(WorldState world, Lair lair)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(lair);
        return new PlaceFact(world.Date, FactSource.FirstHand, 0, Salience.Place, lair.Id, lair.Position, 0, lair.Hoard, world.Date);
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
