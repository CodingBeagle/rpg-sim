using System.Globalization;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Travel;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// The rules every trip shares: who may travel, what holds a figure at
/// home, how distance weighs, which settlements a figure knows of, and
/// what it sees on the way.
/// </summary>
public static class Trips
{
    /// <summary>Figures past this share of their kind's shortest lifespan are too old to set out.</summary>
    public const double TravellingShareOfLifespan = 0.75;

    /// <summary>A living partner at home multiplies the score of setting out by this.</summary>
    public const double PartnerAtHomeFactor = 0.5;

    /// <summary>Young children at home multiply the score of setting out by this.</summary>
    public const double ChildrenAtHomeFactor = 0.5;

    /// <summary>
    /// Months after coming home before a figure is fully ready to set out
    /// again. The score of setting out grows from 0 to full over this time.
    /// </summary>
    public const int MonthsToRestAfterTrip = 12;

    /// <summary>A destination this many months away halves the score of going there.</summary>
    public const double MonthsThatHalveScore = 6.0;

    /// <summary>Travellers see the settlements this many regions to either side of their way.</summary>
    public const int SightRange = 1;

    /// <summary>Whether the figure lives somewhere and is there now.</summary>
    public static bool IsAtHome(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Figure.Home is { } home && context.World.SettlementById(home).Position == context.Figure.Position;
    }

    /// <summary>Whether the figure is on a trip toward a goal (not on its way home).</summary>
    public static bool IsOutbound(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Figure.Journey is { } journey && journey.Action != World.Decisions.TravelledHome.ActionId;
    }

    /// <summary>
    /// Whether the figure may travel at all: leaders stay to lead, and the
    /// old stay put. A leader or an old figure already away can still go home.
    /// </summary>
    public static bool MayTravel(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        bool leads = figure.Home is { } home && context.World.SettlementById(home).LeaderId == figure.Id;
        bool tooOld = figure.AgeInYears(context.World.Date) >= figure.Kind.LifespanYears.Min * TravellingShareOfLifespan;
        return !leads && !tooOld;
    }

    /// <summary>
    /// What holds a figure at home when it thinks of setting out: a partner,
    /// young children, and having only just come back. Nothing holds a figure
    /// already on the road (changing goals is part of the same trip) or one
    /// with no home.
    /// </summary>
    public static IEnumerable<ScoreFactor> SettingOutFactors(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!IsAtHome(context))
        {
            yield break;
        }

        var world = context.World;
        var figure = context.Figure;
        if (FigurePhase.LivingPartner(world, figure) is not null)
        {
            yield return new ScoreFactor(PartnerAtHomeFactor, "partner at home");
        }

        if (figure.Related(RelationshipType.Child).Select(world.FigureById).Any(child => child.IsAlive && !child.IsAdult(world.Date)))
        {
            yield return new ScoreFactor(ChildrenAtHomeFactor, "young children at home");
        }

        if (figure.CameHome is { } cameHome)
        {
            int months = world.Date.MonthsSinceStart - cameHome.MonthsSinceStart;
            if (months < MonthsToRestAfterTrip)
            {
                yield return new ScoreFactor((double)months / MonthsToRestAfterTrip, $"back home only {Months(months)}");
            }
        }
    }

    /// <summary>How much the distance to <paramref name="destination"/> lowers the score of going there.</summary>
    public static ScoreFactor Distance(DecisionContext context, RegionPosition destination)
    {
        ArgumentNullException.ThrowIfNull(context);
        int months = TravelMap.MonthsTo(context.Figure.Kind, context.Figure.Position, destination);
        return new ScoreFactor(1.0 / (1.0 + (months / MonthsThatHalveScore)), $"{Months(months)} away");
    }

    /// <summary>
    /// The settlements the figure knows of that still stand: those it knows
    /// itself, then its home's trade partners, in that order, without repeats.
    /// </summary>
    public static IEnumerable<Settlement> KnownSettlements(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);

        var throughHome = figure.Home is { } home ? world.SettlementById(home).TradePartners : [];
        return figure.KnownSites.Concat(throughHome).Distinct().Select(world.SettlementById).Where(s => !s.IsAbandoned);
    }

    /// <summary>
    /// Settlements of the figure's own people it knows of and can reach,
    /// other than its home and the one it is in: where it could trade or settle.
    /// </summary>
    public static IEnumerable<Settlement> ReachableKin(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        return KnownSettlements(context.World, figure).Where(s =>
            s.People == figure.Kind
            && s.Id != figure.Home
            && s.Position != figure.Position
            && context.Travel.CanReach(figure.Kind, figure.Position, s.Position));
    }

    /// <summary>The settlements near <paramref name="path"/> the figure did not know of, in the order it came upon them.</summary>
    public static IReadOnlyList<SiteId> Sightings(WorldState world, Figure figure, IReadOnlyList<RegionPosition> path)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(path);

        var known = KnownSettlements(world, figure).Select(s => s.Id).ToHashSet();
        var seen = new List<SiteId>();
        foreach (var at in path)
        {
            for (int dy = -SightRange; dy <= SightRange; dy++)
            {
                for (int dx = -SightRange; dx <= SightRange; dx++)
                {
                    if (world.SettlementAt(new RegionPosition(at.X + dx, at.Y + dy)) is { IsAbandoned: false } settlement
                        && settlement.Id != figure.Home
                        && known.Add(settlement.Id))
                    {
                        seen.Add(settlement.Id);
                    }
                }
            }
        }

        return seen;
    }

    private static string Months(int months) =>
        months == 1 ? "1 month" : string.Create(CultureInfo.InvariantCulture, $"{months} months");
}
