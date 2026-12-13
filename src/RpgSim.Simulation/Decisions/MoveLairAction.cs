using RpgSim.Simulation.History;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// A monster grows restless in its lair, flies off and makes a new one
/// elsewhere in its habitat, taking its hoard along. Restlessness is rare:
/// after at least <see cref="SettledYears"/> in a lair, in a month at home it
/// comes with chance <see cref="RestlessChancePerMonth"/> (about once a
/// century); only then is moving offered, and once on the way the monster
/// may carry on.
/// </summary>
public sealed class MoveLairAction : TravelAction
{
    /// <summary>Monthly chance that a monster at home grows restless: about once in a hundred years.</summary>
    public const double RestlessChancePerMonth = 1.0 / 1200.0;

    /// <summary>A monster stays at least this many years in a new lair before it can grow restless.</summary>
    public const int SettledYears = 20;

    /// <summary>How well a new lair serves the monster's survival (resting serves it half as well).</summary>
    public const double ServesSurvival = 1.0;

    /// <summary>A new lair is sought at most this many months' flight from the old one.</summary>
    public const int MonthsOut = 3;

    public override string Id => MovedLair.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        bool moving = figure.Journey?.Action == Id;
        bool restless = !moving
            && Trips.IsAtHome(context)
            && figure.Home is { } home
            && context.World.SiteById(home) is Lair lair
            && context.World.Date.MonthsSinceStart - lair.Established.MonthsSinceStart >= SettledYears * GameDate.MonthsPerYear
            && context.Dice.Chance(RestlessChancePerMonth)
            && Sites(context).Count > 0;
        if (!moving && !restless)
        {
            return [];
        }

        return [new ActionOption(this, null, [.. Serving(context, Goal.Survive, ServesSurvival)])];
    }

    protected override RegionPosition ChooseGoal(DecisionContext context, ActionOption chosen)
    {
        ArgumentNullException.ThrowIfNull(context);
        var sites = Sites(context);
        return sites[context.Dice.NextInt(sites.Count)];
    }

    protected override RegionPosition GoalOf(DecisionContext context, TravelDecision decision) => ((MovedLair)decision).Goal;

    protected override TravelDecision Record(
        DecisionContext context,
        ActionOption chosen,
        double score,
        IReadOnlyList<ConsideredOption> alternatives,
        IReadOnlyList<string> reasons,
        bool setOut,
        IReadOnlyList<RegionPosition> path,
        IReadOnlyList<SiteId> seen,
        RegionPosition goal)
    {
        ArgumentNullException.ThrowIfNull(context);
        return new MovedLair(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, goal);
    }

    // The new lair is made on arrival. If another site took the region in
    // the meantime, the monster gives up and will head home.
    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var world = context.World;
        var figure = context.Figure;
        if (world.SiteAt(journey.Goal) is not null)
        {
            return;
        }

        MonsterSpawning.MakeLair(world, figure, journey.Goal, [], Cited(journey, logged));
        figure.CameHome = world.Date;
    }

    // Free lair regions within a few months' flight of the current lair.
    private static IReadOnlyList<RegionPosition> Sites(DecisionContext context)
    {
        var figure = context.Figure;
        var lair = figure.Home is { } home ? context.World.SiteById(home) as Lair : null;
        return MonsterSpawning.LairSites(
            context.World, figure.Kind, figure.Position, MonthsOut * figure.Kind.Travel.RegionsPerMonth, lair);
    }
}
