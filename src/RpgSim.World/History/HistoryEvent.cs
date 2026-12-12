using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Something that happened: the permanent, true record of history. Each kind
/// of event is its own record type with typed details. Events never change
/// once logged.
/// </summary>
/// <param name="Id">Position in the event log.</param>
/// <param name="Date">When it happened.</param>
/// <param name="Causes">
/// Earlier events that led to this one, so chains such as "raid, then
/// revenge" can be followed back. Empty when nothing logged caused it.
/// </param>
public abstract record HistoryEvent(EventId Id, GameDate Date, IReadOnlyList<EventId> Causes)
{
    /// <summary>The sites this event involves, for building a site's timeline.</summary>
    public abstract IEnumerable<SiteId> Sites { get; }

    /// <summary>The figures this event involves, for building a figure's life story. Empty for most settlement events.</summary>
    public virtual IEnumerable<FigureId> Figures => [];

    /// <summary>
    /// Figures' decisions that led to this event, such as the choice to set
    /// out on the trip that ended in an arrival. Empty when no choice did.
    /// </summary>
    public IReadOnlyList<DecisionRef> Decisions { get; init; } = [];
}

/// <summary>
/// A new settlement was founded by <c>Settlers</c> people, either at the
/// start of history (no <c>Origin</c>) or by settlers from the
/// <c>Origin</c> settlement.
/// </summary>
public sealed record SettlementFounded(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, SiteId Settlement, SiteId? Origin, int Settlers)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => Origin is { } origin ? [Settlement, origin] : [Settlement];
}

/// <summary>Two settlements started trading with each other.</summary>
public sealed record TradeBegan(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, SiteId First, SiteId Second)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [First, Second];
}

/// <summary>A settlement ran out of food; <c>Deaths</c> people starved in the first month of the famine.</summary>
public sealed record FamineStruck(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, SiteId Settlement, int Deaths)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];
}

/// <summary>Too few people were left, and the survivors abandoned the settlement.</summary>
public sealed record SettlementAbandoned(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, SiteId Settlement)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];
}
