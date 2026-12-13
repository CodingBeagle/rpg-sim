namespace RpgSim.World.Legends;

/// <summary>The two lists of the legends viewer: the world's places, peoples and figures, and its tales.</summary>
public enum LegendsTab
{
    /// <summary>The world, peoples, creatures, settlements, lairs and figures.</summary>
    Entries,

    /// <summary>Every tale, legend and myth ever told.</summary>
    Tales,
}

/// <summary>Which tab lists which entries.</summary>
public static class LegendsTabs
{
    /// <summary>The tab that lists entries of <paramref name="category"/>.</summary>
    public static LegendsTab Of(LegendCategory category) => category == LegendCategory.Tale ? LegendsTab.Tales : LegendsTab.Entries;
}
