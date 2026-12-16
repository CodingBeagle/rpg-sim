using Microsoft.Xna.Framework;
using RpgSim.World;

namespace RpgSim.Rendering;

/// <summary>
/// One flat colour per <see cref="Terrain"/>, close to its tile's main colour,
/// for maps drawn too small to show tiles, such as the sub-region map.
/// </summary>
public static class TerrainColors
{
    /// <summary>The colour that stands for <paramref name="terrain"/>.</summary>
    public static Color ColorFor(Terrain terrain) => terrain switch
    {
        Terrain.Grass => new Color(92, 160, 60),
        Terrain.Trees => new Color(40, 100, 44),
        Terrain.Dirt => new Color(140, 100, 64),
        Terrain.Sand => new Color(232, 208, 150),
        Terrain.ShallowWater => new Color(56, 112, 196),
        Terrain.Rock => new Color(124, 122, 124),
        Terrain.TallGrass => new Color(76, 140, 48),
        Terrain.Bush => new Color(62, 124, 52),
        Terrain.Snow => new Color(236, 240, 245),
        Terrain.Ice => new Color(175, 215, 235),
        Terrain.DeepWater => new Color(30, 62, 140),
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "No colour for this terrain."),
    };
}
