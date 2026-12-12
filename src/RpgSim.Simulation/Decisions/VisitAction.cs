using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Decisions;

/// <summary>
/// Travel to a known settlement of one's own people to trade, then head
/// home. It serves gaining wealth, less the farther away the settlement is.
/// On arrival the figure earns a share of the settlement's wealth, and its
/// home earns as much. A figure already out exploring or visiting can turn
/// toward a settlement it has just seen. A settlement abandoned since the
/// figure last heard of it is found empty, and nothing is traded.
/// </summary>
public sealed class VisitAction : TravelAction
{
    /// <summary>How much a trading trip serves gaining wealth.</summary>
    public const double ServesWealth = 1.0;

    /// <summary>The share of the visited settlement's wealth a trading visit earns the figure, and again its home.</summary>
    public const double TradeShareOfWealth = 0.01;

    public override string Id => TravelledToTrade.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Trips.MayTravel(context) || context.Figure.Home is null || !(Trips.IsOutbound(context) || Trips.IsAtHome(context)))
        {
            return [];
        }

        var contributions = Serving(context, Goal.GainWealth, ServesWealth).ToList();
        var settingOut = Trips.SettingOutFactors(context).ToList();
        return Trips.ReachableKin(context).Select(place => new ActionOption(this, place.Site, contributions)
        {
            Factors = [Trips.Distance(context, place.Position), .. settingOut],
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
        return new TravelledToTrade(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, chosen.Target!.Value);
    }

    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var world = context.World;
        var figure = context.Figure;
        var visited = world.SettlementById(journey.Destination!.Value);
        if (visited.IsAbandoned)
        {
            // It was not known to be abandoned when the figure set out; now it has seen the ruins.
            return;
        }

        double gold = visited.Wealth * TradeShareOfWealth;
        figure.Wealth += gold;

        var home = figure.Home is { } homeId ? world.SettlementById(homeId) : null;
        if (home is { IsAbandoned: false })
        {
            home.Wealth += gold;
        }

        world.Events.Add(new FigureTraded(world.Events.NextId, world.Date, [], figure.Id, visited.Id, home?.Id, gold)
        {
            Decisions = Cited(journey, logged),
        });
    }
}
