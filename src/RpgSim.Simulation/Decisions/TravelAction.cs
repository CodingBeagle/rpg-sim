using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// An action that takes the figure somewhere: exploring, visiting, moving
/// home or going home. Each month the figure chooses it, it moves along its
/// route as far as its kind travels in a month, and the decision records
/// where it went and what it saw. Choosing the same action and target as
/// the trip it is on carries the trip on; anything else sets out anew.
/// When it arrives, <see cref="Arrive"/> says what happens.
/// </summary>
public abstract class TravelAction : FigureAction
{
    public sealed override FigureDecision ToDecision(
        DecisionContext context, ActionOption chosen, double score, IReadOnlyList<ConsideredOption> alternatives, IReadOnlyList<string> reasons)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(chosen);

        var figure = context.Figure;
        bool carriesOn = figure.Journey is { } journey && journey.Action == Id && journey.Destination == chosen.Target;
        var goal = carriesOn ? figure.Journey!.Goal : ChooseGoal(context, chosen);
        var ahead = carriesOn ? figure.Journey!.Remaining.ToArray() : RouteTo(context, goal);
        var path = ahead.Take(figure.Kind.Travel.RegionsPerMonth).ToList();
        var seen = Trips.Sightings(context.World, figure, path);

        return Record(context, chosen, score, alternatives, reasons, !carriesOn, path, seen, goal);
    }

    public sealed override void Perform(DecisionContext context, FigureDecision decision, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        var travel = (TravelDecision)decision;
        var figure = context.Figure;

        if (travel.SetOut)
        {
            var goal = GoalOf(context, travel);
            figure.Journey = new Journey(Id, travel.Target, goal, RouteTo(context, goal), logged);
        }

        var journey = figure.Journey!;
        journey.Advance(travel.Path.Count);
        figure.Position = travel.End;
        foreach (var site in travel.Seen)
        {
            figure.Learn(site);
        }

        if (journey.HasArrived)
        {
            figure.Journey = null;
            Arrive(context, journey, logged);
        }
    }

    /// <summary>Where a figure setting out on <paramref name="chosen"/> heads for: by default, the target settlement.</summary>
    protected virtual RegionPosition ChooseGoal(DecisionContext context, ActionOption chosen)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(chosen);
        return context.World.SettlementById(chosen.Target!.Value).Position;
    }

    /// <summary>Where the trip in <paramref name="decision"/> heads for: by default, the target settlement.</summary>
    protected virtual RegionPosition GoalOf(DecisionContext context, TravelDecision decision)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(decision);
        return context.World.SettlementById(decision.Target!.Value).Position;
    }

    /// <summary>The decision record for this month on the road.</summary>
    protected abstract TravelDecision Record(
        DecisionContext context,
        ActionOption chosen,
        double score,
        IReadOnlyList<ConsideredOption> alternatives,
        IReadOnlyList<string> reasons,
        bool setOut,
        IReadOnlyList<RegionPosition> path,
        IReadOnlyList<SiteId> seen,
        RegionPosition goal);

    /// <summary>What happens when the figure reaches the end of <paramref name="journey"/>, in the month decided at <paramref name="logged"/>.</summary>
    protected abstract void Arrive(DecisionContext context, Journey journey, DecisionRef logged);

    /// <summary>The decisions an event at the end of <paramref name="journey"/> cites: the one that began it and the one that finished it.</summary>
    protected static IReadOnlyList<DecisionRef> Cited(Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(journey);
        return journey.StartedBy == logged ? [logged] : [journey.StartedBy, logged];
    }

    // Options are only offered for reachable goals, so a route always exists.
    private static RegionPosition[] RouteTo(DecisionContext context, RegionPosition goal) =>
        [.. context.Travel.Route(context.Figure.Kind, context.Figure.Position, goal)
            ?? throw new InvalidOperationException($"{context.Figure} cannot reach {goal}.")];
}
