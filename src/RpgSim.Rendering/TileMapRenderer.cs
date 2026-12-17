using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.World;

namespace RpgSim.Rendering;

/// <summary>
/// Draws a <see cref="TileMap"/> with a <see cref="Tileset"/>, as seen
/// through a <see cref="Camera2D"/>. One tile of the map is one tile of the
/// tileset, so a tile is <see cref="Tileset.TileSize"/> world pixels wide.
/// </summary>
public sealed class TileMapRenderer
{
    private readonly Tileset _tileset;

    /// <param name="tileset">
    /// The terrain tileset, with tiles in this order: grass, forest, dirt,
    /// sand, water, stone.
    /// </param>
    public TileMapRenderer(Tileset tileset)
    {
        ArgumentNullException.ThrowIfNull(tileset);
        _tileset = tileset;
    }

    /// <summary>
    /// Draws the part of <paramref name="map"/> the camera can see. Begins and
    /// ends its own sprite batch.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, TileMap map, Camera2D camera) => Draw(spriteBatch, map, camera, Point.Zero);

    /// <summary>
    /// Draws the part of <paramref name="map"/> the camera can see, with the
    /// map's top-left tile at <paramref name="origin"/> in world pixels, so
    /// several maps can lie side by side. Begins and ends its own sprite batch.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, TileMap map, Camera2D camera, Point origin)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(camera);

        Viewport viewport = spriteBatch.GraphicsDevice.Viewport;
        int size = _tileset.TileSize;
        Rectangle visible = camera.VisibleArea(viewport);
        visible.Offset(-origin.X, -origin.Y);
        Rectangle tiles = GridCulling.VisibleCells(map.Width, map.Height, size, visible);
        if (tiles.Width == 0 || tiles.Height == 0)
        {
            return;
        }


        // Point sampling keeps pixel art sharp when the camera zooms in.
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.ViewMatrix(viewport));
        for (int y = tiles.Top; y < tiles.Bottom; y++)
        {
            for (int x = tiles.Left; x < tiles.Right; x++)
            {
                var destination = new Rectangle(origin.X + (x * size), origin.Y + (y * size), size, size);
                Rectangle source = _tileset.SourceRectangle(TileIndexFor(map[x, y]));
                spriteBatch.Draw(_tileset.Texture, destination, source, Color.White);
            }
        }

        spriteBatch.End();
    }

    /// <summary>Which tile of the terrain tileset shows <paramref name="terrain"/>.</summary>
    private static int TileIndexFor(Terrain terrain) => terrain switch
    {
        Terrain.Grass => 0,
        Terrain.Trees => 1,
        Terrain.Dirt => 2,
        Terrain.Sand => 3,
        Terrain.ShallowWater => 4,
        Terrain.Rock => 5,
        Terrain.TallGrass => 6,
        Terrain.Bush => 7,
        Terrain.Snow => 8,
        Terrain.Ice => 9,
        Terrain.DeepWater => 10,
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "No tile for this terrain."),
    };
}
