using System.Globalization;
using RpgSim.Simulation.Conflict;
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
/// Set out from home with a hunting party to kill a monster in a lair the
/// figure knows of. It serves taking revenge on a monster the figure holds a
/// grudge against, gaining glory, and gaining wealth from the believed
/// hoard. Distance, family at home and fear hold it back: fear is the
/// chance of losing, judged on the party the figure would lead and the
/// monster's health as last heard, softened by courage squared.
/// Named figures at home with a grudge against the same monster come along.
/// At the lair the party fights if the monster is home, waits a few months
/// if it is away, and turns back if the lair is empty.
/// </summary>
public sealed class HuntAction : TravelAction
{
    /// <summary>How much a hunt serves gaining glory: nothing is more glorious.</summary>
    public const double ServesGlory = 1.0;

    /// <summary>A hoard believed to hold this much gold or more serves gaining wealth fully.</summary>
    public const double RichHoardGold = 2000.0;

    /// <summary>A monster heard to be wounded within this many months is believed still wounded.</summary>
    public const int MonthsWoundsAreBelieved = 12;

    public override string Id => TravelledToHunt.ActionId;

    public override IEnumerable<ActionOption> Options(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var world = context.World;
        var figure = context.Figure;
        bool hunting = figure.Journey?.Action == Id;
        if (figure.Following is not null
            || !Trips.MayTravel(context)
            || figure.Home is not { } homeId
            || world.SiteById(homeId) is not Settlement home
            || !(hunting || Trips.IsAtHome(context)))
        {
            return [];
        }

        var strongest = GoalWeights.StrongestGrudge(world, figure);
        var settingOut = Trips.SettingOutFactors(context).ToList();
        var party = PartyFor(world, figure, home);
        var options = new List<ActionOption>();
        foreach (var place in Beliefs.KnownLairs(world, figure))
        {
            if (!context.Travel.CanReach(figure.Kind, figure.Position, place.Position))
            {
                continue;
            }

            var quarry = world.FigureById(world.LairById(place.Site).Owner);
            var grudge = GrudgeAgainst(world, figure, quarry.Id);
            List<GoalContribution> contributions =
            [
                .. grudge is not null && strongest is not null
                    ? Serving(context, Goal.TakeRevenge, (double)grudge.Strength / strongest.Strength)
                    : [],
                .. Serving(context, Goal.GainGlory, ServesGlory),
                .. Serving(context, Goal.GainWealth, Math.Min(1.0, place.Wealth / RichHoardGold)),
            ];

            double win = Combat.WinChance(
                Hunts.PartyStrength([figure, .. party.Where(f => GrudgeAgainst(world, f, quarry.Id) is not null)], Hunts.Followers(home), home.People),
                Hunts.MonsterStrength(quarry.Kind, BelievedHealth(world, figure, quarry)));
            options.Add(new ActionOption(this, place.Site, contributions)
            {
                Factors = [Trips.Distance(context, place.Position), Fear(figure, win), .. settingOut],
            });
        }

        return options;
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

        var lair = context.World.LairById(chosen.Target!.Value);
        var grudge = GrudgeAgainst(context.World, context.Figure, lair.Owner);
        return new TravelledToHunt(
            context.Figure.Id, context.World.Date, score, alternatives, reasons, setOut, context.Figure.Position, path, seen, lair.Id, lair.Owner)
        {
            Causes = grudge is not null ? [grudge.Cause] : [],
        };
    }

    // On setting out, the named figures at home who hold a grudge against the
    // same monster join; every month, the party moves with the hunter and
    // each member's log records that it went along.
    protected override void AfterMove(DecisionContext context, TravelDecision decision)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(decision);

        var world = context.World;
        var hunter = context.Figure;
        var hunt = (TravelledToHunt)decision;
        if (hunt.SetOut && hunter.Home is { } homeId && world.SiteById(homeId) is Settlement home)
        {
            Hunts.Disband(world, hunter);
            foreach (var joiner in PartyFor(world, hunter, home).Where(f => GrudgeAgainst(world, f, hunt.Quarry) is not null))
            {
                joiner.Following = hunter.Id;
            }
        }

