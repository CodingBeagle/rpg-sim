using RpgSim.Simulation.History;
using RpgSim.Simulation.Knowledge;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// Leave home for good and travel to live in another known settlement of
/// one's own people. Only figures without a partner may, and not leaders.
/// A richer settlement (more wealth per head) serves gaining wealth, and a
/// bigger one serves gaining glory, by how much better it is than home;
/// loyalty to the old home and distance hold it back. A figure with no home
/// at all looks for one this way, and any settlement serves it.
/// </summary>
public sealed class MoveHomeAction : TravelAction
{
    /// <summary>How much any settlement serves each goal (and survival) for a figure with no home.</summary>
    public const double ServesHomeless = 0.5;

    public override string Id => TravelledToSettle.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var figure = context.Figure;
        bool homeless = figure.Home is null;
        if (!Trips.MayTravel(context)
            || FigurePhase.LivingPartner(context.World, figure) is not null
            || !(homeless || Trips.IsOutbound(context) || Trips.IsAtHome(context)))
        {
            return [];
        }

        var holding = Trips.SettingOutFactors(context).ToList();
        var home = homeless ? null : context.World.SettlementById(figure.Home!.Value);
        if (!homeless)
        {
            int loyalty = figure.Personality[Trait.Loyalty];
            holding.Add(new ScoreFactor(1.0 - (loyalty / 100.0), $"loyalty {loyalty}"));
        }

        return Trips.ReachableKin(context)
            .Select(place => new ActionOption(this, place.Site, Contributions(context, home, place))
            {
                Factors = [Trips.Distance(context, place.Position), .. holding],
            })
            .Where(option => option.Contributions.Any(c => c.Value > 0.0));
    }

    // How much better the place is believed to be than home: richer serves wealth, bigger serves glory, each at most fully.
    private static List<GoalContribution> Contributions(DecisionContext context, Settlement? home, PlaceFact place)
    {
        if (home is null)
        {
            return [.. Serving(context, Goal.Survive, ServesHomeless)
                .Concat(Serving(context, Goal.GainWealth, ServesHomeless))
                .Concat(Serving(context, Goal.GainGlory, ServesHomeless))];
        }

        double richer = Better(place.Wealth / Math.Max(1, place.Population), WealthPerHead(home));
        double bigger = Better(place.Population, home.Population);
        return [.. Serving(context, Goal.GainWealth, richer).Concat(Serving(context, Goal.GainGlory, bigger))];
    }

    // 0 when no better, 1 when twice as good or more.
    private static double Better(double there, double here) => here <= 0.0 ? 1.0 : Math.Clamp((there / here) - 1.0, 0.0, 1.0);

    private static double WealthPerHead(Settlement settlement) => settlement.Wealth / Math.Max(1, settlement.Population);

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
        return new TravelledToSettle(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, chosen.Target!.Value);
    }

    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var world = context.World;
        var figure = context.Figure;
        var newHome = world.SettlementById(journey.Destination!.Value);
        if (newHome.IsAbandoned)
        {
            // Abandoned since the figure last heard of it: it has seen the ruins, and stays as it was.
            return;
        }

        var moved = world.Events.Add(new FigureMoved(world.Events.NextId, world.Date, [], figure.Id, figure.Home, newHome.Id)
        {
            Decisions = Cited(journey, logged),
        });

        var oldHome = figure.Home is { } oldId ? world.SettlementById(oldId) : null;
        oldHome?.RemoveResident(figure.Id, moved.Id);

        figure.Home = newHome.Id;
        figure.CameHome = world.Date;
        Beliefs.PinHome(world, figure, newHome, oldHome);
        newHome.AddResident(figure.Id);
    }
}
