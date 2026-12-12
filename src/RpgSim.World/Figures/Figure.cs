using RpgSim.World.Decisions;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Figures;

/// <summary>
/// A named individual simulated in full: settlement leaders, notables and
/// their families now, and adventurers and monsters in later steps. Ordinary
/// people are not figures; they are population numbers in a settlement.
/// The simulation changes a figure's home, whereabouts, purse, knowledge,
/// death and relationships; the rest is fixed at birth.
/// </summary>
public sealed class Figure
{
    private readonly List<Relationship> _relationships = [];
    private readonly List<SiteId> _knownSites = [];

    /// <param name="id">The figure's id, the next free one in the world.</param>
    /// <param name="givenName">The figure's own name, such as "Edda".</param>
    /// <param name="birthplace">Where the figure was born or first appeared, or null if nowhere in particular.</param>
    /// <param name="birthplaceName">The name of <paramref name="birthplace"/>, used in the display name.</param>
    /// <param name="kind">What the figure is.</param>
    /// <param name="born">When the figure was born; before the start of history for figures who appear as adults.</param>
    /// <param name="lifespanMonths">The age, in months, at which the figure dies of old age.</param>
    /// <param name="personality">The figure's trait values.</param>
    /// <param name="sex">The figure's sex.</param>
    public Figure(
        FigureId id,
        string givenName,
        SiteId? birthplace,
        string? birthplaceName,
        EntityKind kind,
        GameDate born,
        int lifespanMonths,
        Personality personality,
        Sex sex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(givenName);
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(personality);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lifespanMonths);

        Id = id;
        GivenName = givenName;
        Birthplace = birthplace;
        Name = birthplaceName is null ? givenName : $"{givenName} of {birthplaceName}";
        Kind = kind;
        Born = born;
        LifespanMonths = lifespanMonths;
        Personality = personality;
        Sex = sex;
    }

    public FigureId Id { get; }

    /// <summary>The figure's own name, such as "Edda". Unique among figures with the same birthplace.</summary>
    public string GivenName { get; }

    /// <summary>Display name, such as "Edda of Goldmere": the given name and the birthplace.</summary>
    public string Name { get; }

    /// <summary>Where the figure was born or first appeared, or null if nowhere in particular.</summary>
    public SiteId? Birthplace { get; }

    public EntityKind Kind { get; }

    public GameDate Born { get; }

    /// <summary>The age, in months, at which this figure dies of old age, rolled at birth.</summary>
    public int LifespanMonths { get; }

    public Personality Personality { get; }

    public Sex Sex { get; }

    /// <summary>When the figure died, or null while alive.</summary>
    public GameDate? Died { get; set; }

    public bool IsAlive => Died is null;

    /// <summary>The settlement the figure lives in, or null if it has none.</summary>
    public SiteId? Home { get; set; }

    /// <summary>The region the figure is in.</summary>
    public RegionPosition Position { get; set; }

    /// <summary>Gold the figure owns, earned on trading trips.</summary>
    public double Wealth { get; set; }

    /// <summary>
    /// The trip the figure is on, or null while it is at home or has nowhere
    /// to go. Cleared when it arrives or gives the trip up.
    /// </summary>
    public Journey? Journey { get; set; }

    /// <summary>
    /// When the figure last came home from a trip, or null if it never went
    /// on one. A figure just back is in no hurry to set out again.
    /// </summary>
    public GameDate? CameHome { get; set; }

    /// <summary>
    /// Settlements the figure knows of by its own experience, in the order it
    /// learned of them: where it was born and lived, and what it saw on its
    /// travels. Its home's trade partners are known too, through its home.
    /// </summary>
    public IReadOnlyList<SiteId> KnownSites => _knownSites;

    /// <summary>Adds <paramref name="site"/> to what the figure knows. Returns whether it was new.</summary>
    public bool Learn(SiteId site)
    {
        if (_knownSites.Contains(site))
        {
            return false;
        }

        _knownSites.Add(site);
        return true;
    }

    /// <summary>Every choice the figure made, with its reasons, oldest first.</summary>
    public DecisionLog Decisions { get; } = new();

    /// <summary>Every tie to another figure, in the order they formed.</summary>
    public IReadOnlyList<Relationship> Relationships => _relationships;

    /// <summary>Age in whole years on <paramref name="date"/>.</summary>
    public int AgeInYears(GameDate date) => (date.MonthsSinceStart - Born.MonthsSinceStart) / GameDate.MonthsPerYear;

    /// <summary>Whether the figure is old enough to act on its own on <paramref name="date"/>.</summary>
    public bool IsAdult(GameDate date) => AgeInYears(date) >= Kind.AdultAgeYears;

    /// <summary>The ids of every figure tied to this one by <paramref name="type"/>.</summary>
    public IEnumerable<FigureId> Related(RelationshipType type) =>
        _relationships.Where(r => r.Type == type).Select(r => r.Other);

    /// <summary>Whether this figure has any tie to <paramref name="other"/>.</summary>
    public bool IsRelatedTo(FigureId other) => _relationships.Any(r => r.Other == other);

    /// <summary>
    /// Records a tie from this figure's side. The other figure needs the
    /// matching tie added too; <see cref="Link"/> does both.
    /// </summary>
    public void AddRelationship(Relationship relationship) => _relationships.Add(relationship);

    /// <summary>Ties two figures together, each from its own side (parent and child, or both partners, or both friends).</summary>
    public static void Link(Figure first, RelationshipType firstToSecond, Figure second, RelationshipType secondToFirst)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        first.AddRelationship(new Relationship(second.Id, firstToSecond));
        second.AddRelationship(new Relationship(first.Id, secondToFirst));
    }

    public override string ToString() => Name;
}
