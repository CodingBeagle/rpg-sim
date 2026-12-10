namespace RpgSim.World.Regions;

/// <summary>
/// The coarse world map: a grid of <see cref="Region"/>s. Region (0, 0) is the
/// north-west corner; x grows east and y grows south.
/// </summary>
public sealed class RegionMap
{
    // Row-major: the region at (x, y) is at index y * Width + x.
    private readonly Region[] _regions;

    /// <summary>Creates a map of the given size with every region set to the default (zero) value.</summary>
    public RegionMap(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        Width = width;
        Height = height;
        _regions = new Region[width * height];
    }

    /// <summary>Width of the map, in regions.</summary>
    public int Width { get; }

    /// <summary>Height of the map, in regions.</summary>
    public int Height { get; }

    /// <summary>The region at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the map.</exception>
    public Region this[int x, int y]
    {
        get => _regions[IndexOf(x, y)];
        set => _regions[IndexOf(x, y)] = value;
    }

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) is a region on this map.</summary>
    public bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    private int IndexOf(int x, int y)
    {
        if (!Contains(x, y))
        {
            throw new ArgumentOutOfRangeException(
                nameof(x), $"({x}, {y}) is outside the {Width}x{Height} region map.");
        }

        return (y * Width) + x;
    }
}
