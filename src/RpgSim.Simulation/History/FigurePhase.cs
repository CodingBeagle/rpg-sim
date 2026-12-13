using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.History;

/// <summary>
/// The monthly phase for named figures, run after the settlement phase:
/// figures die of old age, heal, leave abandoned settlements, settlements fill
/// empty leaderships and gain notables, and once a year figures make
/// friends, find partners and have children.
/// </summary>
public static class FigurePhase
{
    /// <summary>A settlement keeps gaining notables until it has this many adult figures besides its leader.</summary>
    public const int WantedNotables = 2;

    /// <summary>Monthly chance that a settlement short of notables sees one rise.</summary>
    public const double NotableChancePerMonth = 0.02;

    /// <summary>Yearly chance that two figures become friends, when both are as sociable as can be. Scaled down by their sociability.</summary>
    public const double FriendshipChancePerYear = 0.08;

    /// <summary>A figure has at most this many close friends.</summary>
    public const int MaximumFriends = 3;

    /// <summary>Yearly chance that two unsociable adults become partners.</summary>
    public const double PartnerChanceAtLeastPerYear = 0.03;

    /// <summary>Extra yearly partner chance for two adults as sociable as can be (so at most 15% a year).</summary>
    public const double PartnerChanceFromSociabilityPerYear = 0.12;

    /// <summary>Yearly chance that a couple has a child.</summary>
    public const double ChildChancePerYear = 0.25;

    /// <summary>Couples have children only while both are younger than this share of their kind's shortest lifespan.</summary>
    public const double FertileShareOfLifespan = 0.8;

    /// <summary>A couple has at most this many children together.</summary>
    public const int MaximumChildrenPerCouple = 4;

    /// <summary>No children are born as figures in a settlement with this many living figures or more.</summary>
    public const int MaximumFiguresPerSettlement = 8;

    /// <summary>A wound heals one step (badly wounded to wounded, wounded to healthy) after this many months.</summary>
    public const int MonthsToHealOneStep = 6;

    /// <summary>Runs one month for every figure and settlement.</summary>
    public static void Run(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);

        var living = world.Figures.Where(f => f.IsAlive).ToList();
        DieOfOldAge(world, living);
        Heal(world, living);
        LeaveAbandonedHomes(world, living);

