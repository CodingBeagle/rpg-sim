using RpgSim.World.Figures;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Everything the world is at one moment of history: the map, the date, the
/// ages, the sites, the figures and the log of everything that happened so far. The history
/// simulation advances it one month at a time.
/// </summary>
public sealed class WorldState
{
    private readonly List<Site> _sites = [];
    private readonly List<Settlement> _settlements = [];
    private readonly List<Lair> _lairs = [];
    private readonly List<Figure> _figures = [];
    private readonly List<WorldAge> _ages = [];
    private readonly Dictionary<RegionPosition, SiteId> _siteAt = [];
    private readonly List<EventId> _tales = [];
    private readonly HashSet<EventId> _taleSet = [];

    public WorldState(RegionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;
    }

    public RegionMap Map { get; }

    /// <summary>The current month.</summary>
    public GameDate Date { get; set; } = GameDate.Start;

    public EventLog Events { get; } = new();

    /// <summary>The ages of the world so far, oldest first. The last one is the current age.</summary>
    public IReadOnlyList<WorldAge> Ages => _ages;

    /// <summary>Begins a new age; it must not begin before the current one.</summary>
    public void BeginAge(WorldAge age)
    {
        ArgumentNullException.ThrowIfNull(age);
        if (_ages.Count > 0 && age.Began.IsBefore(_ages[^1].Began))
        {
            throw new ArgumentException($"{age.Name} cannot begin before {_ages[^1].Name}.", nameof(age));
        }

        _ages.Add(age);
    }

    /// <summary>The age <paramref name="date"/> falls in, or null if it is before the first age.</summary>
    public WorldAge? AgeAt(GameDate date) => _ages.LastOrDefault(age => !date.IsBefore(age.Began));

    /// <summary>
    /// Every event that was ever told as a tale somewhere, in the order the
    /// first telling began, including tales nobody tells any more.
    /// </summary>
    public IReadOnlyList<EventId> Tales => _tales;

    /// <summary>Records that <paramref name="historyEvent"/> is told as a tale. Returns false if it already was.</summary>
    public bool AddTale(EventId historyEvent)
    {
        if (!_taleSet.Add(historyEvent))
        {
            return false;
        }

        _tales.Add(historyEvent);
        return true;
    }

    /// <summary>All sites ever made (settlements and lairs, abandoned and left ones included), in id order.</summary>
    public IReadOnlyList<Site> Sites => _sites;

    /// <summary>All settlements ever founded, abandoned ones included, in id order.</summary>
    public IReadOnlyList<Settlement> Settlements => _settlements;

    /// <summary>All lairs ever made, left ones included, in id order.</summary>
    public IReadOnlyList<Lair> Lairs => _lairs;

    /// <summary>The id the next added site must have.</summary>
    public SiteId NextSiteId => new(_sites.Count);

    /// <summary>The site with the given id.</summary>
    public Site SiteById(SiteId id) => _sites[id.Value];

    /// <summary>The settlement with the given id.</summary>
    /// <exception cref="ArgumentException">The site is not a settlement.</exception>
    public Settlement SettlementById(SiteId id) =>
        _sites[id.Value] as Settlement ?? throw new ArgumentException($"{_sites[id.Value]} ({id}) is not a settlement.", nameof(id));

    /// <summary>The lair with the given id.</summary>
    /// <exception cref="ArgumentException">The site is not a lair.</exception>
    public Lair LairById(SiteId id) =>
        _sites[id.Value] as Lair ?? throw new ArgumentException($"{_sites[id.Value]} ({id}) is not a lair.", nameof(id));

    /// <summary>Adds a newly founded settlement. Its id must be <see cref="NextSiteId"/>.</summary>
    public void AddSettlement(Settlement settlement)
    {
        AddSite(settlement);
        _settlements.Add(settlement);
    }

    /// <summary>Adds a newly made lair. Its id must be <see cref="NextSiteId"/>.</summary>
    public void AddLair(Lair lair)
    {
        AddSite(lair);
        _lairs.Add(lair);
    }

    /// <summary>The site in region <paramref name="position"/>, or null if there is none. A region holds at most one.</summary>
    public Site? SiteAt(RegionPosition position) =>
        _siteAt.TryGetValue(position, out var id) ? _sites[id.Value] : null;

    /// <summary>The settlement in region <paramref name="position"/>, abandoned or not, or null if there is none.</summary>
    public Settlement? SettlementAt(RegionPosition position) => SiteAt(position) as Settlement;

    private void AddSite(Site site)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (site.Id != NextSiteId)
        {
            throw new ArgumentException($"Site id {site.Id} is out of order; the next id is {NextSiteId}.", nameof(site));
        }

        if (_siteAt.ContainsKey(site.Position))
        {
            throw new ArgumentException($"There is already a site at {site.Position}.", nameof(site));
        }

        _sites.Add(site);
        _siteAt.Add(site.Position, site.Id);
    }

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
