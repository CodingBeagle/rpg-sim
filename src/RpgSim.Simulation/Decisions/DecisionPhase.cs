using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// The monthly decision phase: every living adult figure lists the options
/// its kind's actions offer, scores them by how well they serve its goals,
/// picks the best (with a small random nudge so similar figures differ),
/// records the decision with its reasons, and carries out one month of it.
/// Carrying on the trip it is on earns a bonus, so figures see plans
/// through; a trip whose destination is gone is dropped first.
/// </summary>
public static class DecisionPhase
{
    /// <summary>The largest random nudge added to a score.</summary>
    public const double Nudge = 0.05;

    /// <summary>How many passed-over options a decision keeps.</summary>
    public const int AlternativesKept = 2;

    /// <summary>How many goal reasons a decision keeps.</summary>
    public const int ReasonsKept = 2;

    /// <summary>How many of the strongest holding-back factors a decision keeps among its reasons.</summary>
    public const int FactorsKept = 2;

    /// <summary>Added to the score of carrying on the current trip.</summary>
    public const double CommitmentBonus = 0.15;

    /// <summary>The reason given for the commitment bonus.</summary>
    public const string CommitmentReason = "already on the way";

    /// <summary>Runs one month of decisions, figure by figure in id order.</summary>
    public static void Run(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);

        // A snapshot: figures who appear this month (such as survivors of a
        // raid) decide from next month; those killed this month are skipped.
        // Figures in a hunting party are moved by their hunter; any whose
        // party broke up this month decide after everyone else.
        var following = new List<Figure>();
        foreach (var figure in world.Figures.ToList())
        {
            if (!figure.IsAlive || !figure.IsAdult(world.Date))
            {
                continue;
            }

            if (figure.Following is not null)
            {
                following.Add(figure);
                continue;
            }

            // Each figure's dice depend only on its id and the month.
            var dice = random.Fork(StableHash.Combine((ulong)figure.Id.Value, (ulong)world.Date.MonthsSinceStart));
            Decide(world, figure, dice);
        }

        foreach (var figure in following)
        {
            if (figure.Following is { } leader && world.FigureById(leader) is { IsAlive: true, Journey.Action: TravelledToHunt.ActionId })
            {
                continue;
            }

            figure.Following = null;
            if (figure.IsAlive && !HuntAction.DecidedThisMonth(world, figure))
            {
                Decide(world, figure, random.Fork(StableHash.Combine((ulong)figure.Id.Value, (ulong)world.Date.MonthsSinceStart)));
            }
        }
    }

    /// <summary>Makes, records and carries out one figure's decision for this month. Returns it, or null if no action was open.</summary>
    public static FigureDecision? Decide(WorldState world, Figure figure, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(dice);

        DropTripIfPointless(world, figure);
        var context = new DecisionContext(world, figure, GoalWeights.For(world, figure), dice);
        var scored = figure.Kind.Actions
            .Select(ActionCatalog.Find)
            .OfType<FigureAction>()
            .SelectMany(action => action.Options(context))
            .Select(option => CarriesOn(figure, option) ? option with { Commitment = CommitmentBonus } : option)
            .Select(option => (Option: option, Score: option.Score + (dice.NextDouble() * Nudge)))
            .ToList();
        if (scored.Count == 0)
        {
            return null;
        }

        // Highest score wins; on an exact tie the option offered first wins.
        int best = 0;
        for (int i = 1; i < scored.Count; i++)
        {
            if (scored[i].Score > scored[best].Score)
            {
                best = i;
            }
        }

        var chosen = scored[best];
        var alternatives = scored
            .Where((_, i) => i != best)
            .OrderByDescending(s => s.Score)
            .Take(AlternativesKept)
            .Select(s => new ConsideredOption(s.Option.Action.Id, s.Option.Target, Round(s.Score)))
            .ToList();

        var decision = chosen.Option.Action.ToDecision(context, chosen.Option, Round(chosen.Score), alternatives, Reasons(chosen.Option));
        var logged = figure.Decisions.Record(decision);
        chosen.Option.Action.Perform(context, decision, logged);
        return decision;
    }

    // Rethinking: a trip to a settlement the figure has heard was abandoned,
    // or home to a home it no longer has, is given up before deciding.
    private static void DropTripIfPointless(WorldState world, Figure figure)
    {
        if (figure.Journey is not { } journey)
        {
            return;
        }

        bool destinationGone = journey.Destination is { } destination
            && journey.Action != TravelledHome.ActionId
            && Beliefs.BelievesAbandoned(world, figure, destination);
        bool homeChanged = journey.Action == TravelledHome.ActionId && journey.Destination != figure.Home;
        if (destinationGone || homeChanged)
        {
            TravelAction.EndJourney(figure);
        }
    }

    private static bool CarriesOn(Figure figure, ActionOption option) =>
        figure.Journey is { } journey && journey.Action == option.Action.Id && journey.Destination == option.Target;

    // The goals that contributed most, such as "protect home (loyalty 82)",
    // then the commitment bonus, then what held the choice back most.
    private static List<string> Reasons(ActionOption option)
    {
        var goals = option.Contributions
            .Where(c => c.Value > 0.0)
            .OrderByDescending(c => c.Value)
            .Take(ReasonsKept)
            .Select(c => $"{GoalWeights.Phrase(c.Goal.Goal)} ({c.Goal.Because})");
        var commitment = option.Commitment > 0.0 ? [CommitmentReason] : Array.Empty<string>();
        var holding = option.Factors
            .Where(f => f.Factor < 1.0)
            .OrderBy(f => f.Factor)
            .Take(FactorsKept)
            .Select(f => f.Because);
        return [.. goals, .. commitment, .. holding];
    }

    private static double Round(double score) => Math.Round(score * 100.0) / 100.0;
}
