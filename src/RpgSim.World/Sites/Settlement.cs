using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.World.Sites;

/// <summary>
/// A village or town of one people. Its inhabitants are numbers, not
/// individuals: the simulation tracks how many there are, their food and
/// their wealth. Named figures who live here are tracked separately.
/// </summary>
public sealed class Settlement
{
    private readonly List<SiteId> _tradePartners = [];

    public Settlement(SiteId id, string name, EntityKind people, RegionPosition position, int population, GameDate founded)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentOutOfRangeException.ThrowIfNegative(population);

        Id = id;
        Name = name;
        People = people;
        Position = position;
        Population = population;
        Founded = founded;
    }

    public SiteId Id { get; }

    public string Name { get; }

    /// <summary>The kind of people living here, such as humans.</summary>
    public EntityKind People { get; }

    /// <summary>The region the settlement is in.</summary>
    public RegionPosition Position { get; }

    public GameDate Founded { get; }

    /// <summary>How many people live here.</summary>
    public int Population { get; set; }

    /// <summary>Stored food, in person-months (one unit feeds one person for one month).</summary>
    public double Food { get; set; }

    /// <summary>Accumulated wealth, in gold.</summary>
    public double Wealth { get; set; }

    /// <summary>Whether the settlement has been abandoned. An abandoned settlement no longer changes.</summary>
    public bool IsAbandoned { get; set; }

    /// <summary>Whether the settlement is currently in a famine (so a famine is logged once, not every month).</summary>
    public bool InFamine { get; set; }

    /// <summary>Settlements this one trades with, in the order the trade began.</summary>
    public IReadOnlyList<SiteId> TradePartners => _tradePartners;

    /// <summary>Records a new trade partner. Adding one twice has no effect.</summary>
    public void AddTradePartner(SiteId partner)
    {
        if (!_tradePartners.Contains(partner))
        {
            _tradePartners.Add(partner);
        }
    }

    public override string ToString() => Name;
}
