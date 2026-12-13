using RpgSim.World.History;

namespace RpgSim.World.Figures;

/// <summary>
/// What a figure can hold against another: a harm done to it or to someone
/// close to it. Any system that harms figures (a raid, and later a theft or
/// a duel) names the harm; the simulation's grudge rules say how strongly
/// each kind of harm is felt.
/// </summary>
public enum Harm
{
    /// <summary>The figure's partner was killed.</summary>
    PartnerKilled,

    /// <summary>One of the figure's children was killed.</summary>
    ChildKilled,

    /// <summary>One of the figure's parents was killed.</summary>
    ParentKilled,

    /// <summary>A close friend of the figure was killed.</summary>
    FriendKilled,

    /// <summary>The figure's home was burned or destroyed.</summary>
    HomeDestroyed,

    /// <summary>The figure itself was attacked, such as a monster hunted in its lair.</summary>
    Attacked,
}

/// <summary>
/// A grudge a figure holds against <c>Against</c> for <c>Harm</c>, caused by
/// the event <c>Cause</c>, with a strength from 1 to 100. Grudges are not
/// inherited and do not fade; one stops mattering when either figure dies.
/// </summary>
/// <param name="Against">The figure the grudge is held against.</param>
/// <param name="Harm">What was done.</param>
/// <param name="Cause">The event in which it was done.</param>
/// <param name="Strength">How strongly it is felt, 1 to 100.</param>
public sealed record Grudge(FigureId Against, Harm Harm, EventId Cause, int Strength);
