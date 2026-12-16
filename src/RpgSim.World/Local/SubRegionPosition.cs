using RpgSim.World.Regions;

namespace RpgSim.World.Local;

/// <summary>
/// A sub-region anywhere in the world, counted from the world's top-left
/// sub-region. Each sub-region is one local map.
/// </summary>
public readonly record struct SubRegionPosition(int X, int Y)
{
    /// <summary>The overworld region this sub-region lies in.</summary>
    public RegionPosition Region => new(
        TilePosition.FloorDivide(X, WorldScale.SubRegionsPerRegion),
        TilePosition.FloorDivide(Y, WorldScale.SubRegionsPerRegion));

    /// <summary>The top-left tile of this sub-region's local map.</summary>
    public TilePosition FirstTile => new(X * WorldScale.TilesPerSubRegion, Y * WorldScale.TilesPerSubRegion);

    /// <summary>The sub-region at (<paramref name="x"/>, <paramref name="y"/>) within <paramref name="region"/>, each from 0 to 7.</summary>
    public static SubRegionPosition Within(RegionPosition region, int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, WorldScale.SubRegionsPerRegion);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, WorldScale.SubRegionsPerRegion);

        return new((region.X * WorldScale.SubRegionsPerRegion) + x, (region.Y * WorldScale.SubRegionsPerRegion) + y);
    }

    public override string ToString() => $"({X}, {Y})";
}
