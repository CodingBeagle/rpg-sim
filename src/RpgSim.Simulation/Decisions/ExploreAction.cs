using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// Set out from home toward a far region to see what is there, then turn
/// for home. It serves glory, and a little wealth (new places to trade
/// with). The goal is a region picked at random a few months' travel away.
/// </summary>
public sealed class ExploreAction : TravelAction
{
    /// <summary>How much exploring serves gaining glory.</summary>
    public const double ServesGlory = 0.6;

    /// <summary>How much exploring serves gaining wealth.</summary>
    public const double ServesWealth = 0.2;

    /// <summary>An exploring goal is at most this many months' travel from home, and at least half of it.</summary>
    public const int MonthsOut = 3;

    public override string Id => Explored.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        bool exploring = context.Figure.Journey?.Action == Id;
        if (!Trips.MayTravel(context) || context.Figure.Home is null || !(exploring || Trips.IsAtHome(context)))
        {
            return [];
        }

        var contributions = Serving(context, Goal.GainGlory, ServesGlory).Concat(Serving(context, Goal.GainWealth, ServesWealth)).ToList();
        return [new ActionOption(this, null, contributions) { Factors = [.. Trips.SettingOutFactors(context)] }];
    }

    protected override RegionPosition ChooseGoal(DecisionContext context, ActionOption chosen)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        int range = MonthsOut * figure.Kind.Travel.RegionsPerMonth;
        var far = context.Travel.LandWithin(figure.Kind, figure.Position, range)
            .Where(r => r.Steps * 2 >= range)
            .Select(r => r.Position)
            .ToList();
        if (far.Count == 0)
        {
            far = [.. context.Travel.LandWithin(figure.Kind, figure.Position, range).Select(r => r.Position)];
        }

        return far.Count == 0 ? figure.Position : far[context.Dice.NextInt(0, far.Count)];
    }

    protected override RegionPosition GoalOf(DecisionContext context, TravelDecision decision) => ((Explored)decision).Goal;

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
        return new Explored(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, goal);
    }

    // Reaching the far region ends the outward trip; the figure then decides to head home.
    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
    }
}
