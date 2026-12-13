using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Conflict;

/// <summary>
/// How a hunting party's attack on a monster in its lair plays out. The
/// party is the hunter, the named figures who came along, and a share of
/// its home's people; the monster fights at home. One roll decides: under
/// the party's win chance it wins, slaying the monster by a clear margin or
/// only wounding it; otherwise the monster drives it off. People die either
/// way, many more when the monster wins; named figures die with the same
/// chance and the hunter with twice it. A slain monster's hoard is partly
/// carried home. A monster that survives holds a grudge against the hunter.
/// </summary>
public static class Hunts
{
    /// <summary>The share of a hunter's home's people who come along to fight.</summary>
    public const double FollowerShare = 0.05;

    /// <summary>A party that wins by at least this margin (0 to 1) slays the monster; by less, it only wounds it.</summary>
    public const double SlayMargin = 0.5;

    /// <summary>The hunter is this many times as likely to die as anyone else in its party.</summary>
    public const double HunterDeathFactor = 2.0;

    /// <summary>The share of a slain monster's hoard the hunter keeps.</summary>
    public const double HunterHoardShare = 0.10;

    /// <summary>The share of a slain monster's hoard the hunter's home gets.</summary>
    public const double HomeHoardShare = 0.15;

    /// <summary>A party that finds the monster away waits this many months for it.</summary>
    public const int MonthsToWait = 3;

    /// <summary>The share of the party killed with each outcome, from the first number to the second.</summary>
    public static (double Least, double Most) KilledShare(HuntOutcome outcome) => outcome switch
    {
        HuntOutcome.PartyDrivenOff => (0.30, 0.70),
        _ => (0.05, 0.20),
    };

    /// <summary>How many of <paramref name="home"/>'s people come along on a hunt.</summary>
    public static int Followers(Settlement? home) =>
        home is { IsAbandoned: false } ? (int)Math.Round(home.Population * FollowerShare) : 0;

    /// <summary>How strongly a party fights: each named figure at its kind's strength, and each follower at its people's.</summary>
    public static double PartyStrength(IEnumerable<Figure> named, int followers, EntityKind? people)
    {
        ArgumentNullException.ThrowIfNull(named);
        return named.Sum(f => (double)f.Kind.Strength) + (followers * (people?.Strength ?? 0));
    }

    /// <summary>How strongly a monster of <paramref name="kind"/> with <paramref name="health"/> fights in its lair.</summary>
    public static double MonsterStrength(EntityKind kind, Health health)
    {
        ArgumentNullException.ThrowIfNull(kind);
        double share = health switch
        {
            Health.Wounded => 0.5,
            Health.BadlyWounded => 0.25,
            _ => 1.0,
        };
        return kind.Strength * share * Combat.HomeBonus;
    }

    /// <summary>The outcome of a hunt with win chance <paramref name="winChance"/> and roll <paramref name="roll"/>, and the monster's health after it.</summary>
    public static (HuntOutcome Outcome, Health MonsterHealth) Outcome(double winChance, double roll, Health health)
    {
        if (roll >= winChance)
        {
            return (HuntOutcome.PartyDrivenOff, health);
        }

        double margin = 1.0 - (roll / winChance);
        if (margin >= SlayMargin)
        {
            return (HuntOutcome.MonsterSlain, health);
        }

        return (HuntOutcome.MonsterWounded, health == Health.Healthy ? Health.Wounded : Health.BadlyWounded);
    }

