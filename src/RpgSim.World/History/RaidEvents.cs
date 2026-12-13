using RpgSim.World.Figures;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>How a raid on a settlement ended.</summary>
public enum RaidOutcome
{
    /// <summary>The settlement drove the raider off, wounded.</summary>
    Repelled,

    /// <summary>The raider took some of the settlement's gold and killed a few people.</summary>
    Looted,

    /// <summary>The raider took much of the gold and killed many; the settlement may be left in ruins.</summary>
    Burned,

    /// <summary>The settlement killed the raider.</summary>
    RaiderSlain,
}

/// <summary>
/// <c>Raider</c> attacked <c>Settlement</c>: the outcome, how many of its
/// people died (<c>Killed</c>), the gold taken to the raider's hoard and the
/// raider's health afterwards. Named figures who died get their own
/// <see cref="FigureKilled"/> events, caused by this one.
/// </summary>
public sealed record SettlementRaided(
    EventId Id,
    GameDate Date,
    IReadOnlyList<EventId> Causes,
    FigureId Raider,
    SiteId Settlement,
    RaidOutcome Outcome,
    int Killed,
    double Gold,
    Health RaiderHealth)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Settlement];

    public override IEnumerable<FigureId> Figures => [Raider];
}

/// <summary>
/// <c>Figure</c> was killed at <c>Place</c>: by <c>Killer</c>, or, when
/// that is null, by the people of the place defending it. The cause is the
/// fight it died in.
/// </summary>
public sealed record FigureKilled(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, FigureId? Killer, SiteId Place)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [Place];

    public override IEnumerable<FigureId> Figures => Killer is { } killer ? [Figure, killer] : [Figure];
}

/// <summary>How a hunting party's attack on a monster in its lair ended.</summary>
public enum HuntOutcome
{
    /// <summary>The party killed the monster.</summary>
    MonsterSlain,

    /// <summary>The party wounded the monster but was driven off.</summary>
    MonsterWounded,

    /// <summary>The monster drove the party off.</summary>
    PartyDrivenOff,
}

/// <summary>
/// <c>Hunter</c> led a party of <c>Fighters</c> (itself, <c>Companions</c>
/// and fighters from its home <c>From</c>) against <c>Monster</c> in its lair
/// <c>Lair</c>: the outcome, how many of the party died (<c>Killed</c>), the
/// gold carried off and the monster's health afterwards. Named figures who
/// died get their own <see cref="FigureKilled"/> events, caused by this one.
/// </summary>
public sealed record LairAttacked(
    EventId Id,
    GameDate Date,
    IReadOnlyList<EventId> Causes,
    FigureId Hunter,
    IReadOnlyList<FigureId> Companions,
    SiteId? From,
    FigureId Monster,
    SiteId Lair,
    HuntOutcome Outcome,
    int Fighters,
    int Killed,
    double Gold,
    Health MonsterHealth)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => From is { } from ? [Lair, from] : [Lair];

    public override IEnumerable<FigureId> Figures => [Hunter, .. Companions, Monster];
}
