using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Kinds;

/// <summary>
/// Every <see cref="EntityKind"/> the simulation knows about, looked up by id.
/// Kinds are kept sorted by id, so code that loops over them behaves the same
/// whatever order the definition files were read in.
/// </summary>
public sealed class KindCatalog
{
    private readonly Dictionary<string, EntityKind> _byId;

    /// <exception cref="KindDefinitionException">Two kinds share an id.</exception>
    public KindCatalog(IEnumerable<EntityKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);

        All = [.. kinds.OrderBy(kind => kind.Id, StringComparer.Ordinal)];
        _byId = new Dictionary<string, EntityKind>(StringComparer.Ordinal);
        foreach (var kind in All)
        {
            if (!_byId.TryAdd(kind.Id, kind))
            {
                throw new KindDefinitionException($"Two kinds have the id '{kind.Id}'. Kind ids must be unique.");
            }
        }
    }

    /// <summary>All kinds, sorted by id.</summary>
    public IReadOnlyList<EntityKind> All { get; }

    /// <summary>The kind with the given id.</summary>
    /// <exception cref="KeyNotFoundException">No kind has that id.</exception>
    public EntityKind Get(string id) =>
        _byId.TryGetValue(id, out var kind)
            ? kind
            : throw new KeyNotFoundException($"There is no kind with the id '{id}'.");

    /// <summary>Looks up a kind by id, returning false if there is none.</summary>
    public bool TryGet(string id, out EntityKind? kind) => _byId.TryGetValue(id, out kind);
}
