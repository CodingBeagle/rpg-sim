using RpgSim.World.Regions;

namespace RpgSim.World.Local;

/// <summary>
/// A tile anywhere in the world, counted from the world's top-left tile; x
/// grows to the right and y grows down. Every local map is a window onto these
/// coordinates, which is what lets neighbouring maps join up.
/// </summary>
public readonly record struct TilePosition(int X, int Y)
{
    /// <summary>The sub-region, and so the local map, this tile lies in.</summary>
    public SubRegionPosition SubRegion => new(
        FloorDivide(X, WorldScale.TilesPerSubRegion), FloorDivide(Y, WorldScale.TilesPerSubRegion));

    /// <summary>The overworld region this tile lies in.</summary>
    public RegionPosition Region => SubRegion.Region;

    public override string ToString() => $"({X}, {Y})";

    // Rounds towards minus infinity, so tiles just off the top or left edge of
    // the world still map to the sub-region beyond it rather than to the first.
    internal static int FloorDivide(int value, int divisor)
    {
        int quotient = value / divisor;
        return (value % divisor) < 0 ? quotient - 1 : quotient;
    }
}
