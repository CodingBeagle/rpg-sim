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

        _settlements.Add(settlement);
    }
}
