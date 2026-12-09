namespace RpgSim.World;

/// <summary>
/// A rectangular grid of tiles, each holding a <see cref="Terrain"/>.
/// Tile (0, 0) is the top-left corner; x grows to the right and y grows down.
/// </summary>
public sealed class TileMap
{
    // Row-major: the tile at (x, y) is at index y * Width + x.
    private readonly Terrain[] _tiles;

    /// <summary>Creates a map of the given size with every tile set to <paramref name="fill"/>.</summary>
    public TileMap(int width, int height, Terrain fill = Terrain.Grass)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        Width = width;
        Height = height;
        _tiles = new Terrain[width * height];
        Array.Fill(_tiles, fill);
    }

    /// <summary>Width of the map, in tiles.</summary>
    public int Width { get; }

    /// <summary>Height of the map, in tiles.</summary>
    public int Height { get; }

    /// <summary>The terrain of the tile at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The position is outside the map.</exception>
    public Terrain this[int x, int y]
    {
        get => _tiles[IndexOf(x, y)];
        set => _tiles[IndexOf(x, y)] = value;
    }

    /// <summary>Whether (<paramref name="x"/>, <paramref name="y"/>) is a tile on this map.</summary>
    public bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    private int IndexOf(int x, int y)
    {
        if (!Contains(x, y))
        {
            throw new ArgumentOutOfRangeException(
                nameof(x), $"Tile ({x}, {y}) is outside the {Width}x{Height} map.");
        }

        return (y * Width) + x;
    }
}
