using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RpgSim.Rendering;

/// <summary>
/// Lines, outlines and hover boxes drawn over the maps: the grid of a
/// sub-region map, the highlight of the cell under the mouse, and the box
/// that describes it.
/// </summary>
public sealed class MapOverlay : IDisposable
{
    private const int BoxPadding = 8;
    private const int BoxOffsetFromMouse = 16;

    private static readonly Color _boxBackground = new(20, 22, 28, 230);
    private static readonly Color _boxBorder = new(120, 126, 140);
    private static readonly Color _boxText = new(232, 234, 238);

    // A single white pixel, stretched and tinted into lines and boxes.
    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;

    public MapOverlay(GraphicsDevice graphicsDevice, SpriteFont font)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);
        ArgumentNullException.ThrowIfNull(font);

        _font = font;
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>
    /// Draws the lines between the cells of a <paramref name="columns"/> ×
    /// <paramref name="rows"/> grid whose cells are <paramref name="cellSize"/>
    /// world units across, starting at the world origin.
    /// </summary>
    public void DrawGrid(SpriteBatch spriteBatch, Camera2D camera, int columns, int rows, int cellSize, Color color)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(camera);

        // One screen pixel wide at any zoom.
        float thickness = 1f / camera.Zoom;
        Begin(spriteBatch, camera);
        for (int x = 1; x < columns; x++)
        {
            spriteBatch.Draw(_pixel, new Vector2(x * cellSize, 0), null, color, 0f, Vector2.Zero, new Vector2(thickness, rows * cellSize), SpriteEffects.None, 0f);
        }

        for (int y = 1; y < rows; y++)
        {
            spriteBatch.Draw(_pixel, new Vector2(0, y * cellSize), null, color, 0f, Vector2.Zero, new Vector2(columns * cellSize, thickness), SpriteEffects.None, 0f);
        }

        spriteBatch.End();
    }

    /// <summary>Draws an outline just inside <paramref name="area"/>, in world units, two screen pixels thick.</summary>
    public void DrawOutline(SpriteBatch spriteBatch, Camera2D camera, Rectangle area, Color color)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(camera);

        float thickness = 2f / camera.Zoom;
        Begin(spriteBatch, camera);
        var topLeft = new Vector2(area.Left, area.Top);
        spriteBatch.Draw(_pixel, topLeft, null, color, 0f, Vector2.Zero, new Vector2(area.Width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, new Vector2(area.Left, area.Bottom - thickness), null, color, 0f, Vector2.Zero, new Vector2(area.Width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, topLeft, null, color, 0f, Vector2.Zero, new Vector2(thickness, area.Height), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, new Vector2(area.Right - thickness, area.Top), null, color, 0f, Vector2.Zero, new Vector2(thickness, area.Height), SpriteEffects.None, 0f);
        spriteBatch.End();
    }

    /// <summary>
    /// Draws a box with <paramref name="lines"/> next to the mouse, in screen
    /// pixels, kept inside the screen.
    /// </summary>
    public void DrawHoverBox(SpriteBatch spriteBatch, IReadOnlyList<string> lines, Point mouse)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.Count == 0)
        {
            return;
        }

        float lineHeight = _font.LineSpacing;
        float width = lines.Max(line => _font.MeasureString(line).X);
        var size = new Point((int)MathF.Ceiling(width) + (2 * BoxPadding), (int)MathF.Ceiling(lineHeight * lines.Count) + (2 * BoxPadding));

        Viewport viewport = spriteBatch.GraphicsDevice.Viewport;
        int left = mouse.X + BoxOffsetFromMouse + size.X <= viewport.Width ? mouse.X + BoxOffsetFromMouse : mouse.X - BoxOffsetFromMouse - size.X;
        int top = Math.Clamp(mouse.Y + BoxOffsetFromMouse, 0, Math.Max(0, viewport.Height - size.Y));
        var box = new Rectangle(Math.Max(0, left), top, size.X, size.Y);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_pixel, box, _boxBorder);
        spriteBatch.Draw(_pixel, new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2), _boxBackground);
        for (int i = 0; i < lines.Count; i++)
        {
            spriteBatch.DrawString(_font, lines[i], new Vector2(box.X + BoxPadding, box.Y + BoxPadding + (i * lineHeight)), _boxText);
        }

        spriteBatch.End();
    }

    /// <summary>Draws <paramref name="sprite"/> with its top-left corner at <paramref name="worldPosition"/>, in world pixels.</summary>
    public static void DrawSprite(SpriteBatch spriteBatch, Camera2D camera, Texture2D sprite, Vector2 worldPosition)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(sprite);

        Begin(spriteBatch, camera);
        spriteBatch.Draw(sprite, worldPosition, Color.White);
        spriteBatch.End();
    }

    /// <summary>Darkens the whole screen by <paramref name="darkness"/>, from 0 (not at all) to 1 (black).</summary>
    public void DrawDarkness(SpriteBatch spriteBatch, float darkness)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);

        if (darkness <= 0f)
        {
            return;
        }

        // A dark blue rather than black, so night still reads as night, not as a dimmed screen.
        var night = new Color(8, 10, 32) * Math.Clamp(darkness, 0f, 1f);
        spriteBatch.Begin();
        spriteBatch.Draw(_pixel, spriteBatch.GraphicsDevice.Viewport.Bounds, night);
        spriteBatch.End();
    }

    /// <summary>Draws <paramref name="text"/> in a bar across the top of the screen.</summary>
    public void DrawStatusBar(SpriteBatch spriteBatch, string text)
    {
        ArgumentNullException.ThrowIfNull(spriteBatch);
        ArgumentNullException.ThrowIfNull(text);

        var viewport = spriteBatch.GraphicsDevice.Viewport;
        int height = _font.LineSpacing + (2 * BoxPadding);
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, height), _boxBackground);
        spriteBatch.DrawString(_font, text, new Vector2(BoxPadding, BoxPadding), _boxText);
        spriteBatch.End();
    }

    public void Dispose() => _pixel.Dispose();

    private static void Begin(SpriteBatch spriteBatch, Camera2D camera) =>
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.ViewMatrix(spriteBatch.GraphicsDevice.Viewport));
}
