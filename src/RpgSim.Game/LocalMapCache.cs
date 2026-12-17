using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World;
using RpgSim.World.Local;

namespace RpgSim.Game;

/// <summary>
/// The local maps around the character: the sub-region they stand in and the
/// eight around it, so the edge of the world never shows while walking.
/// Maps further away are dropped and generated again if the character returns.
/// </summary>
public sealed class LocalMapCache
{
    private readonly TerrainField _field;
    private readonly Dictionary<SubRegionPosition, TileMap> _maps = [];

    public LocalMapCache(TerrainField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        _field = field;
    }

    /// <summary>The maps loaded now, with their sub-regions.</summary>
    public IReadOnlyDictionary<SubRegionPosition, TileMap> Loaded => _maps;

    /// <summary>Loads the 3 × 3 sub-regions around <paramref name="centre"/> and drops the rest.</summary>
    public void KeepAround(SubRegionPosition centre)
    {
        var wanted = new HashSet<SubRegionPosition>();
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                wanted.Add(new SubRegionPosition(centre.X + dx, centre.Y + dy));
            }
        }

        foreach (var position in _maps.Keys.Where(position => !wanted.Contains(position)).ToList())
        {
            _maps.Remove(position);
        }

        foreach (var position in wanted)
        {
            if (!_maps.ContainsKey(position))
            {
                _maps[position] = LocalMapGenerator.Generate(_field, position);
            }
        }
    }
}
