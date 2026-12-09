namespace RpgSim.World;

/// <summary>
/// Reads a tile map from text: one line per row of tiles, one character per
/// tile. Meant for small hand-made maps, such as test fixtures and the demo
/// map; generated worlds do not go through text.
/// </summary>
/// <remarks>
/// The characters are:
/// <c>.</c> grass, <c>T</c> forest, <c>,</c> dirt, <c>:</c> sand,
/// <c>~</c> water and <c>^</c> stone.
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
        'T' => Terrain.Forest,
        ',' => Terrain.Dirt,
        ':' => Terrain.Sand,
        '~' => Terrain.Water,
        '^' => Terrain.Stone,
        _ => null,
    };
}
