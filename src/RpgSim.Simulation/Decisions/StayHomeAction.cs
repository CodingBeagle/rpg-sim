using RpgSim.World.Decisions;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// Stay home for the month and look after one's own. It serves protecting
/// home fully and keeps the figure safe. It is open to any figure with a
/// home who is there, and changes nothing.
/// </summary>
public sealed class StayHomeAction : FigureAction
{
    /// <summary>How much staying home serves surviving: home is safe, but not the only way to live.</summary>
    public const double ServesSurvival = 0.5;

    public override string Id => StayedHome.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Trips.IsAtHome(context) || context.Figure.Home is not { } home)
        {
            return [];
        }

        var contributions = Serving(context, Goal.ProtectHome, 1.0).Concat(Serving(context, Goal.Survive, ServesSurvival)).ToList();
        return [new ActionOption(this, home, contributions)];
    }

    public override FigureDecision ToDecision(
        DecisionContext context, ActionOption chosen, double score, IReadOnlyList<ConsideredOption> alternatives, IReadOnlyList<string> reasons)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(chosen);
        return new StayedHome(context.Figure.Id, context.World.Date, score, alternatives, reasons, chosen.Target!.Value);
    }
}