    /// <summary>The living figures following <paramref name="hunter"/>, in id order.</summary>
    public static IReadOnlyList<Figure> Companions(WorldState world, Figure hunter)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(hunter);
        return [.. world.Figures.Where(f => f.IsAlive && f.Following == hunter.Id)];
    }

    /// <summary>Lets every figure following <paramref name="hunter"/> go its own way again.</summary>
    public static void Disband(WorldState world, Figure hunter)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(hunter);
        foreach (var companion in world.Figures.Where(f => f.Following == hunter.Id))
        {
            companion.Following = null;
        }
    }

    /// <summary>
    /// <paramref name="hunter"/>'s party attacks the owner of <paramref name="lair"/>,
    /// who is at home: <paramref name="roll"/> (0 to 1) decides the outcome and
    /// <paramref name="dice"/> how many die. The party disbands. Returns the event.
    /// </summary>
    public static LairAttacked Resolve(
        WorldState world, Figure hunter, Lair lair, double roll, IReadOnlyList<DecisionRef> decisions, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(hunter);
        ArgumentNullException.ThrowIfNull(lair);
        ArgumentNullException.ThrowIfNull(decisions);
        ArgumentNullException.ThrowIfNull(dice);

        var monster = world.FigureById(lair.Owner);
        var home = hunter.Home is { } homeId ? world.SiteById(homeId) as Settlement : null;
        var companions = Companions(world, hunter).Where(f => f.Position == lair.Position).ToList();
        int followers = Followers(home);
        List<Figure> named = [hunter, .. companions];

        double winChance = Combat.WinChance(
            PartyStrength(named, followers, home?.People), MonsterStrength(monster.Kind, monster.Health));
        var (outcome, health) = Outcome(winChance, roll, monster.Health);

        var (least, most) = KilledShare(outcome);
        double share = least + (dice.NextDouble() * (most - least));
        int followersKilled = (int)Math.Round(followers * share);
        if (home is not null)
        {
            home.Population = Math.Max(0, home.Population - followersKilled);
        }

        var dying = named
            .Where(f => dice.Chance(f == hunter ? Math.Min(1.0, share * HunterDeathFactor) : share))
            .ToList();

        double gold = 0.0;
        if (outcome == HuntOutcome.MonsterSlain)
        {
            // A hunter who died leaves its share to its home.
            gold = lair.Hoard * (HunterHoardShare + HomeHoardShare);
            double hunterGold = dying.Contains(hunter) ? 0.0 : lair.Hoard * HunterHoardShare;
            lair.Hoard -= gold;
            hunter.Wealth += hunterGold;
            if (home is { IsAbandoned: false })
            {
                home.Wealth += gold - hunterGold;
            }
        }

        if (health != monster.Health)
        {
            monster.Health = health;
            monster.HealthSince = world.Date;
        }

        var attack = world.Events.Add(new LairAttacked(
            world.Events.NextId, world.Date, [], hunter.Id, [.. companions.Select(c => c.Id)], home?.Id, monster.Id, lair.Id,
            outcome, 1 + companions.Count + followers, followersKilled + dying.Count, gold, monster.Health)
        {
            Decisions = decisions,
        });

        foreach (var figure in dying)
        {
            Kill(world, figure, monster, lair, attack.Id);
        }

        if (outcome == HuntOutcome.MonsterSlain)
        {
            monster.Died = world.Date;
            monster.DeathEvent = world.Events.Add(new FigureKilled(world.Events.NextId, world.Date, [attack.Id], monster.Id, hunter.Id, lair.Id)).Id;
        }
        else
        {
            Grudges.Harmed(world, monster.Id, hunter.Id, attack.Id, Harm.Attacked);
        }

        Disband(world, hunter);
        return attack;
    }

    private static void Kill(WorldState world, Figure figure, Figure monster, Lair lair, EventId attack)
    {
        figure.Died = world.Date;
        var death = world.Events.Add(new FigureKilled(world.Events.NextId, world.Date, [attack], figure.Id, monster.Id, lair.Id));
        figure.DeathEvent = death.Id;
        figure.Journey = null;
        if (figure.Home is { } home && world.SiteById(home) is Settlement settlement)
        {
            settlement.RemoveResident(figure.Id, death.Id);
        }

        Grudges.Killed(world, figure, monster.Id, death.Id);
    }
}