        foreach (var companion in Hunts.Companions(world, hunter))
        {
            companion.Position = hunter.Position;
            if (!DecidedThisMonth(world, companion))
            {
                companion.Decisions.Record(new FollowedHunt(
                    companion.Id, world.Date, [$"following {hunter.Name}"], hunter.Id, hunt.Lair, hunter.Position));
            }
        }
    }

    protected override void Arrive(DecisionContext context, Journey journey, DecisionRef logged)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(journey);

        var world = context.World;
        var hunter = context.Figure;
        var lair = world.LairById(journey.Destination!.Value);
        var quarry = world.FigureById(lair.Owner);

        if (lair.IsLeft || quarry.DeathEvent is not null)
        {
            // Nobody lives here any more: the hunter learns why and turns back.
            Beliefs.SeesLair(world, hunter, lair);
            if ((lair.LeftBy ?? quarry.DeathEvent) is { } gone)
            {
                var news = world.Events[gone];
                hunter.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, Salience.Of(news, world), gone, news.Date));
            }

            Hunts.Disband(world, hunter);
            return;
        }

        if (quarry.Position == lair.Position)
        {
            Hunts.Resolve(world, hunter, lair, context.Dice.NextDouble(), Cited(journey, logged), context.Dice);
            return;
        }

        // The monster is out: wait for it, a few months at most.
        journey.WaitingSince ??= world.Date;
        if (world.Date.MonthsSinceStart - journey.WaitingSince.Value.MonthsSinceStart < Hunts.MonthsToWait)
        {
            hunter.Journey = journey;
        }
        else
        {
            Hunts.Disband(world, hunter);
        }
    }

    /// <summary>Whether <paramref name="figure"/> already has a decision for this month.</summary>
    public static bool DecidedThisMonth(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        return figure.Decisions.Entries.Count > 0 && figure.Decisions.Entries[^1].Until == world.Date;
    }

    // The named figures at home who could come along: free, grown, able to
    // travel and not leading the place.
    private static List<Figure> PartyFor(WorldState world, Figure hunter, Settlement home) =>
        [.. home.Residents
            .Select(world.FigureById)
            .Where(f => f.Id != hunter.Id
                && f.IsAlive
                && f.IsAdult(world.Date)
                && f.Position == home.Position
                && f.Journey is null
                && f.Following is null
                && f.Id != home.LeaderId
                && f.AgeInYears(world.Date) < f.Kind.LifespanYears.Min * Trips.TravellingShareOfLifespan)
            .OrderBy(f => f.Id.Value)];

    private static Grudge? GrudgeAgainst(WorldState world, Figure figure, FigureId quarry) =>
        world.FigureById(quarry).IsAlive ? figure.Grudges.Where(g => g.Against == quarry).MaxBy(g => g.Strength) : null;

    // The monster's health as last heard: from the freshest raid or hunt the
    // figure knows of from the last year; otherwise it is believed healthy.
    private static Health BelievedHealth(WorldState world, Figure figure, Figure quarry)
    {
        var health = Health.Healthy;
        var heardOn = GameDate.Start;
        bool heard = false;
        foreach (var fact in Beliefs.KnownEvents(world, figure))
        {
            var news = world.Events[fact.Event];
            if (world.Date.MonthsSinceStart - news.Date.MonthsSinceStart > MonthsWoundsAreBelieved || (heard && !heardOn.IsBefore(news.Date)))
            {
                continue;
            }

            (bool about, Health after) = news switch
            {
                SettlementRaided raid when raid.Raider == quarry.Id => (true, raid.RaiderHealth),
                LairAttacked attack when attack.Monster == quarry.Id => (true, attack.MonsterHealth),
                _ => (false, Health.Healthy),
            };
            if (about)
            {
                health = after;
                heardOn = news.Date;
                heard = true;
            }
        }

        return health;
    }

    // Fear of losing: win chance + courage² × (1 − win chance). Hopeless odds
    // deter all but the bravest; good odds draw even the timid.
    private static ScoreFactor Fear(Figure figure, double winChance)
    {
        double courage = figure.Personality[Trait.Courage] / 100.0;
        double factor = winChance + (courage * courage * (1.0 - winChance));
        return new ScoreFactor(factor, string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(winChance * 100.0)}% sure to win"));
    }
}
