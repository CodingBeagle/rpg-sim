using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World.History;
using RpgSim.World.Local;

namespace RpgSim.Game;

/// <summary>
/// One character walking the world: where they stand and what time it is.
/// Play is turn-based: nothing happens until the player acts, and every step
/// passes <see cref="MinutesPerStep"/> on the clock. History stays frozen for
/// now; only the clock runs.
/// </summary>
public sealed class Adventure
{
    /// <summary>Minutes one step takes, straight or diagonal.</summary>
    public const int MinutesPerStep = 1;

    // Play starts at 08:00 on the first day after history ends.
    private const int StartHour = 8;

    private readonly TerrainField _field;

    private Adventure(TerrainField field, TilePosition position, GameDate clock)
    {
        _field = field;
        Position = position;
        Clock = clock;
    }

    /// <summary>The tile the character stands on.</summary>
    public TilePosition Position { get; private set; }

    /// <summary>The time now.</summary>
    public GameDate Clock { get; private set; }

    /// <summary>The ground the world is made of.</summary>
    public TerrainField Field => _field;

    /// <summary>The time play starts at when history ended at <paramref name="historyEnd"/>: 08:00 on the next day that begins a month.</summary>
    public static GameDate StartTime(GameDate historyEnd)
    {
        var day = historyEnd.IsStartOfMonth ? historyEnd : historyEnd.NextMonth();
        return day.AddMinutes(StartHour * GameDate.MinutesPerHour);
    }

    /// <summary>Whether a character could stand on <paramref name="tile"/>.</summary>
    public static bool CanStandOn(TerrainField field, TilePosition tile)
    {
        ArgumentNullException.ThrowIfNull(field);
        return !Passability.Blocks(field.At(tile).Terrain);
    }

    /// <summary>Starts play with the character on <paramref name="spawn"/> at <paramref name="clock"/>.</summary>
    /// <exception cref="ArgumentException">Nobody can stand on <paramref name="spawn"/>.</exception>
    public static Adventure Begin(TerrainField field, TilePosition spawn, GameDate clock)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (!CanStandOn(field, spawn))
        {
            throw new ArgumentException($"Nobody can stand on tile {spawn}: it is {field.At(spawn).Terrain}.", nameof(spawn));
        }

        return new Adventure(field, spawn, clock);
    }

    /// <summary>
    /// Takes one step in <paramref name="direction"/>. A blocked step does not
    /// move the character and takes no time, so bumping into a tree is free.
    /// </summary>
    /// <returns>Whether the character moved.</returns>
    public bool TryStep(Direction direction)
    {
        var (dx, dy) = direction.Offset();
        var target = new TilePosition(Position.X + dx, Position.Y + dy);
        if (!CanStandOn(_field, target))
        {
            return false;
        }

        Position = target;
        Clock = Clock.AddMinutes(MinutesPerStep);
        return true;
    }
}
