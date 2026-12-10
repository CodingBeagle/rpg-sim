namespace RpgSim.World.Kinds;

/// <summary>
/// Something an individual can want. Each <see cref="EntityKind"/> lists the
/// goals its members can have; which ones matter most to one individual
/// depends on its personality and situation.
/// </summary>
public enum Goal
{
    /// <summary>Stay alive: eat, rest, flee from danger.</summary>
    Survive,

    /// <summary>Gather wealth and treasure.</summary>
    GainWealth,

    /// <summary>Win fame through great deeds, such as slaying a monster.</summary>
    GainGlory,

    /// <summary>Defend home and kin from threats.</summary>
    ProtectHome,

    /// <summary>Strike back at whoever harmed them or their kin.</summary>
    TakeRevenge,
}
