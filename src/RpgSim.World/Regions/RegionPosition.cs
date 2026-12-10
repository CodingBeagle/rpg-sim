namespace RpgSim.World.Regions;

/// <summary>Where a region is on the <see cref="RegionMap"/>: x grows east, y grows south.</summary>
public readonly record struct RegionPosition(int X, int Y)
{
    /// <summary>
    /// Steps between two regions when moving in eight directions (diagonals
    /// count as one step), which is how far apart they feel on the map.
    /// </summary>
    public int StepsTo(RegionPosition other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

    public override string ToString() => $"({X}, {Y})";
}
