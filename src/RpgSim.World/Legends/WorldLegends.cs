using System.Globalization;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.World.Legends;

/// <summary>
/// The legends of a world: one entry for the world itself, one per people,
/// one per settlement and one per figure that ever existed, and one per
/// tale ever told, each with a description and
/// its full history. Built once, after history has run, and read by the
/// legends viewer.
/// </summary>
public sealed partial class WorldLegends
{
    // How many settlements the overview names as the largest and richest.
    private const int TopListLength = 5;

    private readonly Dictionary<LegendRef, LegendEntry> _byRef;

    private WorldLegends(IReadOnlyList<LegendEntry> entries)
    {
        Entries = entries;
        _byRef = entries.ToDictionary(entry => entry.Ref);
    }

    /// <summary>
    /// Every entry: the world first, then peoples, creatures, settlements,
    /// lairs and figures, each group by title, then the tales, oldest first.
    /// </summary>
    public IReadOnlyList<LegendEntry> Entries { get; }

    /// <summary>Builds the legends of <paramref name="world"/> as it stands now.</summary>
    public static WorldLegends Build(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);

        var timelines = Timelines(world);
        var tellers = Tellers(world);
        var peoples = world.Settlements.Select(s => s.People).Distinct().OrderBy(p => p.PluralName, StringComparer.Ordinal).ToList();
        var creatures = world.Figures
            .Select(f => f.Kind)
            .Where(kind => kind.Category != KindCategory.People)
            .Distinct()
            .OrderBy(kind => kind.PluralName, StringComparer.Ordinal)
            .ToList();

        var entries = new List<LegendEntry> { WorldEntry(world, peoples, creatures, timelines, tellers) };
        entries.AddRange(peoples.Select(people => PeopleEntry(world, people, timelines)));
        entries.AddRange(creatures.Select(creature => CreatureEntry(world, creature, timelines)));
        entries.AddRange(world.Settlements
            .OrderBy(s => s.Name, StringComparer.Ordinal)
            .Select(settlement => SettlementEntry(world, settlement, timelines)));
        entries.AddRange(world.Lairs
            .OrderBy(l => l.Name, StringComparer.Ordinal)
            .Select(lair => LairEntry(world, lair, timelines)));
        entries.AddRange(world.Figures
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .ThenBy(f => f.Id.Value)
            .Select(figure => FigureEntry(world, figure, timelines)));
        entries.AddRange(TaleEntries(world, tellers));

