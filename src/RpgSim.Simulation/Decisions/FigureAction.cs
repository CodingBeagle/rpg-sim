using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>The figure deciding, its world and its dice for this month.</summary>
public sealed record DecisionContext(WorldState World, Figure Figure, IReadOnlyList<GoalWeight> Goals, SeededRandom Dice);

/// <summary>How much an option serves one goal: <c>Weight</c> (how much the figure wants it) times <c>Serves</c>.</summary>
public readonly record struct GoalContribution(GoalWeight Goal, double Serves)
{
    public double Value => Goal.Weight * Serves;
}

/// <summary>
/// One thing a figure could do this month: an action, perhaps aimed at a
/// site, and how much it serves each goal. Its score is the sum of those
/// contributions; the decision phase adds a small random nudge.
/// </summary>
public sealed record ActionOption(FigureAction Action, SiteId? Target, IReadOnlyList<GoalContribution> Contributions)
{
    public double Score => Contributions.Sum(c => c.Value);
}

/// <summary>
/// Something a figure can choose to do, such as stay home or visit a known
/// settlement. Each action is one class: it lists the options it offers a
/// figure this month, turns the chosen one into a typed decision for the log,
/// and carries out one month of it. Kinds list the actions their members can
/// take by <see cref="Id"/>; <see cref="ActionCatalog"/> knows them all.
/// </summary>
public abstract class FigureAction
{
    /// <summary>The id kinds use to allow this action, such as <c>"rest"</c>.</summary>
    public abstract string Id { get; }

    /// <summary>The options this action offers the figure this month, scored. None if it cannot be taken.</summary>
    public abstract IEnumerable<ActionOption> Options(DecisionContext context);

    /// <summary>The decision record for choosing <paramref name="chosen"/>.</summary>
    public abstract FigureDecision ToDecision(
        DecisionContext context, ActionOption chosen, double score, IReadOnlyList<ConsideredOption> alternatives, IReadOnlyList<string> reasons);

    /// <summary>Carries out one month of the decision. Nothing for actions that change nothing.</summary>
    public virtual void Perform(DecisionContext context, FigureDecision decision)
    {
    }

    /// <summary>A contribution of <paramref name="serves"/> to <paramref name="goal"/>, if the figure's kind has that goal.</summary>
    protected static IEnumerable<GoalContribution> Serving(DecisionContext context, Goal goal, double serves)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Goals.Where(g => g.Goal == goal).Select(g => new GoalContribution(g, serves));
    }
}
