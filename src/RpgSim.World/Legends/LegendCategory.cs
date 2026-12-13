namespace RpgSim.World.Legends;

/// <summary>What kind of thing a legends entry is about. The list shows entries grouped in this order.</summary>
public enum LegendCategory
{
    /// <summary>The overview page for the whole world.</summary>
    World,

    /// <summary>A people, such as the humans.</summary>
    People,

    /// <summary>A creature kind that is not a people, such as dragons.</summary>
    Creature,

    /// <summary>A settlement, inhabited or abandoned.</summary>
    Settlement,

    /// <summary>A monster's lair, lived in or left.</summary>
    Lair,

    /// <summary>A named figure, living or dead.</summary>
    Figure,

    /// <summary>A tale, legend or myth: an event told for generations. Listed under its own tab.</summary>
    Tale,
}
