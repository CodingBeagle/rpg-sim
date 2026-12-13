using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Decisions;

/// <summary>
/// One choice a figure made, with why: the action it took, its score, the
/// best options it passed over, and the reasons that tipped it. Each kind of
/// action has its own subtype with its own details, as events do. Decisions
/// never change once made.
/// </summary>
/// <param name="Figure">Who decided.</param>
/// <param name="Date">The month the choice was first made.</param>
/// <param name="Score">The chosen option's score.</param>
/// <param name="Alternatives">The next best options, best first (at most two).</param>
/// <param name="Reasons">What drove the choice, most important first, such as "protect home (loyalty 82)".</param>
public abstract record FigureDecision(
    FigureId Figure, GameDate Date, double Score, IReadOnlyList<ConsideredOption> Alternatives, IReadOnlyList<string> Reasons)
{
    /// <summary>The action's id, such as <c>"rest"</c>. Kinds list the actions their members can take by these ids.</summary>
    public abstract string Action { get; }

    /// <summary>The site the choice was about, if any.</summary>
    public virtual SiteId? Target => null;

    /// <summary>
    /// Events that led to this choice, such as the killing behind a grudge
    /// that drives a revenge hunt. Empty when only personality drove it.
    /// </summary>
    public IReadOnlyList<EventId> Causes { get; init; } = [];

    /// <summary>
    /// Whether <paramref name="other"/>, made the next month, is the same
    /// choice for the same reasons, so the log can extend this one instead of
    /// adding a new entry. Scores may differ a little from month to month.
    /// </summary>
    public virtual bool IsSameChoiceAs(FigureDecision other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return other.GetType() == GetType()
            && other.Target == Target
            && other.Reasons.SequenceEqual(Reasons)
            && other.Causes.SequenceEqual(Causes);
    }
}

/// <summary>The figure stayed at home, in <c>Home</c>, for the month.</summary>
public sealed record StayedHome(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    SiteId Home)
    : FigureDecision(Figure, Date, Score, Alternatives, Reasons)
{
    /// <summary>The id of the stay-home action.</summary>
    public const string ActionId = "rest";

    public override string Action => ActionId;

    public override SiteId? Target => Home;
}

/// <summary>
/// A month on the road: the figure chose to travel toward somewhere, and
/// went from <c>From</c> through the regions in <c>Path</c> (the last one is
/// where it stopped), seeing the settlements in <c>Seen</c> for the first
/// time. <c>SetOut</c> is true in the month it set out for this goal, false
/// while it kept going. Every month on the road is its own entry, since the
/// figure is somewhere new each time.
/// </summary>
public abstract record TravelDecision(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen)
    : FigureDecision(Figure, Date, Score, Alternatives, Reasons)
{
    /// <summary>Where the figure was at the end of the month.</summary>
    public RegionPosition End => Path.Count > 0 ? Path[^1] : From;

    /// <summary>Never: a figure on the road is somewhere new every month, so each month is its own entry.</summary>
    public override bool IsSameChoiceAs(FigureDecision other) => false;
}

/// <summary>The figure travelled to explore, heading for the region <c>Goal</c>.</summary>
public sealed record Explored(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    RegionPosition Goal)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the explore action.</summary>
    public const string ActionId = "explore";

    public override string Action => ActionId;
}

/// <summary>
/// A monster set out for, or flew on toward, region <c>Goal</c> to make a
/// new lair there, leaving its old one.
/// </summary>
public sealed record MovedLair(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    RegionPosition Goal)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the move-lair action.</summary>
    public const string ActionId = "move-lair";

    public override string Action => ActionId;
}

/// <summary>The figure flew or travelled toward <c>Target</c> to raid it.</summary>
public sealed record TravelledToRaid(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    SiteId Victim)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the raid action.</summary>
    public const string ActionId = "raid";

    public override string Action => ActionId;

    public override SiteId? Target => Victim;
}

/// <summary>
/// The figure travelled toward the lair <c>Lair</c> to hunt its owner,
/// <c>Quarry</c>, or waited there for it (an empty path at the lair).
/// </summary>
public sealed record TravelledToHunt(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    SiteId Lair,
    FigureId Quarry)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the hunt action.</summary>
    public const string ActionId = "hunt";

    public override string Action => ActionId;

    public override SiteId? Target => Lair;
}

/// <summary>
/// The figure went along with <c>Leader</c>'s hunting party toward the lair
/// <c>Lair</c> this month, ending in <c>At</c>. It made no choice of its own
/// while it followed.
/// </summary>
public sealed record FollowedHunt(
    FigureId Figure,
    GameDate Date,
    IReadOnlyList<string> Reasons,
    FigureId Leader,
    SiteId Lair,
    RegionPosition At)
    : FigureDecision(Figure, Date, 0.0, [], Reasons)
{
    /// <summary>The id recorded for following a hunt; it is not an action anyone chooses.</summary>
    public const string ActionId = "follow-hunt";

    public override string Action => ActionId;

    public override SiteId? Target => Lair;

    // Each month on the road is its own entry.
    public override bool IsSameChoiceAs(FigureDecision other) => false;
}

/// <summary>The figure travelled toward <c>Destination</c> to trade there.</summary>
public sealed record TravelledToTrade(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    SiteId Destination)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the visit action.</summary>
    public const string ActionId = "visit";

    public override string Action => ActionId;

    public override SiteId? Target => Destination;
}

/// <summary>The figure travelled toward <c>NewHome</c> to live there.</summary>
public sealed record TravelledToSettle(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    SiteId NewHome)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the move home action.</summary>
    public const string ActionId = "move-home";

    public override string Action => ActionId;

    public override SiteId? Target => NewHome;
}

/// <summary>The figure travelled back toward its <c>Home</c>.</summary>
public sealed record TravelledHome(
    FigureId Figure,
    GameDate Date,
    double Score,
    IReadOnlyList<ConsideredOption> Alternatives,
    IReadOnlyList<string> Reasons,
    bool SetOut,
    RegionPosition From,
    IReadOnlyList<RegionPosition> Path,
    IReadOnlyList<SiteId> Seen,
    SiteId Home)
    : TravelDecision(Figure, Date, Score, Alternatives, Reasons, SetOut, From, Path, Seen)
{
    /// <summary>The id of the go home action.</summary>
    public const string ActionId = "go-home";

    public override string Action => ActionId;

    public override SiteId? Target => Home;
}
