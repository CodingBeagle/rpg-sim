using Microsoft.Xna.Framework;

namespace RpgSim.Rendering;

/// <summary>
/// Works out which cells of a grid (tiles or regions) are on screen, so
/// renderers draw only those and their cost follows the screen size rather
/// than the map size.
/// </summary>
internal static class GridCulling
{
    /// <summary>
    /// The cells of a <paramref name="columns"/> × <paramref name="rows"/> grid
    /// whose squares of <paramref name="cellSize"/> world pixels overlap
    /// <paramref name="area"/> (in world pixels), clipped to the grid.
    /// </summary>
    public static Rectangle VisibleCells(int columns, int rows, int cellSize, Rectangle area)
    {
        int left = Math.Max(0, FloorDiv(area.Left, cellSize));
        int top = Math.Max(0, FloorDiv(area.Top, cellSize));
        int right = Math.Min(columns, FloorDiv(area.Right - 1, cellSize) + 1);
        int bottom = Math.Min(rows, FloorDiv(area.Bottom - 1, cellSize) + 1);
        return new Rectangle(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    // Integer division that rounds towards negative infinity, so the camera
    // can look past the top-left edge of the grid.
    private static int FloorDiv(int value, int divisor) => (int)Math.Floor((double)value / divisor);
}
