using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;

namespace RpgSim.World.Sites;

/// <summary>
/// A village or town of one people. Its inhabitants are numbers, not
/// individuals: the simulation tracks how many there are, their food and
/// their wealth. Named figures who live here are tracked separately.
/// </summary>
public sealed class Settlement : Site
{
    private readonly List<SiteId> _tradePartners = [];
    private readonly List<FigureId> _residents = [];

    public Settlement(SiteId id, string name, EntityKind people, RegionPosition position, int population, GameDate founded)
        : base(id, name, position)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentOutOfRangeException.ThrowIfNegative(population);

        People = people;
        Population = population;
        Founded = founded;
    }

    /// <summary>The kind of people living here, such as humans.</summary>
    public EntityKind People { get; }

    public GameDate Founded { get; }

    /// <summary>How many people live here.</summary>
    public int Population { get; set; }

    /// <summary>Stored food, in person-months (one unit feeds one person for one month).</summary>
    public double Food { get; set; }

    /// <summary>Accumulated wealth, in gold.</summary>
    public double Wealth { get; set; }

    /// <summary>Whether the settlement has been abandoned. An abandoned settlement no longer changes.</summary>
    public bool IsAbandoned => AbandonedBy is not null;

    /// <summary>The event in which the settlement was abandoned, or null while people live here.</summary>
    public EventId? AbandonedBy { get; private set; }

    /// <summary>Whether the settlement is currently in a famine (so a famine is logged once, not every month).</summary>
    public bool InFamine { get; set; }

    /// <summary>The most facts a settlement remembers.</summary>
    public const int KnowledgeCapacity = 40;

    /// <summary>
    /// What the settlement's people know of the world: news and places,
    /// passed along trade links and by travellers. Lost when it is abandoned.
    /// </summary>
    public KnowledgeStore Knowledge { get; } = new(KnowledgeCapacity);

    /// <summary>How many tales a settlement keeps telling, besides its news.</summary>
    public const int TaleCapacity = 10;

    /// <summary>
    /// The tales told here: the great events (a monster slain, a settlement
    /// burned) that its people go on telling for generations, kept apart from
    /// the news so newer news never pushes them out. Over time a tale becomes
    /// a legend, then a myth (see <see cref="TaleStages"/>).
    /// </summary>
    public KnowledgeStore Tales { get; } = new(TaleCapacity);

    /// <summary>Settlements this one trades with, in the order the trade began.</summary>
    public IReadOnlyList<SiteId> TradePartners => _tradePartners;

    /// <summary>Living figures whose home this is, in the order they arrived.</summary>
    public IReadOnlyList<FigureId> Residents => _residents;

    /// <summary>The figure who leads the settlement, or null while nobody does.</summary>
    public FigureId? LeaderId { get; private set; }

    /// <summary>The last leader before the current one, or null if there was none.</summary>
    public FigureId? FormerLeaderId { get; private set; }

    /// <summary>
    /// What left the settlement without a leader (its founding, or the old
    /// leader's death or departure), so the next leader's rise can cite it.
    /// Null while it has a leader.
    /// </summary>
    public EventId? LeadershipOpenedBy { get; private set; }

    /// <summary>Marks the settlement abandoned by <paramref name="abandonment"/>. Its figures must be moved out separately.</summary>
    public void Abandon(EventId abandonment)
    {
        AbandonedBy = abandonment;
        if (LeaderId is not null)
        {
            VacateLeadership(abandonment);
        }
    }

    /// <summary>Adds a figure who now lives here.</summary>
    public void AddResident(FigureId figure)
    {
        if (!_residents.Contains(figure))
        {
            _residents.Add(figure);
        }
    }

    /// <summary>
    /// Removes a figure who died or left. If it was the leader, the
    /// leadership is left open, citing <paramref name="cause"/>.
    /// </summary>
    public void RemoveResident(FigureId figure, EventId cause)
    {
        _residents.Remove(figure);
        if (LeaderId == figure)
        {
            VacateLeadership(cause);
        }
    }

    /// <summary>Leaves the settlement without a leader because of <paramref name="cause"/>.</summary>
    public void OpenLeadership(EventId cause)
    {
        if (LeaderId is not null)
        {
            throw new InvalidOperationException($"{Name} already has a leader.");
        }

        LeadershipOpenedBy = cause;
    }

    /// <summary>Makes <paramref name="figure"/>, a resident, the leader.</summary>
    public void SetLeader(FigureId figure)
    {
        if (!_residents.Contains(figure))
        {
            throw new InvalidOperationException($"{figure} does not live in {Name}, so it cannot lead it.");
        }

        LeaderId = figure;
        LeadershipOpenedBy = null;
    }

    private void VacateLeadership(EventId cause)
    {
        FormerLeaderId = LeaderId;
        LeaderId = null;
        LeadershipOpenedBy = cause;
    }

    /// <summary>Records a new trade partner. Adding one twice has no effect.</summary>
    public void AddTradePartner(SiteId partner)
    {
        if (!_tradePartners.Contains(partner))
        {
            _tradePartners.Add(partner);
        }
    }
}
