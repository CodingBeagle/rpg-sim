using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.Simulation.Travel;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>The figure deciding, its world and its dice for this month.</summary>
public sealed record DecisionContext(WorldState World, Figure Figure, IReadOnlyList<GoalWeight> Goals, SeededRandom Dice)
{
    private IReadOnlyList<PlaceFact>? _knownPlaces;

    /// <summary>How figures get around this world's map.</summary>
    public TravelMap Travel { get; } = TravelMap.For(World.Map);

    /// <summary>The places the figure believes stand this month (see <see cref="Beliefs.KnownPlaces"/>), worked out once.</summary>
    public IReadOnlyList<PlaceFact> KnownPlaces => _knownPlaces ??= Beliefs.KnownPlaces(World, Figure);
}

/// <summary>How much an option serves one goal: <c>Weight</c> (how much the figure wants it) times <c>Serves</c>.</summary>
public readonly record struct GoalContribution(GoalWeight Goal, double Serves)
{
    public double Value => Goal.Weight * Serves;
}

/// <summary>
/// Something that makes an option less (or more) attractive regardless of
/// which goal it serves, such as distance or family at home: the option's
/// score is multiplied by <c>Factor</c>.
/// </summary>
/// <param name="Factor">What the score is multiplied by, such as 0.5.</param>
/// <param name="Because">Why, for the decision's reasons, such as "partner at home".</param>
public readonly record struct ScoreFactor(double Factor, string Because);

/// <summary>
/// One thing a figure could do this month: an action, perhaps aimed at a
/// site, how much it serves each goal, and what makes it less attractive.
/// Its score is the sum of the contributions times every factor, plus a
/// bonus when it carries on what the figure is already doing; the decision
/// phase adds a small random nudge.
/// </summary>
public sealed record ActionOption(FigureAction Action, SiteId? Target, IReadOnlyList<GoalContribution> Contributions)
{
    /// <summary>Multipliers on the score, such as distance. None by default.</summary>
    public IReadOnlyList<ScoreFactor> Factors { get; init; } = [];

    /// <summary>Added for carrying on the figure's current trip, so it does not dither. Set by the decision phase.</summary>
    public double Commitment { get; init; }

    public double Score => (Contributions.Sum(c => c.Value) * Factors.Aggregate(1.0, (product, f) => product * f.Factor)) + Commitment;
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

    /// <summary>
    /// Carries out one month of the decision, which is already in the
    /// figure's log at <paramref name="logged"/> for events to cite. Nothing
    /// for actions that change nothing.
    /// </summary>
    public virtual void Perform(DecisionContext context, FigureDecision decision, DecisionRef logged)
    {
    }

    /// <summary>A contribution of <paramref name="serves"/> to <paramref name="goal"/>, if the figure's kind has that goal.</summary>
    protected static IEnumerable<GoalContribution> Serving(DecisionContext context, Goal goal, double serves)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Goals.Where(g => g.Goal == goal).Select(g => new GoalContribution(g, serves));
    }
}
