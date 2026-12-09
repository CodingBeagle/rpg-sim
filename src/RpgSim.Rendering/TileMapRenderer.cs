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
    public void Draw(SpriteBatch spriteBatch, TileMap map, Camera2D camera)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(camera);

        Viewport viewport = spriteBatch.GraphicsDevice.Viewport;
        Rectangle tiles = VisibleTiles(map, camera.VisibleArea(viewport));
        int size = _tileset.TileSize;

        // Point sampling keeps pixel art sharp when the camera zooms in.
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.ViewMatrix(viewport));
        for (int y = tiles.Top; y < tiles.Bottom; y++)
        {
            for (int x = tiles.Left; x < tiles.Right; x++)
            {
                var destination = new Rectangle(x * size, y * size, size, size);
                Rectangle source = _tileset.SourceRectangle(TileIndexFor(map[x, y]));
                spriteBatch.Draw(_tileset.Texture, destination, source, Color.White);
            }
        }

        spriteBatch.End();
    }

    /// <summary>
    /// The tiles that overlap <paramref name="area"/> (in world pixels),
    /// clipped to the map. Drawing only these keeps the cost tied to the
    /// screen size rather than the map size.
    /// </summary>
    private Rectangle VisibleTiles(TileMap map, Rectangle area)
    {
        int size = _tileset.TileSize;
        int left = Math.Max(0, FloorDiv(area.Left, size));
        int top = Math.Max(0, FloorDiv(area.Top, size));
        int right = Math.Min(map.Width, FloorDiv(area.Right - 1, size) + 1);
        int bottom = Math.Min(map.Height, FloorDiv(area.Bottom - 1, size) + 1);
        return new Rectangle(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    // Integer division that rounds towards negative infinity, so the camera
    // can look past the top-left edge of the map.
    private static int FloorDiv(int value, int divisor) => (int)Math.Floor((double)value / divisor);

    /// <summary>Which tile of the terrain tileset shows <paramref name="terrain"/>.</summary>
    private static int TileIndexFor(Terrain terrain) => terrain switch
    {
        Terrain.Grass => 0,
        Terrain.Forest => 1,
        Terrain.Dirt => 2,
        Terrain.Sand => 3,
        Terrain.Water => 4,
        Terrain.Stone => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "No tile for this terrain."),
    };
}
