using RpgSim.World.Figures;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

// Events of the world's ages and of its legendary monsters.

/// <summary>A new age of the world began, such as the Age of Peoples when the first peoples appeared.</summary>
public sealed record AgeBegan(EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, string Age)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [];
}

/// <summary>A grown monster such as a dragon appeared in <c>Region</c>; monsters do not breed.</summary>
public sealed record MonsterAppeared(EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, RegionPosition Region)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => [];

    public override IEnumerable<FigureId> Figures => [Figure];
}

/// <summary>
/// <c>Figure</c> made <c>Lair</c> its den, leaving <c>Former</c> empty if it
/// had one. A first lair is caused by the monster's appearance.
/// </summary>
public sealed record LairMade(
    EventId Id, GameDate Date, IReadOnlyList<EventId> Causes, FigureId Figure, SiteId Lair, SiteId? Former)
    : HistoryEvent(Id, Date, Causes)
{
    public override IEnumerable<SiteId> Sites => Former is { } former ? [Lair, former] : [Lair];

    public override IEnumerable<FigureId> Figures => [Figure];
}
