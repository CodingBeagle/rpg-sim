using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Conflict;

/// <summary>
/// The grudge rules, for any harm by anyone: whatever system kills a
/// figure, destroys a home or (later) steals a treasure calls
/// <see cref="Harmed"/> or <see cref="Killed"/>, and nothing here knows what
/// did the harm. How strongly a harm is felt starts from its base strength
/// and is scaled by the holder's aggression, loyalty and courage. A new
/// kind of slight is one new <see cref="Harm"/> and one row in
/// <see cref="BaseStrength"/>.
/// </summary>
public static class Grudges
{
    /// <summary>The highest grudge strength.</summary>
    public const int MaximumStrength = 100;

    /// <summary>How strongly a figure with average aggression, loyalty and courage (50 each) feels <paramref name="harm"/>.</summary>
    public static int BaseStrength(Harm harm) => harm switch
    {
        Harm.PartnerKilled => 100,
        Harm.ChildKilled => 100,
        Harm.ParentKilled => 80,
        Harm.FriendKilled => 60,
        Harm.HomeDestroyed => 40,
        Harm.Attacked => 50,
        _ => throw new ArgumentOutOfRangeException(nameof(harm), harm, "Unknown harm."),
    };

    /// <summary>How strongly <paramref name="holder"/> feels <paramref name="harm"/>: the base strength × (aggression + loyalty + courage) / 150, from 1 to 100.</summary>
    public static int Strength(Figure holder, Harm harm)
    {
        ArgumentNullException.ThrowIfNull(holder);
        var p = holder.Personality;
        int scale = p[Trait.Aggression] + p[Trait.Loyalty] + p[Trait.Courage];
        int strength = (int)Math.Round(BaseStrength(harm) * scale / 150.0);
        return Math.Clamp(strength, 1, MaximumStrength);
    }

    /// <summary>
    /// <paramref name="holder"/> suffered <paramref name="harm"/> at the hands of
    /// <paramref name="offender"/> in <paramref name="cause"/>, and now holds a
    /// grudge. Nothing happens if either is dead, or if the holder is the offender.
    /// </summary>
    public static void Harmed(WorldState world, FigureId holder, FigureId offender, EventId cause, Harm harm)
    {
        ArgumentNullException.ThrowIfNull(world);
        var holding = world.FigureById(holder);
        if (holder == offender || !holding.IsAlive || !world.FigureById(offender).IsAlive)
        {
            return;
        }

        holding.AddGrudge(new Grudge(offender, harm, cause, Strength(holding, harm)));
    }

    /// <summary>
    /// <paramref name="killed"/> was killed by <paramref name="killer"/> in
    /// <paramref name="cause"/>: its partners, children, parents and close
    /// friends hold grudges against the killer.
    /// </summary>
    public static void Killed(WorldState world, Figure killed, FigureId killer, EventId cause)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(killed);

        // The killed figure's tie to each holder, seen from the holder: a parent lost a child, and so on.
        foreach (var tie in killed.Relationships)
        {
            var harm = tie.Type switch
            {
                RelationshipType.Partner => Harm.PartnerKilled,
                RelationshipType.Parent => Harm.ChildKilled,
                RelationshipType.Child => Harm.ParentKilled,
                RelationshipType.Friend => Harm.FriendKilled,
                _ => (Harm?)null,
            };
            if (harm is { } felt)
            {
                Harmed(world, tie.Other, killer, cause, felt);
            }
        }
    }
}
