using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RpgSim.Rendering;

/// <summary>
/// A camera looking down on the world. <see cref="Position"/> is the world
/// point, in world pixels, shown at the centre of the screen.
/// </summary>
public sealed class Camera2D
{
    private float _zoom = 1f;

    /// <summary>The world point at the centre of the screen, in world pixels.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Screen pixels per world pixel. Whole numbers keep pixel art crisp.</summary>
    public float Zoom
    {
        get => _zoom;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _zoom = value;
        }
    }

    /// <summary>The transform from world pixels to screen pixels, for <see cref="SpriteBatch.Begin"/>.</summary>
    public Matrix ViewMatrix(Viewport viewport)
    {
        // Rounding the offset to whole screen pixels stops tiles from
        // shimmering and seams from opening between them while the camera moves.
        Vector2 offset = new Vector2(viewport.Width, viewport.Height) / 2f - (Position * Zoom);
        return Matrix.CreateScale(Zoom, Zoom, 1f)
            * Matrix.CreateTranslation(MathF.Round(offset.X), MathF.Round(offset.Y), 0f);
    }

    /// <summary>The world position under the screen point <paramref name="screen"/>.</summary>
    public Vector2 ScreenToWorld(Vector2 screen, Viewport viewport)
    {
        // The inverse of ViewMatrix, rounding included.
        Vector2 offset = new Vector2(viewport.Width, viewport.Height) / 2f - (Position * Zoom);
        var rounded = new Vector2(MathF.Round(offset.X), MathF.Round(offset.Y));
        return (screen - rounded) / Zoom;
    }

    /// <summary>
    /// The part of the world the camera sees, in world pixels, rounded
    /// outwards to whole pixels so that it covers the whole screen.
    /// </summary>
    public Rectangle VisibleArea(Viewport viewport)
    {
        var size = new Vector2(viewport.Width, viewport.Height) / Zoom;
        Vector2 topLeft = Position - (size / 2f);
        Vector2 bottomRight = topLeft + size;

        int left = (int)MathF.Floor(topLeft.X);
        int top = (int)MathF.Floor(topLeft.Y);
        int right = (int)MathF.Ceiling(bottomRight.X);
        int bottom = (int)MathF.Ceiling(bottomRight.Y);
        return new Rectangle(left, top, right - left, bottom - top);
    }
}
