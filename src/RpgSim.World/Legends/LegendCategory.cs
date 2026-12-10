namespace RpgSim.World.Legends;

/// <summary>What kind of thing a legends entry is about. The list shows entries grouped in this order.</summary>
public enum LegendCategory
{
    /// <summary>The overview page for the whole world.</summary>
    World,

    /// <summary>A people, such as the humans.</summary>
    People,

    /// <summary>A settlement, inhabited or abandoned.</summary>
    Settlement,

    /// <summary>A named figure, living or dead.</summary>
    Figure,
}
