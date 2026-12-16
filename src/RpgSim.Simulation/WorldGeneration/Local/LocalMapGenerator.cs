using RpgSim.World;
using RpgSim.World.Local;

namespace RpgSim.Simulation.WorldGeneration.Local;

/// <summary>
/// Generates the local map of one sub-region: the tiles the player walks on.
/// Maps are generated on demand and never stored; the same sub-region always
/// gives the same map, and its edges join its neighbours' seamlessly.
/// </summary>
public static class LocalMapGenerator
{
    /// <summary>The local map of <paramref name="subRegion"/>, with tile (0, 0) at its top-left tile.</summary>
    public static TileMap Generate(TerrainField field, SubRegionPosition subRegion)
    {
        ArgumentNullException.ThrowIfNull(field);

        var map = new TileMap(WorldScale.TilesPerSubRegion, WorldScale.TilesPerSubRegion);
        var first = subRegion.FirstTile;
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                map[x, y] = field.At(new TilePosition(first.X + x, first.Y + y)).Terrain;
            }
        }

        return map;
    }
}
