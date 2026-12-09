using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RpgSim.Rendering;

/// <summary>
/// A texture cut into a grid of square tiles of the same size. Tiles are
/// numbered from 0, left to right and then top to bottom.
/// </summary>
public sealed class Tileset
{
    private readonly int _columns;

    public Tileset(Texture2D texture, int tileSize)
    {
        ArgumentNullException.ThrowIfNull(texture);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileSize);
        if (texture.Width % tileSize != 0 || texture.Height % tileSize != 0)
        {
            throw new ArgumentException(
                $"A {texture.Width}x{texture.Height} texture cannot be cut into {tileSize}x{tileSize} tiles.",
                nameof(tileSize));
        }

        Texture = texture;
        TileSize = tileSize;
        _columns = texture.Width / tileSize;
        TileCount = _columns * (texture.Height / tileSize);
    }

    public Texture2D Texture { get; }

    /// <summary>Width and height of one tile, in texture pixels.</summary>
    public int TileSize { get; }

    public int TileCount { get; }

    /// <summary>Where tile <paramref name="index"/> is in <see cref="Texture"/>.</summary>
    public Rectangle SourceRectangle(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, TileCount);

        return new Rectangle(
            index % _columns * TileSize,
            index / _columns * TileSize,
            TileSize,
            TileSize);
    }
}
