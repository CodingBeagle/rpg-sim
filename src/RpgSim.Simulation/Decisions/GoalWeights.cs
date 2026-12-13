using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Decisions;

/// <summary>How much a figure wants one goal right now, and the trait or situation that says so.</summary>
/// <param name="Goal">The goal.</param>
/// <param name="Weight">From 0 (not at all) to 1 (above all else).</param>
/// <param name="Because">What sets the weight, for the decision's reasons, such as "loyalty 82".</param>
public readonly record struct GoalWeight(Goal Goal, double Weight, string Because);

/// <summary>
/// How much a figure wants each goal its kind allows. Personality sets the
/// base: greed drives gaining wealth, ambition and courage drive gaining
/// glory, loyalty drives protecting home, and everyone wants to survive.
/// Taking revenge is wanted as strongly as the figure's strongest grudge
/// against someone still alive. Later steps add urgency from the situation
/// (hunger, wounds).
/// </summary>
public static class GoalWeights
{
    /// <summary>The weight of surviving when nothing threatens the figure.</summary>
    public const double CalmSurvival = 0.3;

    /// <summary>The weights of every goal the figure's kind allows, in the kind's order.</summary>
    public static IReadOnlyList<GoalWeight> For(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        return [.. figure.Kind.Goals.Select(goal => Of(world, figure, goal))];
    }

    /// <summary>The figure's strongest grudge against someone still alive (the first, on a tie), or null if it holds none.</summary>
    public static Grudge? StrongestGrudge(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);

        Grudge? strongest = null;
        foreach (var grudge in figure.Grudges)
        {
            if (world.FigureById(grudge.Against).IsAlive && (strongest is null || grudge.Strength > strongest.Strength))
            {
                strongest = grudge;
            }
        }

        return strongest;
    }

    private static GoalWeight Of(WorldState world, Figure figure, Goal goal)
    {
        var p = figure.Personality;
        return goal switch
        {
            Goal.Survive => new GoalWeight(goal, CalmSurvival, "always"),
            Goal.GainWealth => new GoalWeight(goal, p[Trait.Greed] / 100.0, $"greed {p[Trait.Greed]}"),
            Goal.GainGlory => new GoalWeight(
                goal, (p[Trait.Ambition] + p[Trait.Courage]) / 200.0, $"ambition {p[Trait.Ambition]}, courage {p[Trait.Courage]}"),
            Goal.ProtectHome => new GoalWeight(goal, p[Trait.Loyalty] / 100.0, $"loyalty {p[Trait.Loyalty]}"),

            Goal.TakeRevenge => StrongestGrudge(world, figure) is { } grudge
                ? new GoalWeight(goal, grudge.Strength / 100.0, $"grudge against {world.FigureById(grudge.Against).Name}, {grudge.Strength}")
                : new GoalWeight(goal, 0.0, "no grudge"),
            _ => new GoalWeight(goal, 0.0, "unknown goal"),
        };
    }

    /// <summary>How a goal reads in a reason, such as "protect home".</summary>
    public static string Phrase(Goal goal) => goal switch
    {
        Goal.Survive => "survive",
        Goal.GainWealth => "gain wealth",
        Goal.GainGlory => "gain glory",
        Goal.ProtectHome => "protect home",
        Goal.TakeRevenge => "take revenge",
        _ => goal.ToString(),
    };
}
