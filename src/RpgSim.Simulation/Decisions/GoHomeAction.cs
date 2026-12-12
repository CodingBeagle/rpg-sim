using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// Head back home from wherever the figure is: after a trip ends, or
/// turning back halfway. Home calls the way staying home does: it serves
/// protecting home and safety. Open to any figure away from its home.
/// </summary>
public sealed class GoHomeAction : TravelAction
{
    public override string Id => TravelledHome.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Figure.Home is not { } home || Trips.IsAtHome(context))
        {
            return [];
        }

        var contributions = Serving(context, Goal.ProtectHome, 1.0).Concat(Serving(context, Goal.Survive, StayHomeAction.ServesSurvival)).ToList();
        return [new ActionOption(this, home, contributions)];
    }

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
        ArgumentNullException.ThrowIfNull(chosen);
        return new TravelledHome(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, chosen.Target!.Value);
    }

    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var world = context.World;
        var figure = context.Figure;
        figure.CameHome = world.Date;
        world.Events.Add(new FigureReturned(world.Events.NextId, world.Date, [], figure.Id, journey.Destination!.Value)
        {
            Decisions = Cited(journey, logged),
        });
    }
}
