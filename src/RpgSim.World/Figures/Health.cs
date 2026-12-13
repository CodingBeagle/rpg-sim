namespace RpgSim.World.Figures;

/// <summary>
/// How hurt a figure is. There are no hit points: a fight leaves a figure
/// wounded or badly wounded, and wounds heal one step at a time. A wound
/// never kills on its own.
/// </summary>
public enum Health
{
    /// <summary>Unhurt.</summary>
    Healthy,

    /// <summary>Hurt: fights at half strength.</summary>
    Wounded,

    /// <summary>Badly hurt: fights at a quarter of its strength and does not go raiding.</summary>
    BadlyWounded,
}
