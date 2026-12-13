using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Knowledge;

/// <summary>
/// What a figure believes, for its decisions: the places it knows of and
/// whether it has heard they were abandoned. A figure knows its own facts,
/// and at home also what its settlement knows. Beliefs can be out of date:
/// a place known to stand may lie in ruins.
/// </summary>
public static class Beliefs
{
    /// <summary>
    /// The settlements the figure knows of and does not believe abandoned, one
    /// fact per place (the freshest), in a fixed order by site id.
    /// </summary>
    public static IReadOnlyList<PlaceFact> KnownPlaces(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);

        var stores = Stores(world, figure).ToList();
        var freshest = new Dictionary<SiteId, PlaceFact>();
        foreach (var store in stores)
        {
            foreach (var place in store.Places)
            {
                // Lairs are known too, but nobody decides to go to one yet.
                if (world.SiteById(place.Site) is not Settlement)
                {
                    continue;
                }

                if (!freshest.TryGetValue(place.Site, out var known) || known.AsOf.IsBefore(place.AsOf))
                {
                    freshest[place.Site] = place;
                }
            }
        }

        // Only a settlement that really was abandoned can be known to be.
        var places = new List<PlaceFact>(freshest.Count);
        foreach (var place in freshest.Values)
        {
            if (world.SettlementById(place.Site).AbandonedBy is not { } abandonment
                || !stores.Exists(store => store.Knows(FactSubject.Of(abandonment))))
            {
                places.Add(place);
            }
        }

        places.Sort((a, b) => a.Site.Value.CompareTo(b.Site.Value));
        return places;
    }

    /// <summary>
    /// Whether the figure has heard that <paramref name="site"/> is gone: a
    /// settlement abandoned, or a lair left by its owner or whose owner died.
    /// </summary>
    public static bool BelievesAbandoned(WorldState world, Figure figure, SiteId site)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        if (world.SiteById(site) is Lair lair)
        {
            return BelievesGone(world, [.. Stores(world, figure)], lair);
        }

        return world.SettlementById(site).AbandonedBy is { } abandonment
            && Stores(world, figure).Any(store => store.Knows(FactSubject.Of(abandonment)));
    }

    /// <summary>
    /// The lairs the figure knows of and does not believe left or ownerless,
    /// one fact per lair (the freshest), in a fixed order by site id: where
    /// it could go hunting.
    /// </summary>
    public static IReadOnlyList<PlaceFact> KnownLairs(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);

        var stores = Stores(world, figure).ToList();
        var freshest = new Dictionary<SiteId, PlaceFact>();
        foreach (var store in stores)
        {
            foreach (var place in store.Places)
            {
                if (world.SiteById(place.Site) is Lair
                    && (!freshest.TryGetValue(place.Site, out var known) || known.AsOf.IsBefore(place.AsOf)))
                {
                    freshest[place.Site] = place;
                }
            }
        }

        var lairs = freshest.Values.Where(place => !BelievesGone(world, stores, world.LairById(place.Site))).ToList();
        lairs.Sort((a, b) => a.Site.Value.CompareTo(b.Site.Value));
        return lairs;
    }

    /// <summary>The events the figure knows of: its own facts, and its settlement's while it is at home.</summary>
    public static IEnumerable<EventFact> KnownEvents(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        return Stores(world, figure).SelectMany(store => store.Facts.OfType<EventFact>());
    }

    // A lair is gone to someone who heard it was left, or that its owner died.
    private static bool BelievesGone(WorldState world, List<KnowledgeStore> stores, Lair lair)
    {
        if (lair.LeftBy is { } left && stores.Exists(store => store.Knows(FactSubject.Of(left))))
        {
            return true;
        }

        return world.FigureById(lair.Owner).DeathEvent is { } death
            && stores.Exists(store => store.Knows(FactSubject.Of(death)));
    }

    /// <summary>
    /// The figure sees <paramref name="settlement"/> with its own eyes: it
    /// learns the place as it is now, and that it lies abandoned if it does.
    /// </summary>
    public static void Sees(WorldState world, Figure figure, Settlement settlement)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(settlement);

        figure.Knowledge.Learn(KnowledgePhase.Seen(world, settlement));
        if (settlement.AbandonedBy is { } abandonment)
        {
            var abandoned = world.Events[abandonment];
            figure.Knowledge.Learn(new EventFact(
                world.Date, FactSource.FirstHand, 0, Salience.Of(abandoned, world), abandonment, abandoned.Date));
        }
    }

    /// <summary>
    /// The figure sees <paramref name="lair"/>: it learns where the lair is,
    /// whose it is and how big its hoard looks now. A monster does not
    /// learn its own lair this way.
    /// </summary>
    public static void SeesLair(WorldState world, Figure figure, Lair lair)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(lair);

        if (lair.Id != figure.Home)
        {
            figure.Knowledge.Learn(KnowledgePhase.SeenLair(world, lair));
        }
    }

    /// <summary>Makes <paramref name="home"/> the figure's pinned home in its knowledge, unpinning any old one.</summary>
    public static void PinHome(WorldState world, Figure figure, Settlement home, Settlement? oldHome = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(home);

        if (oldHome is not null)
        {
            figure.Knowledge.Unpin(FactSubject.Of(oldHome.Id));
        }

        figure.Knowledge.LearnPinned(KnowledgePhase.Seen(world, home));
    }

    // The figure's own knowledge, and its settlement's while it is at home.
    private static IEnumerable<KnowledgeStore> Stores(WorldState world, Figure figure)
    {
        yield return figure.Knowledge;
        if (figure.Home is { } homeId && world.SiteById(homeId) is Settlement home && home.Position == figure.Position)
        {
            yield return home.Knowledge;
        }
    }
}
