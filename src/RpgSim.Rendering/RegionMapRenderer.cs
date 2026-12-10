using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.World.Regions;

namespace RpgSim.Rendering;

/// <summary>
/// Draws a <see cref="RegionMap"/> as a coloured world map, one flat square
/// per region (see <see cref="BiomeColors"/>), as seen through a
/// <see cref="Camera2D"/>. This is a debug view for reading generated worlds,
/// not the game's final look.
/// </summary>
public sealed class RegionMapRenderer : IDisposable
{
    /// <summary>How many world pixels wide one region is drawn.</summary>
    public const int RegionSize = 10;

    // A single white pixel, stretched and tinted into each region's square.
    private readonly Texture2D _pixel;

    public RegionMapRenderer(GraphicsDevice graphicsDevice)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>
    /// Draws the part of <paramref name="map"/> the camera can see. Begins and
    /// ends its own sprite batch.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, RegionMap map, Camera2D camera)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(camera);

        Viewport viewport = spriteBatch.GraphicsDevice.Viewport;
        Rectangle regions = GridCulling.VisibleCells(map.Width, map.Height, RegionSize, camera.VisibleArea(viewport));

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.ViewMatrix(viewport));
        for (int y = regions.Top; y < regions.Bottom; y++)
        {
            for (int x = regions.Left; x < regions.Right; x++)
            {
                var destination = new Rectangle(x * RegionSize, y * RegionSize, RegionSize, RegionSize);
                spriteBatch.Draw(_pixel, destination, BiomeColors.ColorFor(map[x, y]));
            }
        }

        spriteBatch.End();
    }

    public void Dispose() => _pixel.Dispose();
}
