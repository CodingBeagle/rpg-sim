using RpgSim.World.Figures;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

// Events in the lives of named figures. Each lists the figures and sites it
// involves, so a figure's or a settlement's story can be read from the log.

/// <summary>A grown member of <c>Settlement</c> rose to prominence and is now followed as a figure.</summary>
public sealed record FigureEmerged(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId Settlement)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => [Figure];
}

/// <summary>How a new leader came to the seat.</summary>
public enum Succession
{
    /// <summary>The settlement had no leader before.</summary>
    First,

    /// <summary>The eldest adult child of the last leader inherited it.</summary>
    Child,

    /// <summary>The last leader's surviving partner took it.</summary>
    Partner,

    /// <summary>The figure in the settlement best suited by ambition and loyalty was chosen.</summary>
    Chosen,

    /// <summary>No figure could take it, and someone rose from the people to lead.</summary>
    Risen,
}

/// <summary>
/// <c>Figure</c> became leader of <c>Settlement</c>, after
/// <c>Predecessor</c> if there was one, by the rule in <c>How</c>. The
/// causes name what left the seat empty (the founding or the old leader's
/// death), and the new leader's emergence if it rose to lead.
/// </summary>
public sealed record BecameLeader(
    EventId Id,
    GameDate Date,
    IReadOnlyList<EventId> Causes,
    FigureId Figure,
    SiteId Settlement,
    FigureId? Predecessor,
    Succession How)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => Predecessor is { } predecessor ? [Figure, predecessor] : [Figure];
}

/// <summary>A figure died of old age at <c>AgeYears</c>.</summary>
public sealed record FigureDied(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId? Home, int AgeYears)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => Home is { } home ? [home] : [];

    public override IEnumerable<FigureId> Figures => [Figure];
}

/// <summary>Two figures who live in the same settlement became close friends.</summary>
public sealed record FriendshipFormed(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId First, FigureId Second, SiteId Settlement)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => [First, Second];
}

/// <summary>Two figures became partners for life.</summary>
public sealed record PartnersJoined(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId First, FigureId Second, SiteId Settlement)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => [First, Second];
}

/// <summary>A child, <c>Figure</c>, was born to two partners in <c>Settlement</c>.</summary>
public sealed record FigureBorn(
    EventId Id,
    GameDate Date,
    IReadOnlyList<EventId> Causes,
    FigureId Figure,
    FigureId Mother,
    FigureId Father,
    SiteId Settlement)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => [Figure, Mother, Father];
}

/// <summary>
/// A figure left <c>From</c> to live in <c>To</c>, or to wander with no home
/// when <c>To</c> is null. <c>From</c> is null when a homeless figure
/// settled down.
/// </summary>
public sealed record FigureMoved(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId? From, SiteId? To)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => new[] { From, To }.OfType<SiteId>();

    public override IEnumerable<FigureId> Figures => [Figure];
}

/// <summary>
/// A figure on a trading trip arrived in <c>Settlement</c> and traded,
/// earning <c>Gold</c> for itself and as much for its <c>Home</c>, if it has one.
/// </summary>
public sealed record FigureTraded(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId Settlement, SiteId? Home, double Gold)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => Home is { } home ? [Settlement, home] : [Settlement];

    public override IEnumerable<FigureId> Figures => [Figure];
}

/// <summary>A figure came back to its <c>Home</c> from a trip.</summary>
public sealed record FigureReturned(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId Home)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Home];

    public override IEnumerable<FigureId> Figures => [Figure];
}
