using RpgSim.World.Figures;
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
/// Later steps add urgency from the situation (hunger, wounds, grudges).
/// </summary>
public static class GoalWeights
{
    /// <summary>The weight of surviving when nothing threatens the figure.</summary>
    public const double CalmSurvival = 0.3;

    /// <summary>The weights of every goal the figure's kind allows, in the kind's order.</summary>
    public static IReadOnlyList<GoalWeight> For(Figure figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        return [.. figure.Kind.Goals.Select(goal => Of(figure, goal))];
    }

    private static GoalWeight Of(Figure figure, Goal goal)
    {
        var p = figure.Personality;
        return goal switch
        {
            Goal.Survive => new GoalWeight(goal, CalmSurvival, "always"),
            Goal.GainWealth => new GoalWeight(goal, p[Trait.Greed] / 100.0, $"greed {p[Trait.Greed]}"),
            Goal.GainGlory => new GoalWeight(
                goal, (p[Trait.Ambition] + p[Trait.Courage]) / 200.0, $"ambition {p[Trait.Ambition]}, courage {p[Trait.Courage]}"),
            Goal.ProtectHome => new GoalWeight(goal, p[Trait.Loyalty] / 100.0, $"loyalty {p[Trait.Loyalty]}"),

            // Revenge only matters once a grudge exists (step 10).
            Goal.TakeRevenge => new GoalWeight(goal, 0.0, "no grudge"),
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
