using RpgSim.Simulation.History;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Conflict;

/// <summary>
/// How a raid on a settlement plays out, decided by one roll. If the roll
/// falls under the raider's win chance, the raider wins: by how far it fell
/// under decides whether the settlement is only looted or burned. Otherwise
/// the settlement wins: by how far the roll went over, the raider is driven
/// off wounded, badly wounded, or slain. Some people die whatever happens;
/// named figures at home die with the same chance as everyone (a leader
/// with twice it), and each death gives the dead figure's family and
/// friends a grudge against the raider. A burning makes one survivor a
/// named figure (two if the town is left in ruins). Gold taken goes to the
/// raider's hoard.
/// </summary>
public static class Raids
{
    /// <summary>A raider that wins by at least this margin (0 to 1) burns the settlement rather than looting it.</summary>
    public const double BurnMargin = 0.6;

    /// <summary>A settlement that wins by at least this margin (0 to 1) slays the raider.</summary>
    public const double SlayMargin = 0.8;

    /// <summary>A settlement that wins by at least this margin (0 to 1), but not enough to slay, leaves the raider badly wounded.</summary>
    public const double BadWoundMargin = 0.4;

    /// <summary>The share of a settlement's gold a looting raider carries off.</summary>
    public const double LootedGoldShare = 0.3;

    /// <summary>The share of a settlement's gold a burning raider carries off.</summary>
    public const double BurnedGoldShare = 0.5;

    /// <summary>A settlement's leader is this many times as likely to die as anyone else.</summary>
    public const double LeaderDeathFactor = 2.0;

    /// <summary>The share of people killed in a raid with each outcome, from the first number to the second.</summary>
    public static (double Least, double Most) KilledShare(RaidOutcome outcome) => outcome switch
    {
        RaidOutcome.Burned => (0.40, 0.70),
        RaidOutcome.Looted => (0.05, 0.15),
        _ => (0.01, 0.05),
    };

    /// <summary>
    /// The outcome of a raid with win chance <paramref name="winChance"/> and
    /// roll <paramref name="roll"/> (0 to 1), and the raider's health after it.
    /// </summary>
    public static (RaidOutcome Outcome, Health RaiderHealth) Outcome(double winChance, double roll, Health health)
    {
        if (roll < winChance)
        {
            double margin = 1.0 - (roll / winChance);
            return (margin >= BurnMargin ? RaidOutcome.Burned : RaidOutcome.Looted, health);
        }

        double defence = (roll - winChance) / (1.0 - winChance);
        if (defence >= SlayMargin)
        {
            return (RaidOutcome.RaiderSlain, health);
        }

        return (RaidOutcome.Repelled, defence >= BadWoundMargin ? Health.BadlyWounded : Worse(health, Health.Wounded));
    }

    /// <summary>
    /// <paramref name="raider"/> raids <paramref name="settlement"/>, in a raid
    /// it decided on at <paramref name="decisions"/>: <paramref name="roll"/>
    /// (0 to 1) decides the outcome (see <see cref="Outcome"/>), and
    /// <paramref name="dice"/> how many die. Returns the raid event.
    /// </summary>
    public static SettlementRaided Resolve(
        WorldState world, Figure raider, Settlement settlement, double roll, IReadOnlyList<DecisionRef> decisions, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(raider);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(decisions);
        ArgumentNullException.ThrowIfNull(dice);

        double winChance = Combat.WinChance(Combat.FigureStrength(raider), Combat.SettlementStrength(settlement));
        var (outcome, health) = Outcome(winChance, roll, raider.Health);

        var (least, most) = KilledShare(outcome);
        double share = least + (dice.NextDouble() * (most - least));
        int killed = Math.Min(settlement.Population, (int)Math.Round(settlement.Population * share));
        settlement.Population -= killed;

        double gold = outcome switch
        {
            RaidOutcome.Burned => settlement.Wealth * BurnedGoldShare,
            RaidOutcome.Looted => settlement.Wealth * LootedGoldShare,
            _ => 0.0,
        };
        settlement.Wealth -= gold;
        if (raider.Home is { } home && world.SiteById(home) is Lair lair)
        {
            lair.Hoard += gold;
        }

        if (health != raider.Health)
        {
            raider.Health = health;
            raider.HealthSince = world.Date;
        }

        var raid = world.Events.Add(new SettlementRaided(
            world.Events.NextId, world.Date, [], raider.Id, settlement.Id, outcome, killed, gold, raider.Health)
        {
            Decisions = decisions,
        });

        KillFigures(world, raider, settlement, share, raid.Id, dice);
        if (outcome == RaidOutcome.Burned)
        {
            // Survivors of a burning who carry the story: one, or two if the town is left in ruins.
            int promoted = settlement.Population < SettlementPhase.AbandonBelow ? 2 : 1;
            for (int i = 0; i < promoted; i++)
            {
                FigureCreation.Emerge(world, settlement, [raid.Id], dice);
            }

            foreach (var resident in settlement.Residents.ToList())
            {
                Grudges.Harmed(world, resident, raider.Id, raid.Id, Harm.HomeDestroyed);
            }
        }

        if (outcome == RaidOutcome.RaiderSlain)
        {
            raider.Died = world.Date;
            raider.DeathEvent = world.Events.Add(new FigureKilled(world.Events.NextId, world.Date, [raid.Id], raider.Id, null, settlement.Id)).Id;
        }

        if (settlement.Population < SettlementPhase.AbandonBelow)
        {
            Abandon(world, settlement, raid.Id);
        }

        return raid;
    }

    // Named figures at home die with the share of people killed (a leader
    // with twice it); those away are safe.
    private static void KillFigures(WorldState world, Figure raider, Settlement settlement, double share, EventId raid, SeededRandom dice)
    {
        var atHome = settlement.Residents
            .Select(world.FigureById)
            .Where(f => f.IsAlive && f.Position == settlement.Position)
            .OrderBy(f => f.Id.Value)
            .ToList();
        foreach (var figure in atHome)
        {
            double chance = figure.Id == settlement.LeaderId ? Math.Min(1.0, share * LeaderDeathFactor) : share;
            if (!dice.Chance(chance))
            {
                continue;
            }

            figure.Died = world.Date;
            var death = world.Events.Add(new FigureKilled(world.Events.NextId, world.Date, [raid], figure.Id, raider.Id, settlement.Id));
            figure.DeathEvent = death.Id;
            settlement.RemoveResident(figure.Id, death.Id);
            Grudges.Killed(world, figure, raider.Id, death.Id);
        }
    }

    // The last survivors join the settlement's first standing trade partner;
    // its gold stays in the ruins. Named figures leave in the figure phase.
    private static void Abandon(WorldState world, Settlement settlement, EventId raid)
    {
        var refuge = settlement.TradePartners.Select(world.SettlementById).FirstOrDefault(s => !s.IsAbandoned);
        if (refuge is not null)
        {
            refuge.Population += settlement.Population;
            settlement.Population = 0;
        }

        SettlementPhase.Abandon(world, settlement, [raid]);
    }

    private static Health Worse(Health a, Health b) => (Health)Math.Max((int)a, (int)b);
}
