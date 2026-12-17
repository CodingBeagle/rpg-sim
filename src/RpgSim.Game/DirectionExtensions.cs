namespace RpgSim.Game;

/// <summary>The tile offsets of the <see cref="Direction"/> values.</summary>
public static class DirectionExtensions
{
    /// <summary>How far one step in <paramref name="direction"/> moves, in tiles.</summary>
    public static (int Dx, int Dy) Offset(this Direction direction) => direction switch
    {
        Direction.North => (0, -1),
        Direction.NorthEast => (1, -1),
        Direction.East => (1, 0),
        Direction.SouthEast => (1, 1),
        Direction.South => (0, 1),
        Direction.SouthWest => (-1, 1),
        Direction.West => (-1, 0),
        Direction.NorthWest => (-1, -1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Not a direction."),
    };
}
