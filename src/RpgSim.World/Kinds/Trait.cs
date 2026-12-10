namespace RpgSim.World.Kinds;

/// <summary>
/// A personality trait. Every individual has a value from 0 to 100 for each
/// trait, rolled within the range its <see cref="EntityKind"/> allows.
/// Traits weigh how an individual scores its possible actions.
/// </summary>
public enum Trait
{
    /// <summary>Readiness to attack and use force.</summary>
    Aggression,

    /// <summary>Desire for wealth and treasure.</summary>
    Greed,

    /// <summary>Willingness to face danger.</summary>
    Courage,

    /// <summary>Desire for fame, power and status.</summary>
    Ambition,

    /// <summary>Desire for company; also how readily news is shared.</summary>
    Sociability,

    /// <summary>Attachment to home, family and kin.</summary>
    Loyalty,
}
