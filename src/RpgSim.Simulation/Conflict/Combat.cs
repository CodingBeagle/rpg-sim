using RpgSim.World.Figures;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Conflict;

/// <summary>
/// Abstract fighting strength. A kind's strength says how strong one adult
/// is (an adult human is 10). A settlement fights with a tenth of its
/// people, helped by fighting at home; a wounded figure fights at half its
/// strength and a badly wounded one at a quarter. The chance of winning
/// grows with the ratio of the two strengths, faster than linearly, so a
/// much stronger side nearly always wins.
/// </summary>
public static class Combat
{
    /// <summary>The share of a settlement's people who fight when it is attacked.</summary>
    public const double FightingShare = 0.1;

    /// <summary>Fighting at home multiplies a settlement's strength by this.</summary>
    public const double HomeBonus = 1.25;

    /// <summary>How strongly <paramref name="settlement"/> defends itself.</summary>
    public static double SettlementStrength(Settlement settlement)
    {
        ArgumentNullException.ThrowIfNull(settlement);
        return SettlementStrength(settlement.Population, settlement.People);
    }

    /// <summary>How strongly a settlement of <paramref name="population"/> <paramref name="people"/> defends itself.</summary>
    public static double SettlementStrength(int population, EntityKind people)
    {
        ArgumentNullException.ThrowIfNull(people);
        return FightingShare * population * people.Strength * HomeBonus;
    }

    /// <summary>How strongly <paramref name="figure"/> fights, given its wounds.</summary>
    public static double FigureStrength(Figure figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        double share = figure.Health switch
        {
            Health.Wounded => 0.5,
            Health.BadlyWounded => 0.25,
            _ => 1.0,
        };
        return figure.Kind.Strength * share;
    }

    /// <summary>
    /// The chance that a side of strength <paramref name="attacker"/> beats
    /// one of strength <paramref name="defender"/>: r^1.5 / (1 + r^1.5),
    /// where r is their ratio. Even sides have an even chance.
    /// </summary>
    public static double WinChance(double attacker, double defender)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(attacker);
        ArgumentOutOfRangeException.ThrowIfNegative(defender);
        if (defender <= 0.0)
        {
            return 1.0;
        }

        double ratio = attacker / defender;
        double powered = ratio * Math.Sqrt(ratio);
        return powered / (1.0 + powered);
    }
}
