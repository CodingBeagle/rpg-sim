using System.Globalization;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Travel;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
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
    /// Settlements of the figure's own people it believes stand and can
    /// reach, other than its home and the one it is in: where it could trade
    /// or settle. Each comes with what the figure believes of it.
    /// </summary>
    public static IEnumerable<PlaceFact> ReachableKin(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        return context.KnownPlaces.Where(place =>
            context.World.SettlementById(place.Site).People == figure.Kind
            && place.Site != figure.Home
            && place.Position != figure.Position
            && context.Travel.CanReach(figure.Kind, figure.Position, place.Position));
    }

    /// <summary>Every settlement, standing or abandoned, within sight of <paramref name="path"/>, in the order the figure comes upon them.</summary>
    public static IReadOnlyList<Settlement> InSight(WorldState world, IReadOnlyList<RegionPosition> path)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(path);

        var found = new List<Settlement>();
        foreach (var at in path)
        {
            for (int dy = -SightRange; dy <= SightRange; dy++)
            {
                for (int dx = -SightRange; dx <= SightRange; dx++)
                {
                    if (world.SettlementAt(new RegionPosition(at.X + dx, at.Y + dy)) is { } settlement && !found.Contains(settlement))
                    {
                        found.Add(settlement);
                    }
                }
            }
        }

        return found;
    }

    /// <summary>The standing settlements within sight of <paramref name="path"/> that the figure did not know of: what it discovers.</summary>
    public static IReadOnlyList<SiteId> Sightings(DecisionContext context, IReadOnlyList<RegionPosition> path)
    {
        ArgumentNullException.ThrowIfNull(context);

        var known = context.KnownPlaces.Select(place => place.Site).ToHashSet();
        return [.. InSight(context.World, path)
            .Where(s => !s.IsAbandoned && s.Id != context.Figure.Home && !known.Contains(s.Id))
            .Select(s => s.Id)];
    }

    private static string Months(int months) =>
        months == 1 ? "1 month" : string.Create(CultureInfo.InvariantCulture, $"{months} months");
}
