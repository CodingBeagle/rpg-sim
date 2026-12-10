using System.Text;

namespace RpgSim.World.Regions;

/// <summary>
/// Writes a region map's biomes as text, one character per region and one
/// line per row. Used for snapshot tests and for reading a generated world in
/// a terminal or a pull request diff.
/// </summary>
/// <remarks>
/// The characters are:
/// <c>~</c> ocean, <c>*</c> glacier, <c>-</c> tundra, <c>n</c> taiga,
/// <c>.</c> grassland, <c>T</c> forest, <c>:</c> desert, <c>,</c> savanna,
/// <c>J</c> jungle and <c>^</c> mountain.
/// </remarks>
public static class RegionMapText
{
    /// <summary>Formats the biomes of <paramref name="map"/>, with a newline after every row.</summary>
    public static string Format(RegionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);

        var text = new StringBuilder((map.Width + 1) * map.Height);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                text.Append(SymbolFor(map[x, y].Biome));
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    /// <summary>The character that stands for <paramref name="biome"/>.</summary>
    public static char SymbolFor(Biome biome) => biome switch
    {
        Biome.Ocean => '~',
        Biome.Glacier => '*',
        Biome.Tundra => '-',
        Biome.Taiga => 'n',
        Biome.Grassland => '.',
        Biome.Forest => 'T',
        Biome.Desert => ':',
        Biome.Savanna => ',',
        Biome.Jungle => 'J',
        Biome.Mountain => '^',
        _ => throw new ArgumentOutOfRangeException(nameof(biome), biome, "Unknown biome."),
    };
}