        bool newYear = world.Date.Month == 1;
        foreach (var settlement in world.Settlements.Where(s => !s.IsAbandoned).ToList())
        {
            // Each settlement's dice depend only on its id and the month.
            var dice = random.Fork(StableHash.Combine((ulong)settlement.Id.Value, (ulong)world.Date.MonthsSinceStart));
            FillLeadership(world, settlement, dice);
            MaybeRaiseNotable(world, settlement, dice);
            if (newYear)
            {
                MakeFriends(world, settlement, dice);
                FormCouples(world, settlement, dice);
                HaveChildren(world, settlement, dice);
            }
        }
    }

    /// <summary>Whether the two figures are close family: partners, parent and child, or siblings.</summary>
    public static bool AreFamily(Figure first, Figure second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        bool tied = first.Relationships.Any(r => r.Other == second.Id && r.Type != RelationshipType.Friend);
        bool siblings = first.Related(RelationshipType.Parent).Intersect(second.Related(RelationshipType.Parent)).Any();
        return tied || siblings;
    }

    /// <summary>The figure's partner if it is still alive, else null.</summary>
    public static Figure? LivingPartner(WorldState world, Figure figure)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(figure);
        return figure.Related(RelationshipType.Partner).Select(world.FigureById).LastOrDefault(partner => partner.IsAlive);
    }

    private static void DieOfOldAge(WorldState world, List<Figure> living)
    {
        foreach (var figure in living)
        {
            int ageMonths = world.Date.MonthsSinceStart - figure.Born.MonthsSinceStart;
            if (ageMonths < figure.LifespanMonths)
            {
                continue;
            }

            figure.Died = world.Date;
            var died = world.Events.Add(new FigureDied(
                world.Events.NextId, world.Date, [], figure.Id, figure.Home, figure.AgeInYears(world.Date)));
            figure.DeathEvent = died.Id;
            if (figure.Home is { } home && world.SiteById(home) is Settlement settlement)
            {
                settlement.RemoveResident(figure.Id, died.Id);
            }
        }
    }

    // Wounds heal one step every few months: badly wounded to wounded, wounded to healthy.
    private static void Heal(WorldState world, List<Figure> living)
    {
        foreach (var figure in living.Where(f => f.IsAlive && f.Health != Health.Healthy && f.HealthSince is not null))
        {
            if (world.Date.MonthsSinceStart - figure.HealthSince!.Value.MonthsSinceStart >= MonthsToHealOneStep)
            {
                figure.Health = figure.Health == Health.BadlyWounded ? Health.Wounded : Health.Healthy;
                figure.HealthSince = world.Date;
            }
        }
    }

    // Figures of a settlement abandoned this month move to a living trade
    // partner, the first one it began trading with, or become homeless.
    // Those at home go with the others at once; those away on a trip only
    // have a new home to head back to.
    private static void LeaveAbandonedHomes(WorldState world, List<Figure> living)
    {
        foreach (var figure in living.Where(f => f.IsAlive && f.Home is { } home && world.SiteById(home) is Settlement { IsAbandoned: true }))
        {
            var home = world.SettlementById(figure.Home!.Value);
            var destination = home.TradePartners.Select(world.SettlementById).FirstOrDefault(s => !s.IsAbandoned);

            home.RemoveResident(figure.Id, home.AbandonedBy!.Value);
            if (destination is not null && figure.Position == home.Position)
            {
                figure.Position = destination.Position;
            }

            figure.Home = destination?.Id;
            destination?.AddResident(figure.Id);
            if (destination is not null)
            {
                Beliefs.PinHome(world, figure, destination, home);
            }
            world.Events.Add(new FigureMoved(
                world.Events.NextId, world.Date, [home.AbandonedBy.Value], figure.Id, home.Id, destination?.Id));
        }
    }

    // Successor rules, in order: the last leader's eldest adult child living
    // here, then their surviving partner, then the most ambitious and loyal
    // adult figure here, then someone who rises from the people.
    private static void FillLeadership(WorldState world, Settlement settlement, SeededRandom dice)
    {
        if (settlement.LeaderId is not null || settlement.LeadershipOpenedBy is not { } openedBy)
        {
            return;
        }

        var adults = Adults(world, settlement);
        var former = settlement.FormerLeaderId is { } formerId ? world.FigureById(formerId) : null;
        List<EventId> causes = [openedBy];

        Figure? successor = null;
        var how = Succession.First;
        if (former is not null)
        {
            successor = adults
                .Where(f => f.IsRelatedTo(former.Id) && f.Related(RelationshipType.Parent).Contains(former.Id))
                .OrderBy(f => f.Born.MonthsSinceStart).ThenBy(f => f.Id.Value)
                .FirstOrDefault();
            how = Succession.Child;

            if (successor is null)
            {
                successor = adults.LastOrDefault(f => former.Related(RelationshipType.Partner).Contains(f.Id));
                how = Succession.Partner;
            }

            if (successor is null)
            {
                successor = adults
                    .OrderByDescending(f => f.Personality[Trait.Ambition] + f.Personality[Trait.Loyalty])
                    .ThenBy(f => f.Id.Value)
                    .FirstOrDefault();
                how = Succession.Chosen;
            }

            if (successor is null)
            {
                how = Succession.Risen;
            }
        }

        if (successor is null)
        {
            var (risen, emerged) = FigureCreation.Emerge(world, settlement, [openedBy], dice);
            successor = risen;
            causes.Add(emerged.Id);
        }

        settlement.SetLeader(successor.Id);
        world.Events.Add(new BecameLeader(
            world.Events.NextId, world.Date, causes, successor.Id, settlement.Id, former?.Id, how));
    }

    private static void MaybeRaiseNotable(WorldState world, Settlement settlement, SeededRandom dice)
    {
        int notables = Adults(world, settlement).Count(f => f.Id != settlement.LeaderId);
        if (notables < WantedNotables && dice.Chance(NotableChancePerMonth))
        {
            FigureCreation.Emerge(world, settlement, [], dice);
        }
    }

    private static void MakeFriends(WorldState world, Settlement settlement, SeededRandom dice)
    {
        var adults = Adults(world, settlement);
        foreach (var (first, second) in Pairs(adults))
        {
            if (first.Related(RelationshipType.Friend).Contains(second.Id)
                || AreFamily(first, second)
                || LivingFriends(world, first) >= MaximumFriends
                || LivingFriends(world, second) >= MaximumFriends)
            {
                continue;
            }

            double sociability = (first.Personality[Trait.Sociability] + second.Personality[Trait.Sociability]) / 200.0;
            if (dice.Chance(FriendshipChancePerYear * sociability))
            {
                Figure.Link(first, RelationshipType.Friend, second, RelationshipType.Friend);
                world.Events.Add(new FriendshipFormed(world.Events.NextId, world.Date, [], first.Id, second.Id, settlement.Id));
            }
        }
    }

    private static void FormCouples(WorldState world, Settlement settlement, SeededRandom dice)
    {
        var single = Adults(world, settlement).Where(f => LivingPartner(world, f) is null).ToList();
        foreach (var (first, second) in Pairs(single))
        {
            if (first.Sex == second.Sex
                || AreFamily(first, second)
                || LivingPartner(world, first) is not null
                || LivingPartner(world, second) is not null)
            {
                continue;
            }

            double sociability = (first.Personality[Trait.Sociability] + second.Personality[Trait.Sociability]) / 200.0;
            if (dice.Chance(PartnerChanceAtLeastPerYear + (PartnerChanceFromSociabilityPerYear * sociability)))
            {
                Figure.Link(first, RelationshipType.Partner, second, RelationshipType.Partner);
                world.Events.Add(new PartnersJoined(world.Events.NextId, world.Date, [], first.Id, second.Id, settlement.Id));
            }
        }
    }

    private static void HaveChildren(WorldState world, Settlement settlement, SeededRandom dice)
    {
        var mothers = Adults(world, settlement).Where(f => f.Sex == Sex.Female).ToList();
        foreach (var mother in mothers)
        {
            if (settlement.Residents.Count >= MaximumFiguresPerSettlement
                || LivingPartner(world, mother) is not { } father
                || father.Home != settlement.Id
                || !IsFertile(world, mother)
                || !IsFertile(world, father)
                || ChildrenTogether(mother, father) >= MaximumChildrenPerCouple
                || !dice.Chance(ChildChancePerYear))
            {
                continue;
            }

            FigureCreation.Birth(world, settlement, mother, father, dice);
        }
    }

    private static bool IsFertile(WorldState world, Figure figure) =>
        figure.AgeInYears(world.Date) < figure.Kind.LifespanYears.Min * FertileShareOfLifespan;

    private static int ChildrenTogether(Figure mother, Figure father) =>
        mother.Related(RelationshipType.Child).Intersect(father.Related(RelationshipType.Child)).Count();

    private static int LivingFriends(WorldState world, Figure figure) =>
        figure.Related(RelationshipType.Friend).Count(id => world.FigureById(id).IsAlive);

    // The settlement's living adult figures, in id order.
    private static List<Figure> Adults(WorldState world, Settlement settlement) =>
        [.. settlement.Residents.Select(world.FigureById).Where(f => f.IsAlive && f.IsAdult(world.Date)).OrderBy(f => f.Id.Value)];

    // Every pair once, in id order, so the same world always rolls the same pairs.
    private static IEnumerable<(Figure First, Figure Second)> Pairs(List<Figure> figures)
    {
        for (int i = 0; i < figures.Count; i++)
        {
            for (int j = i + 1; j < figures.Count; j++)
            {
                yield return (figures[i], figures[j]);
            }
        }
    }
}
