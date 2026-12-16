namespace RpgSim.World.Local;

/// <summary>
/// How the three scales of the world nest: each region of the overworld holds
/// <see cref="SubRegionsPerRegion"/> × <see cref="SubRegionsPerRegion"/>
/// sub-regions, and each sub-region is one local map of
/// <see cref="TilesPerSubRegion"/> × <see cref="TilesPerSubRegion"/> tiles.
/// </summary>
public static class WorldScale
{
    /// <summary>Sub-regions along each side of a region.</summary>
    public const int SubRegionsPerRegion = 8;

    /// <summary>Tiles along each side of a sub-region, and so of a local map.</summary>
    public const int TilesPerSubRegion = 64;

    /// <summary>Tiles along each side of a region.</summary>
    public const int TilesPerRegion = SubRegionsPerRegion * TilesPerSubRegion;
}
