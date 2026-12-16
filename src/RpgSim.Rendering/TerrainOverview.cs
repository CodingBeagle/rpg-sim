using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.World;

namespace RpgSim.Rendering;

/// <summary>
/// A small picture of a stretch of terrain, one pixel per sampled tile, drawn
/// stretched over a larger area. Used for the sub-region map, where a region's
/// 512 × 512 tiles would be far too many to draw one by one.
/// </summary>
public sealed class TerrainOverview : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private Texture2D? _texture;

    public TerrainOverview(GraphicsDevice graphicsDevice)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        _graphicsDevice = graphicsDevice;
    }

    /// <summary>Replaces the picture with <paramref name="samples"/>, indexed [x, y].</summary>
    public void SetTerrain(Terrain[,] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        int width = samples.GetLength(0);
        int height = samples.GetLength(1);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[(y * width) + x] = TerrainColors.ColorFor(samples[x, y]);
            }
        }

        if (_texture is null || _texture.Width != width || _texture.Height != height)
        {
            _texture?.Dispose();
            _texture = new Texture2D(_graphicsDevice, width, height);
        }

        _texture.SetData(pixels);
    }

    /// <summary>Draws the picture stretched over <paramref name="destination"/>, in world units.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle destination, Camera2D camera)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(camera);

        if (_texture is null)
        {
            return;
        }

        spriteBatch.Begin(
            samplerState: SamplerState.PointClamp, transformMatrix: camera.ViewMatrix(spriteBatch.GraphicsDevice.Viewport));
        spriteBatch.Draw(_texture, destination, Color.White);
        spriteBatch.End();
    }

    public void Dispose() => _texture?.Dispose();
}
