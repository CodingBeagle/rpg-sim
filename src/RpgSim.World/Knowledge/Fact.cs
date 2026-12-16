using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Knowledge;

/// <summary>What a fact is about: one event, or one place. A holder knows at most one fact per subject.</summary>
public readonly record struct FactSubject(FactSubjectKind Kind, int Id)
{
    public static FactSubject Of(EventId historyEvent) => new(FactSubjectKind.Event, historyEvent.Value);

    public static FactSubject Of(SiteId site) => new(FactSubjectKind.Place, site.Value);
}

/// <summary>Whether a fact is about an event or a place.</summary>
public enum FactSubjectKind
{
    Event,
    Place,
}

/// <summary>
/// Who passed a fact on: a settlement, a figure, or nobody (it was seen or
/// lived through first-hand).
/// </summary>
public readonly record struct FactSource(SiteId? Settlement, FigureId? Figure)
{
    /// <summary>Seen or lived through, not told.</summary>
    public static FactSource FirstHand => default;

    public static FactSource From(SiteId settlement) => new(settlement, null);

    public static FactSource From(FigureId figure) => new(null, figure);

    public bool IsFirstHand => Settlement is null && Figure is null;
}

/// <summary>
/// Something a settlement or figure knows, and how it came to know it.
/// Facts are always true for now: they point at the real event or place.
/// <c>Hops</c> counts the retellings (0 for first-hand), so distortion can
/// be added later. <c>Salience</c> is how interesting the fact is: more
/// interesting facts are passed on first and forgotten last.
/// </summary>
/// <param name="LearnedOn">When the holder learned it.</param>
/// <param name="Source">Who told the holder, or first-hand.</param>
/// <param name="Hops">How many times it was retold before reaching the holder.</param>
/// <param name="Salience">How interesting it is, from 0 to 100.</param>
public abstract record Fact(GameDate LearnedOn, FactSource Source, int Hops, int Salience)
{
    /// <summary>What the fact is about.</summary>
    public abstract FactSubject Subject { get; }

    /// <summary>How old the news is: when the event happened, or when the place was last seen.</summary>
    public abstract GameDate Dated { get; }

    /// <summary>The same fact as heard from <paramref name="teller"/> on <paramref name="date"/>: one more hop.</summary>
    public Fact RetoldBy(FactSource teller, GameDate date) => this with { LearnedOn = date, Source = teller, Hops = Hops + 1 };
}

/// <summary>Knowing that an event happened. The details are in the event itself, since facts are always true for now.</summary>
public sealed record EventFact(GameDate LearnedOn, FactSource Source, int Hops, int Salience, EventId Event, GameDate Happened)
    : Fact(LearnedOn, Source, Hops, Salience)
{
    public override FactSubject Subject => FactSubject.Of(Event);

    public override GameDate Dated => Happened;
}

/// <summary>
/// Knowing that a settlement exists, where, and how big and rich it was
/// <c>AsOf</c> the last time someone saw it. Those numbers grow stale as
/// the news travels.
/// </summary>
public sealed record PlaceFact(
    GameDate LearnedOn, FactSource Source, int Hops, int Salience, SiteId Site, RegionPosition Position, int Population, double Wealth, GameDate AsOf)
    : Fact(LearnedOn, Source, Hops, Salience)
{
    public override FactSubject Subject => FactSubject.Of(Site);

    public override GameDate Dated => AsOf;
}

/// <summary>
/// A tale a settlement tells of an event. Unlike news, a tale drifts as it is
/// retold: <c>Scale</c> is how much bigger its numbers (gold, the dead) have
/// grown, and its hops decide how blurred its places and names are (see
/// <see cref="TaleDrift"/>). It still points at the true event.
/// </summary>
/// <param name="LearnedOn">When the holder learned it.</param>
/// <param name="Source">Who told the holder, or first-hand.</param>
/// <param name="Hops">How many times it was retold before reaching the holder.</param>
/// <param name="Salience">How interesting it is, from 0 to 100.</param>
/// <param name="Event">The true event the tale tells of.</param>
/// <param name="Happened">When the event happened.</param>
/// <param name="Scale">What the true numbers are multiplied by in this telling; 1 when seen first-hand.</param>
public sealed record TaleFact(GameDate LearnedOn, FactSource Source, int Hops, int Salience, EventId Event, GameDate Happened, double Scale)
    : Fact(LearnedOn, Source, Hops, Salience)
{
    public override FactSubject Subject => FactSubject.Of(Event);

    public override GameDate Dated => Happened;
}
