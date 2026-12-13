using RpgSim.Simulation.Randomness;
using RpgSim.Simulation.Travel;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.History;

/// <summary>
/// Founds a settlement: names it, adds it to the world, logs the founding
/// and opens trade with nearby settlements of the same people. A settlement
/// with no partner nearby links with the nearest one of its people it can
/// reach by land, however far, so no town is left to trade with nobody.
/// </summary>
public static class SettlementFounding
{
    /// <summary>Settlements trade with others of their people within this many steps.</summary>
    public const int TradeRange = 6;

    /// <summary>A new settlement opens trade with at most this many neighbours.</summary>
    public const int NewTradeLinks = 3;

    /// <summary>A settlement that already has this many partners accepts no more.</summary>
    public const int MaximumTradePartners = 5;

    /// <summary>Months of food that new settlers bring with them.</summary>
    public const double StartingFoodMonths = 6.0;

    /// <summary>Founds a settlement and returns it.</summary>
    /// <param name="world">The world to add it to.</param>
    /// <param name="people">Who lives there.</param>
    /// <param name="position">The region it is founded in.</param>
    /// <param name="settlers">How many people found it.</param>
    /// <param name="origin">The settlement the settlers came from, if any.</param>
    /// <param name="random">Used for the name.</param>
    public static Settlement Found(
        WorldState world, EntityKind people, RegionPosition position, int settlers, Settlement? origin, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(random);
        var nameParts = people.SettlementNames
            ?? throw new ArgumentException($"{people.Name} cannot found settlements: it has no settlement names.", nameof(people));

        var takenNames = world.Settlements.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        string name = NameGenerator.Generate(nameParts, random, takenNames);

        var settlement = new Settlement(world.NextSiteId, name, people, position, settlers, world.Date)
        {
            Food = settlers * StartingFoodMonths,
        };
        world.AddSettlement(settlement);

        var founded = world.Events.Add(new SettlementFounded(
            world.Events.NextId, world.Date, [], settlement.Id, origin?.Id, settlers));

        // The figure phase gives the new settlement its first leader.
        settlement.OpenLeadership(founded.Id);
        OpenTrade(world, settlement, founded.Id);
        return settlement;
    }

    /// <summary>
    /// After <paramref name="abandoned"/> was abandoned, each of its former
    /// trade partners left with no standing partner links with the nearest
    /// settlement of its people it can reach, as a new settlement would.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="abandoned">The settlement that was just abandoned.</param>
    /// <param name="cause">The abandonment event, cited by any new trade.</param>
    public static void RelinkLonelyPartners(WorldState world, Settlement abandoned, EventId cause)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(abandoned);

        foreach (var partner in abandoned.TradePartners.Select(world.SettlementById).Where(p => !p.IsAbandoned))
        {
            if (partner.TradePartners.All(id => world.SettlementById(id).IsAbandoned))
            {
                LinkNearestReachable(world, partner, cause);
            }
        }
    }

    // The nearest settlements of the same people (ties by id) become trade
    // partners; with none in range, the nearest reachable one does.
    private static void OpenTrade(WorldState world, Settlement settlement, EventId cause)
    {
        var partners = Candidates(world, settlement)
            .Where(other => other.Position.StepsTo(settlement.Position) <= TradeRange)
            .Take(NewTradeLinks)
            .ToList();

        foreach (var partner in partners)
        {
            Link(world, settlement, partner, cause);
        }

        if (partners.Count == 0)
        {
            LinkNearestReachable(world, settlement, cause);
        }
    }

    private static void LinkNearestReachable(WorldState world, Settlement settlement, EventId cause)
    {
        var travel = TravelMap.For(world.Map);
        var nearest = Candidates(world, settlement)
            .FirstOrDefault(other => !settlement.TradePartners.Contains(other.Id)
                && travel.CanReach(settlement.People, settlement.Position, other.Position));
        if (nearest is not null)
        {
            Link(world, settlement, nearest, cause);
        }
    }

    // Standing settlements of the same people with room for a partner, nearest first (ties by id).
    private static IEnumerable<Settlement> Candidates(WorldState world, Settlement settlement) =>
        world.Settlements
            .Where(other => other.Id != settlement.Id
                && !other.IsAbandoned
                && other.People == settlement.People
                && other.TradePartners.Count < MaximumTradePartners)
            .OrderBy(other => other.Position.StepsTo(settlement.Position))
            .ThenBy(other => other.Id.Value);

    private static void Link(WorldState world, Settlement settlement, Settlement partner, EventId cause)
    {
        settlement.AddTradePartner(partner.Id);
        partner.AddTradePartner(settlement.Id);
        world.Events.Add(new TradeBegan(world.Events.NextId, world.Date, [cause], partner.Id, settlement.Id));
    }
}
