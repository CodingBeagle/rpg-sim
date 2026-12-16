namespace RpgSim.World;

/// <summary>
/// Reads and writes a tile map as text: one line per row of tiles, one
/// character per tile. Meant for small hand-made maps, such as test fixtures
/// and the demo map, and for snapshot tests of generated maps.
/// </summary>
/// <remarks>
/// The characters are:
/// <c>.</c> grass, <c>T</c> trees, <c>,</c> dirt, <c>:</c> sand,
/// <c>~</c> shallow water, <c>^</c> rock, <c>"</c> tall grass, <c>%</c> bush,
/// <c>*</c> snow, <c>-</c> ice and <c>=</c> deep water.
/// </remarks>
public static class TileMapText
{
    /// <summary>Parses <paramref name="text"/> into a new map.</summary>
    /// <exception cref="FormatException">
    /// The text is empty, its rows differ in length, or it holds a character
    /// that is not a terrain.
    /// </exception>
    public static TileMap Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Trailing line breaks are allowed, so files may end with a newline.
        string[] rows = text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        int width = rows[0].Length;
        if (width == 0)
        {
            throw new FormatException("The map text is empty.");
        }

        var map = new TileMap(width, rows.Length);
        for (int y = 0; y < rows.Length; y++)
        {
            if (rows[y].Length != width)
            {
                throw new FormatException(
                    $"Line {y + 1} has {rows[y].Length} tiles, but the first line has {width}.");
            }

            for (int x = 0; x < width; x++)
            {
                map[x, y] = TerrainFor(rows[y][x])
                    ?? throw new FormatException(
                        $"Line {y + 1}, column {x + 1}: '{rows[y][x]}' is not a terrain.");
            }
        }

        return map;
    }

    private static Terrain? TerrainFor(char symbol) => symbol switch
    {
        '.' => Terrain.Grass,
        'T' => Terrain.Trees,
        ',' => Terrain.Dirt,
        ':' => Terrain.Sand,
        '~' => Terrain.ShallowWater,
        '^' => Terrain.Rock,
        '"' => Terrain.TallGrass,
        '%' => Terrain.Bush,
        '*' => Terrain.Snow,
        '-' => Terrain.Ice,
        '=' => Terrain.DeepWater,
        _ => null,
    };

    /// <summary>
    /// Writes <paramref name="map"/> as text in the format <see cref="Parse"/>
    /// reads, one line per row, each line ending in a line break.
    /// </summary>
    public static string Format(TileMap map)
    {
        ArgumentNullException.ThrowIfNull(map);

        var text = new System.Text.StringBuilder((map.Width + 1) * map.Height);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                text.Append(SymbolFor(map[x, y]));
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    private static char SymbolFor(Terrain terrain) => terrain switch
    {
        Terrain.Grass => '.',
        Terrain.Trees => 'T',
        Terrain.Dirt => ',',
        Terrain.Sand => ':',
        Terrain.ShallowWater => '~',
        Terrain.Rock => '^',
        Terrain.TallGrass => '"',
        Terrain.Bush => '%',
        Terrain.Snow => '*',
        Terrain.Ice => '-',
        Terrain.DeepWater => '=',
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "This terrain has no symbol."),
    };
}
