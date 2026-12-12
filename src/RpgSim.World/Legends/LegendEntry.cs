using RpgSim.World.History;

namespace RpgSim.World.Legends;

/// <summary>
/// One line of an entry's history, as shown in the legends viewer: an event,
/// or (on a figure's page) a decision the figure made, with why.
/// </summary>
/// <param name="Date">When it happened, or when the decision was first made.</param>
/// <param name="Event">The event, or null for a decision.</param>
/// <param name="Text">What happened, with linked names.</param>
/// <param name="Detail">For a decision, why it was made; null for events.</param>
public sealed record LegendTimelineItem(GameDate Date, EventId? Event, LinkedLine Text, LinkedLine? Detail = null)
{
    /// <summary>Whether this line is a figure's decision rather than an event.</summary>
    public bool IsDecision => Event is null;
}

/// <summary>
/// One page of the legends: everything known about one people, settlement
/// or, later, figure. Built from the world after history has run.
/// </summary>
/// <param name="Ref">How links point at this entry.</param>
/// <param name="Title">The heading, such as "Ashford".</param>
/// <param name="Subtitle">A short line under the heading, such as "Human settlement, abandoned".</param>
/// <param name="Description">What the entry is and how it stands at the end of history, one paragraph per line.</param>
/// <param name="Timeline">Every event it took part in, oldest first.</param>
/// <param name="IsGone">Whether it no longer exists (an abandoned settlement, later a dead figure), so lists can grey it out.</param>
public sealed record LegendEntry(
    LegendRef Ref,
    string Title,
    string Subtitle,
    IReadOnlyList<LinkedLine> Description,
    IReadOnlyList<LegendTimelineItem> Timeline,
    bool IsGone);
