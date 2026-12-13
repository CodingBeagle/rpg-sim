using System.Globalization;
using RpgSim.Simulation.Conflict;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// A monster sets out from its lair to raid a settlement it knows of. It
/// serves gaining wealth, the more the richer the monster believes the
/// place to be, a little glory, and revenge if someone it holds a grudge
/// against lives there. Aggression drives it, distance and
/// having just come back hold it back, and so does fear: the chance of
/// losing, felt less the braver the monster is. A badly wounded monster
/// does not raid. On arrival the raid is fought out (see <see cref="Raids"/>).
/// </summary>
public sealed class RaidAction : TravelAction
{
    /// <summary>A settlement believed to hold this much gold or more serves gaining wealth fully.</summary>
    public const double RichSettlementGold = 1500.0;

    /// <summary>How much a raid serves gaining glory.</summary>
    public const double ServesGlory = 0.5;

    public override string Id => TravelledToRaid.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        bool raiding = figure.Journey?.Action == Id;
        if (figure.Health == Health.BadlyWounded || !Trips.MayTravel(context) || figure.Home is null || !(raiding || Trips.IsAtHome(context)))
        {
            return [];
        }

        double strength = Combat.FigureStrength(figure);
        var aggression = new ScoreFactor(
            figure.Personality[Trait.Aggression] / 100.0, $"aggression {figure.Personality[Trait.Aggression]}");
        var settingOut = Trips.SettingOutFactors(context).ToList();
        return context.KnownPlaces
            .Where(place => place.Position != figure.Position && context.Travel.CanReach(figure.Kind, figure.Position, place.Position))
            .Select(place =>
            {
                // Fear is judged on what the figure believes of the place.
                double win = Combat.WinChance(strength, Combat.SettlementStrength(place.Population, context.World.SettlementById(place.Site).People));
                List<GoalContribution> contributions =
                [
                    .. Serving(context, Goal.GainWealth, Math.Min(1.0, place.Wealth / RichSettlementGold)),
                    .. Serving(context, Goal.GainGlory, ServesGlory),
                    .. Serving(context, Goal.TakeRevenge, Revenge(context, place.Site)),
                ];
                return new ActionOption(this, place.Site, contributions)
                {
                    Factors = [aggression, Trips.Distance(context, place.Position), Fear(figure, win), .. settingOut],
                };
            });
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
        return new TravelledToRaid(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, chosen.Target!.Value);
    }

    // A settlement abandoned since the monster last saw it is found in ruins, and nothing happens.
    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var victim = context.World.SettlementById(journey.Destination!.Value);
        if (!victim.IsAbandoned)
        {
            Raids.Resolve(context.World, context.Figure, victim, context.Dice.NextDouble(), Cited(journey, logged), context.Dice);
        }
    }

    // Revenge on a settlement where someone the figure holds a grudge
    // against lives, as strong as that grudge relative to its strongest.
    private static double Revenge(DecisionContext context, SiteId settlement)
    {
        var world = context.World;
        var strongest = GoalWeights.StrongestGrudge(world, context.Figure);
        if (strongest is null)
        {
            return 0.0;
        }

        var here = context.Figure.Grudges
            .Where(g => world.FigureById(g.Against) is { IsAlive: true } target && target.Home == settlement)
            .Select(g => g.Strength)
            .DefaultIfEmpty(0)
            .Max();
        return (double)here / strongest.Strength;
    }

    // Fear of losing, felt less the braver the figure: 1 − (1 − courage)(1 − win chance).
    private static ScoreFactor Fear(Figure figure, double winChance)
    {
        double courage = figure.Personality[Trait.Courage] / 100.0;
        double factor = 1.0 - ((1.0 - courage) * (1.0 - winChance));
        return new ScoreFactor(factor, string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(winChance * 100.0)}% sure to win"));
    }
}
