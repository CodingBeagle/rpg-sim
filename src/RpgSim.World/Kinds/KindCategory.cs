namespace RpgSim.World.Kinds;

/// <summary>The broad role a kind plays in the simulation.</summary>
public enum KindCategory
{
    /// <summary>
    /// Lives in settlements as a population, and produces named individuals
    /// (leaders, adventurers) from it. Humans and orcs.
    /// </summary>
    People,

    /// <summary>Lives alone or in small numbers, always as named individuals. Dragons.</summary>
    Monster,
}
