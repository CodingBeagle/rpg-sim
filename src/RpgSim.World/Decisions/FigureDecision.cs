using RpgSim.World.Figures;
using RpgSim.World.History;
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
