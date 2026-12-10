using RpgSim.World.History;

namespace RpgSim.World.Legends;

/// <summary>One event in an entry's history, as shown in the legends viewer.</summary>
public sealed record LegendTimelineItem(GameDate Date, EventId Event, LinkedLine Text);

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