        return new WorldLegends(entries);
    }

    /// <summary>The entry <paramref name="target"/> points at.</summary>
    public LegendEntry Get(LegendRef target) =>
        _byRef.TryGetValue(target, out var entry) ? entry : throw new KeyNotFoundException($"No legends entry {target}.");

    /// <summary>Whether there is an entry for <paramref name="target"/>.</summary>
    public bool Contains(LegendRef target) => _byRef.ContainsKey(target);

    /// <summary>
    /// The entries whose title contains <paramref name="query"/>, ignoring
    /// case, in the usual order. An empty query matches everything.
    /// </summary>
    public IReadOnlyList<LegendEntry> Search(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        string trimmed = query.Trim();
        return trimmed.Length == 0
            ? Entries
            : [.. Entries.Where(entry => entry.Title.Contains(trimmed, StringComparison.OrdinalIgnoreCase))];
    }

    // Every entry's history, from one pass over the log.
    private static Dictionary<LegendRef, List<LegendTimelineItem>> Timelines(WorldState world)
    {
        var timelines = new Dictionary<LegendRef, List<LegendTimelineItem>>();
        void AddTo(LegendRef target, LegendTimelineItem item)
        {
            if (!timelines.TryGetValue(target, out var list))
            {
                list = [];
                timelines[target] = list;
            }

            list.Add(item);
        }

        foreach (var historyEvent in world.Events.All)
        {
            var item = new LegendTimelineItem(historyEvent.Date, historyEvent.Id, HistoryText.Sentence(historyEvent, world));
            foreach (var site in historyEvent.Sites.Distinct())
            {
                AddTo(LegendRef.ForSite(world.SiteById(site)), item);
            }

            foreach (var figure in historyEvent.Figures.Distinct())
            {
                AddTo(LegendRef.ForFigure(figure), item);
            }

            // The world and its peoples only list what changed their
            // settlements' fates: not trade, and not the lives of figures,
            // which their own pages and their settlements' pages show.
            if (historyEvent is not TradeBegan && !historyEvent.Figures.Any())
            {
                AddTo(LegendRef.World, item);
                foreach (var people in historyEvent.Sites.Select(world.SiteById).OfType<Settlement>().Select(s => s.People).Distinct())
                {
                    AddTo(LegendRef.ForKind(people), item);
                }
            }

            // A legendary monster's coming is world news, and its kind's.
            if (historyEvent is MonsterAppeared appeared)
            {
                AddTo(LegendRef.World, item);
                AddTo(LegendRef.ForKind(world.FigureById(appeared.Figure).Kind), item);
            }
        }

        return timelines;
    }

    private static List<LegendTimelineItem> TimelineOf(
        Dictionary<LegendRef, List<LegendTimelineItem>> timelines, LegendRef target) =>
        timelines.TryGetValue(target, out var list) ? list : [];

    private static LegendEntry WorldEntry(
        WorldState world,
        List<EntityKind> peoples,
        List<EntityKind> creatures,
        Dictionary<LegendRef, List<LegendTimelineItem>> timelines,
        Dictionary<EventId, List<(Settlement Teller, TaleFact Tale)>> tellers)
    {
        var living = world.Settlements.Where(s => !s.IsAbandoned).ToList();
        int years = world.Date.MonthsSinceStart / GameDate.MonthsPerYear;
        var description = new List<LinkedLine>
        {
            new LinkedLineBuilder()
                .Text("History has run for ").Number(years).Text(years == 1 ? " year" : " years")
                .Text(" on a map of ").Number(world.Map.Width).Text(" by ").Number(world.Map.Height).Text(" regions.")
                .Build(),
            peoples.Count == 0
                ? LinkedLine.Plain("No peoples live here yet.")
                : new LinkedLineBuilder()
                    .Text(peoples.Count == 1 ? "One people lives here: the " : $"{Count(peoples.Count)} peoples live here: the ")
                    .List(peoples, (text, people) => text.Link(people.PluralName.ToLowerInvariant(), LegendRef.ForKind(people)))
                    .Text(".")
                    .Build(),
            new LinkedLineBuilder()
                .Number(world.Settlements.Count).Text(" settlements were founded. ")
                .Number(living.Count).Text(" are still inhabited, home to ").Number(living.Sum(s => s.Population))
                .Text(" people, and ").Number(world.Settlements.Count - living.Count).Text(" were abandoned.")
                .Build(),
        };

        if (living.Count > 0)
        {
            var largest = living.OrderByDescending(s => s.Population).ThenBy(s => s.Id.Value).Take(TopListLength).ToList();
            description.Add(new LinkedLineBuilder()
                .Text("The largest settlements are ")
                .List(largest, (text, s) => text.Link(s.Name, LegendRef.ForSettlement(s.Id)).Text(Invariant($" ({s.Population})")))
                .Text(".")
                .Build());

            var richest = living.OrderByDescending(s => s.Wealth).ThenBy(s => s.Id.Value).Take(TopListLength).ToList();
            description.Add(new LinkedLineBuilder()
                .Text("The richest are ")
                .List(richest, (text, s) => text.Link(s.Name, LegendRef.ForSettlement(s.Id)).Text(Invariant($" ({Gold(s)} gold)")))
                .Text(".")
                .Build());
        }

        if (world.Ages.Count > 0)
        {
            description.Insert(1, AgesLine(world));
        }

        foreach (var creature in creatures)
        {
            var members = world.Figures.Where(f => f.Kind == creature).ToList();
            description.Add(new LinkedLineBuilder()
                .Number(members.Count).Text(" ").Link(members.Count == 1 ? creature.Name.ToLowerInvariant() : creature.PluralName.ToLowerInvariant(), LegendRef.ForKind(creature))
                .Text(members.Count == 1 ? " has appeared: " : " have appeared: ")
                .List(members, (text, f) => text.Link(f.Name, LegendRef.ForFigure(f.Id)).Text(f.IsAlive ? string.Empty : " (dead)"))
                .Text(".")
                .Build());
        }

        if (world.Tales.Count > 0)
        {
            description.Add(TalesLine(world, tellers));
        }

        description.Add(new LinkedLineBuilder()
            .Number(world.Figures.Count).Text(" notable figures are remembered, and ").Number(world.Figures.Count(f => f.IsAlive))
            .Text(" of them still live.")
            .Build());

        description.Add(new LinkedLineBuilder()
            .Number(world.Events.All.Count).Text(" events were recorded. The history below shows how settlements rose and fell; trade and the lives of figures are on the pages of the settlements and figures involved.")
            .Build());

        return new LegendEntry(
            LegendRef.World, "The World", "Overview", description, TimelineOf(timelines, LegendRef.World), IsGone: false);
    }

    private static LegendEntry PeopleEntry(
        WorldState world, EntityKind people, Dictionary<LegendRef, List<LegendTimelineItem>> timelines)
    {
        string plural = people.PluralName.ToLowerInvariant();
        var settlements = world.Settlements.Where(s => s.People == people).ToList();
        var living = settlements.Where(s => !s.IsAbandoned).OrderBy(s => s.Name, StringComparer.Ordinal).ToList();
        var abandoned = settlements.Where(s => s.IsAbandoned).OrderBy(s => s.Name, StringComparer.Ordinal).ToList();

        var description = new List<LinkedLine>
        {
            new LinkedLineBuilder()
                .Text($"{people.PluralName} live ").Number(people.LifespanYears.Min).Text(" to ").Number(people.LifespanYears.Max)
                .Text(" years and are grown at ").Number(people.AdultAgeYears).Text(". A grown ")
                .Text(people.Name.ToLowerInvariant()).Text(" fights with a strength of ").Number(people.Strength)
                .Text(" (a grown human is 10).")
                .Build(),
            new LinkedLineBuilder()
                .Text("They settle in ")
                .List(people.Habitats, (text, biome) => text.Text(BiomeName(biome)))
                .Text(".")
                .Build(),
            new LinkedLineBuilder()
                .Text("Temperament: ")
                .List(Enum.GetValues<Trait>(), (text, trait) => text
                    .Text(trait.ToString().ToLowerInvariant()).Text(" ")
                    .Number(people.RangeOf(trait).Min).Text(" to ").Number(people.RangeOf(trait).Max))
                .Text(" (out of 100).")
                .Build(),
            new LinkedLineBuilder()
                .Text("They founded ").Number(settlements.Count).Text(" settlements; ").Number(living.Count)
                .Text(" still stand, home to ").Number(living.Sum(s => s.Population)).Text($" {plural}.")
                .Build(),
        };

        if (living.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text("Inhabited: ").List(living, (text, s) => text.Link(s.Name, LegendRef.ForSettlement(s.Id))).Text(".")
                .Build());
        }

        if (abandoned.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text("Abandoned: ").List(abandoned, (text, s) => text.Link(s.Name, LegendRef.ForSettlement(s.Id))).Text(".")
                .Build());
        }

        var target = LegendRef.ForKind(people);
        return new LegendEntry(target, people.PluralName, "People", description, TimelineOf(timelines, target), IsGone: false);
    }

    private static LegendEntry SettlementEntry(
        WorldState world, Settlement settlement, Dictionary<LegendRef, List<LegendTimelineItem>> timelines)
    {
        var people = settlement.People;
        var peopleRef = LegendRef.ForKind(people);
        var biome = world.Map[settlement.Position.X, settlement.Position.Y].Biome;
        var founding = world.Events.All.OfType<SettlementFounded>().FirstOrDefault(e => e.Settlement == settlement.Id);

        var description = new List<LinkedLine>
        {
            new LinkedLineBuilder()
                .Text("A ").Link(people.Name.ToLowerInvariant(), peopleRef)
                .Text($" settlement in the {BiomeName(biome)} at {settlement.Position}.")
                .Build(),
        };

        var foundedLine = new LinkedLineBuilder().Text($"Founded in {settlement.Founded} by ");
        if (founding?.Origin is { } origin)
        {
            foundedLine.Number(founding.Settlers).Text(" settlers from ")
                .Link(world.SettlementById(origin).Name, LegendRef.ForSettlement(origin)).Text(".");
        }
        else
        {
            foundedLine.Number(founding?.Settlers ?? 0).Text(" ").Link(people.PluralName.ToLowerInvariant(), peopleRef).Text(".");
        }

        description.Add(foundedLine.Build());

        if (settlement.AbandonedBy is { } abandonment)
        {
            var gone = world.Events[abandonment];
            if (gone.Causes.Select(id => world.Events[id]).OfType<SettlementRaided>().FirstOrDefault() is { } raid)
            {
                description.Add(new LinkedLineBuilder()
                    .Text("In ruins: burned by ").Link(world.FigureById(raid.Raider).Name, LegendRef.ForFigure(raid.Raider))
                    .Text($" in {raid.Date}.")
                    .Build());
            }
            else
            {
                description.Add(LinkedLine.Plain($"Abandoned in {gone.Date}."));
            }

            int left = Gold(settlement);
            if (left > 0)
            {
                description.Add(LinkedLine.Plain(Invariant($"{left} gold lies in the ruins.")));
            }
        }
        else
        {
            int foodMonths = settlement.Population == 0 ? 0 : (int)(settlement.Food / settlement.Population);
            description.Add(new LinkedLineBuilder()
                .Text("Home to ").Number(settlement.Population).Text(" people, with food for ").Number(foodMonths)
                .Text(foodMonths == 1 ? " month" : " months").Text(" and ").Number(Gold(settlement)).Text(" gold in wealth.")
                .Text(settlement.InFamine ? " It is in the grip of famine." : string.Empty)
                .Build());
        }

        var partners = settlement.TradePartners.Select(world.SettlementById).ToList();
        AddSettlementList(description, settlement.IsAbandoned ? "Traded with " : "Trades with ", partners.Where(p => !p.IsAbandoned).ToList());
        AddSettlementList(description, "Once traded with ", partners.Where(p => p.IsAbandoned).ToList());

        AddLeadership(world, settlement, description);

        var daughters = world.Events.All.OfType<SettlementFounded>()
            .Where(e => e.Origin == settlement.Id)
            .Select(e => world.SettlementById(e.Settlement))
            .ToList();
        AddSettlementList(description, "Settlers from here founded ", daughters);
        description.AddRange(TalesTold(settlement, world));
        description.AddRange(KnowledgeText.KnowsOf(settlement.Knowledge, world));

        var target = LegendRef.ForSettlement(settlement.Id);
        string subtitle = $"{people.Name} settlement" + (settlement.IsAbandoned ? ", abandoned" : string.Empty);
        return new LegendEntry(
            target, settlement.Name, subtitle, description, TimelineOf(timelines, target), settlement.IsAbandoned);
    }

    // "Its ages: the Age of Legends (years 1 to 300) and the Age of Peoples (from year 301)."
    private static LinkedLine AgesLine(WorldState world)
    {
        var ages = world.Ages;
        return new LinkedLineBuilder()
            .Text(ages.Count == 1 ? "Its age: " : "Its ages: ")
            .List(ages.Select((age, i) => (age, next: i + 1 < ages.Count ? ages[i + 1] : null)).ToList(), (text, pair) => text
                .Text($"the {pair.age.Name} ")
                .Text(pair.next is { } next
                    ? Invariant($"(years {pair.age.Began.Year} to {next.Began.Year - 1})")
                    : Invariant($"(from year {pair.age.Began.Year})")))
            .Text(".")
            .Build();
    }

    private static LegendEntry CreatureEntry(
        WorldState world, EntityKind creature, Dictionary<LegendRef, List<LegendTimelineItem>> timelines)
    {
        var members = world.Figures.Where(f => f.Kind == creature).OrderBy(f => f.Name, StringComparer.Ordinal).ToList();
        var lairs = world.Lairs.Where(l => world.FigureById(l.Owner).Kind == creature).OrderBy(l => l.Name, StringComparer.Ordinal).ToList();
        var description = new List<LinkedLine>
        {
            new LinkedLineBuilder()
                .Text($"{creature.PluralName} live ").Number(creature.LifespanYears.Min).Text(" to ").Number(creature.LifespanYears.Max)
                .Text(" years. A grown ").Text(creature.Name.ToLowerInvariant()).Text(" fights with a strength of ").Number(creature.Strength)
                .Text(" (a grown human is 10).")
                .Build(),
            new LinkedLineBuilder()
                .Text("They make their lairs in ")
                .List(creature.Habitats, (text, biome) => text.Text(BiomeName(biome)))
                .Text(". They do not breed; a grown one appears now and then.")
                .Build(),
            new LinkedLineBuilder()
                .Text("Temperament: ")
                .List(Enum.GetValues<Trait>(), (text, trait) => text
                    .Text(trait.ToString().ToLowerInvariant()).Text(" ")
                    .Number(creature.RangeOf(trait).Min).Text(" to ").Number(creature.RangeOf(trait).Max))
                .Text(" (out of 100).")
                .Build(),
        };

        if (members.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text("Known: ").List(members, (text, f) => text.Link(f.Name, LegendRef.ForFigure(f.Id)).Text(f.IsAlive ? string.Empty : " (dead)")).Text(".")
                .Build());
        }

        if (lairs.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text("Lairs: ").List(lairs, (text, l) => text.Link(l.Name, LegendRef.ForLair(l.Id)).Text(l.IsLeft ? " (left)" : string.Empty)).Text(".")
                .Build());
        }

        var target = LegendRef.ForKind(creature);
        return new LegendEntry(target, creature.PluralName, "Creature", description, TimelineOf(timelines, target), IsGone: false);
    }

    private static LegendEntry LairEntry(WorldState world, Lair lair, Dictionary<LegendRef, List<LegendTimelineItem>> timelines)
    {
        var owner = world.FigureById(lair.Owner);
        var biome = world.Map[lair.Position.X, lair.Position.Y].Biome;
        var description = new List<LinkedLine>
        {
            new LinkedLineBuilder()
                .Text("The lair of ").Link(owner.Name, LegendRef.ForFigure(owner.Id))
                .Text(", a ").Link(owner.Kind.Name.ToLowerInvariant(), LegendRef.ForKind(owner.Kind))
                .Text($", in the {BiomeName(biome)} at {lair.Position}.")
                .Build(),
            LinkedLine.Plain($"Made in {lair.Established}."),
        };

        if (lair.LeftBy is { } left)
        {
            description.Add(LinkedLine.Plain($"Left in {world.Events[left].Date}."));
        }
        else if (!owner.IsAlive)
        {
            description.Add(LinkedLine.Plain("Its owner is dead, and no one lives here now."));
        }

        int hoard = (int)Math.Round(lair.Hoard);
        description.Add(LinkedLine.Plain(hoard == 0 ? "There is no hoard here." : Invariant($"Its hoard holds {hoard} gold.")));

        bool gone = lair.IsLeft || !owner.IsAlive;
        var target = LegendRef.ForLair(lair.Id);
        string subtitle = $"{owner.Kind.Name} lair" + (gone ? ", empty" : string.Empty);
        return new LegendEntry(target, lair.Name, subtitle, description, TimelineOf(timelines, target), gone);
    }

    private static void AddSettlementList(List<LinkedLine> description, string lead, List<Settlement> settlements)
    {
        if (settlements.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text(lead).List(settlements, (text, s) => text.Link(s.Name, LegendRef.ForSettlement(s.Id))).Text(".")
                .Build());
        }
    }

    // Keeps an opening bracket on the same line as the number after it when the text wraps.
    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static int Gold(Settlement settlement) => (int)Math.Round(settlement.Wealth);

    private static string Count(int count) => count switch
    {
        2 => "Two",
        3 => "Three",
        4 => "Four",
        5 => "Five",
        _ => count.ToString(CultureInfo.InvariantCulture),
    };

    /// <summary>A biome's name in lower case, as used in a sentence.</summary>
    public static string BiomeName(Regions.Biome biome) => biome.ToString().ToLowerInvariant();
}
