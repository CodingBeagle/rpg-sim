using Microsoft.Xna.Framework;
using RpgSim.World.Regions;

namespace RpgSim.Rendering;

/// <summary>
/// The colours of the world map: one base colour per <see cref="Biome"/>,
/// shaded by elevation so coastlines, deep sea and mountain ranges read at a
/// glance.
/// </summary>
public static class BiomeColors
{
    // Elevations at which shading reaches its strongest.
    private const float DeepSeaMeters = 4000f;
    private const float HighLandMeters = 4000f;

    /// <summary>The flat colour of <paramref name="biome"/>, before shading.</summary>
    public static Color BaseColor(Biome biome) => biome switch
    {
        Biome.Ocean => new Color(38, 84, 140),
        Biome.Glacier => new Color(236, 242, 246),
        Biome.Tundra => new Color(160, 168, 150),
        Biome.Taiga => new Color(58, 98, 74),
        Biome.Grassland => new Color(142, 178, 92),
        Biome.Forest => new Color(56, 124, 56),
        Biome.Desert => new Color(222, 198, 136),
        Biome.Savanna => new Color(190, 180, 92),
        Biome.Jungle => new Color(28, 100, 44),
        Biome.Mountain => new Color(122, 108, 96),
        _ => throw new ArgumentOutOfRangeException(nameof(biome), biome, "No colour for this biome."),
    };

    /// <summary>
    /// The colour a region is drawn in: deeper sea is darker, and higher land
    /// is lighter, as if lit from above.
    /// </summary>
    public static Color ColorFor(Region region)
    {
        Color color = BaseColor(region.Biome);
        float elevation = (float)region.ElevationMeters;

        if (elevation < 0f)
        {
            float depth = Math.Clamp(-elevation / DeepSeaMeters, 0f, 1f);
            return Color.Lerp(color, Color.Black, depth * 0.55f);
        }

        float height = Math.Clamp(elevation / HighLandMeters, 0f, 1f);
        return Color.Lerp(color, Color.White, height * 0.35f);
    }
}
