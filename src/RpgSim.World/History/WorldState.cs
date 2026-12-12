using RpgSim.World.Figures;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Everything the world is at one moment of history: the map, the date, the
/// settlements and the log of everything that happened so far. The history
/// simulation advances it one month at a time.
/// </summary>
public sealed class WorldState
{
    private readonly List<Settlement> _settlements = [];
    private readonly List<Figure> _figures = [];
    private readonly Dictionary<RegionPosition, SiteId> _settlementAt = [];

    public WorldState(RegionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;
    }

    public RegionMap Map { get; }

    /// <summary>The current month.</summary>
    public GameDate Date { get; set; } = GameDate.Start;

    public EventLog Events { get; } = new();

    /// <summary>All settlements ever founded, abandoned ones included, in id order.</summary>
    public IReadOnlyList<Settlement> Settlements => _settlements;

    /// <summary>The id the next added settlement must have.</summary>
    public SiteId NextSiteId => new(_settlements.Count);

    /// <summary>The settlement with the given id.</summary>
    public Settlement SettlementById(SiteId id) => _settlements[id.Value];

    /// <summary>Adds a newly founded settlement. Its id must be <see cref="NextSiteId"/>.</summary>
    public void AddSettlement(Settlement settlement)
    {
        ArgumentNullException.ThrowIfNull(settlement);
        if (settlement.Id != NextSiteId)
        {
            throw new ArgumentException(
                $"Settlement id {settlement.Id} is out of order; the next id is {NextSiteId}.", nameof(settlement));
        }

        if (_settlementAt.ContainsKey(settlement.Position))
        {
            throw new ArgumentException($"There is already a settlement at {settlement.Position}.", nameof(settlement));
        }

        _settlements.Add(settlement);
        _settlementAt.Add(settlement.Position, settlement.Id);
    }

    /// <summary>The settlement in region <paramref name="position"/>, abandoned or not, or null if there is none. A region holds at most one.</summary>
    public Settlement? SettlementAt(RegionPosition position) =>
        _settlementAt.TryGetValue(position, out var id) ? _settlements[id.Value] : null;

    /// <summary>All figures who ever lived, the dead included, in id order.</summary>
    public IReadOnlyList<Figure> Figures => _figures;

    /// <summary>The id the next added figure must have.</summary>
    public FigureId NextFigureId => new(_figures.Count);

    /// <summary>The figure with the given id.</summary>
    public Figure FigureById(FigureId id) => _figures[id.Value];

    /// <summary>Adds a new figure. Its id must be <see cref="NextFigureId"/>.</summary>
    public void AddFigure(Figure figure)
    {
        ArgumentNullException.ThrowIfNull(figure);
        if (figure.Id != NextFigureId)
        {
            throw new ArgumentException(
                $"Figure id {figure.Id} is out of order; the next id is {NextFigureId}.", nameof(figure));
        }

        _figures.Add(figure);
    }
}
