using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.World.Legends;

// The tales, legends and myths: one page per event ever told as a tale, and
// the tales told on settlement pages.
public sealed partial class WorldLegends
{
    /// <summary>
    /// A tale's name, such as "The slaying of Vyrnax" or "The burning of
    /// Goldmere"; for any other event, what happened.
    /// </summary>
    public static string TaleTitle(HistoryEvent historyEvent, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(historyEvent);
        ArgumentNullException.ThrowIfNull(world);
        return historyEvent switch
        {
            LairAttacked { Outcome: HuntOutcome.MonsterSlain } hunt => $"The slaying of {world.FigureById(hunt.Monster).Name}",
            SettlementRaided { Outcome: RaidOutcome.RaiderSlain } raid => $"The slaying of {world.FigureById(raid.Raider).Name}",
            SettlementRaided { Outcome: RaidOutcome.Burned } raid => $"The burning of {world.SettlementById(raid.Settlement).Name}",
            SettlementAbandoned gone => $"The fall of {world.SettlementById(gone.Settlement).Name}",
            _ => HistoryText.Sentence(historyEvent, world).PlainText,
        };
    }

    // Oldest first, so the myths lead the list.
    private static IEnumerable<LegendEntry> TaleEntries(WorldState world, Dictionary<EventId, List<(Settlement Teller, TaleFact Tale)>> tellers) =>
        world.Tales
            .Select(id => world.Events[id])
            .OrderBy(e => e.Date.MonthsSinceStart)
            .ThenBy(e => e.Id.Value)
            .Select(e => TaleEntry(world, e, tellers.GetValueOrDefault(e.Id) ?? []));

    // Who tells each tale now, in settlement id order.
    private static Dictionary<EventId, List<(Settlement Teller, TaleFact Tale)>> Tellers(WorldState world)
    {
        var tellers = new Dictionary<EventId, List<(Settlement, TaleFact)>>();
        foreach (var settlement in world.Settlements)
        {
            foreach (var tale in settlement.Tales.Facts.OfType<TaleFact>())
            {
                if (!tellers.TryGetValue(tale.Event, out var list))
                {
                    list = [];
                    tellers[tale.Event] = list;
                }

                list.Add((settlement, tale));
            }
        }

        return tellers;
    }

    private static LegendEntry TaleEntry(WorldState world, HistoryEvent historyEvent, List<(Settlement Teller, TaleFact Tale)> tellers)
    {
        var stage = TaleStages.Of(historyEvent.Date, world.Date);
        var description = new List<LinkedLine> { SentenceWithDate(historyEvent, world) };

        if (tellers.Count == 0)
        {
            description.Add(LinkedLine.Plain("No one tells it any more: it is forgotten."));
        }
        else
        {
            var byPeople = tellers.GroupBy(t => t.Teller.People).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Id, StringComparer.Ordinal).ToList();
            var told = new LinkedLineBuilder().Text(tellers.Count == 1 ? "It is told in one settlement" : $"It is told in {tellers.Count} settlements");
            if (byPeople.Count > 1 || tellers.Count > 1)
            {
                told.Text(" (").List(byPeople, (text, group) => text.Number(group.Count()).Text(" ").Link(group.Key.Name.ToLowerInvariant(), LegendRef.ForKind(group.Key))).Text(")");
            }

            int farthest = tellers.Max(t => t.Tale.Hops);
            description.Add(told
                .Text(farthest == 0 ? ", only where it was seen." : $", the farthest after {farthest} {(farthest == 1 ? "retelling" : "retellings")}.")
                .Build());

            // The few that tell it closest to the source, so the trail can be followed.
            var closest = tellers.OrderBy(t => t.Tale.Hops).ThenBy(t => t.Teller.Id.Value).Take(TopListLength).ToList();
            description.Add(new LinkedLineBuilder()
                .Text(closest.Count == tellers.Count ? "Told in " : "Told closest to the source in ")
                .List(closest, (text, t) => text
                    .Link(t.Teller.Name, LegendRef.ForSettlement(t.Teller.Id))
                    .Text(t.Tale.Hops == 0 ? " (seen there)" : $" (after {t.Tale.Hops} {(t.Tale.Hops == 1 ? "retelling" : "retellings")})"))
                .Text(".")
                .Build());
        }

        if (tellers.Count > 0)
        {
            description.Add(LinkedLine.Plain("How it is told:"));
            description.AddRange(SampleTellers(tellers).Select(told => HowTold(told.Teller, told.Tale, historyEvent, world)));
        }

        var timeline = historyEvent.Causes
            .Select(id => world.Events[id])
            .Append(historyEvent)
            .Select(e => new LegendTimelineItem(e.Date, e.Id, HistoryText.Sentence(e, world)))
            .ToList();

        string subtitle = Capitalised(TaleStages.Name(stage)) + (tellers.Count == 0 ? ", forgotten" : string.Empty);
        return new LegendEntry(LegendRef.ForTale(historyEvent.Id), TaleTitle(historyEvent, world), subtitle, description, timeline, tellers.Count == 0);
    }

    // The "Tales told here" lines of a settlement page, most interesting first.
    private static IEnumerable<LinkedLine> TalesTold(Settlement settlement, WorldState world)
    {
        var tales = settlement.Tales.Facts.OfType<TaleFact>().ToList();
        if (tales.Count == 0)
        {
            yield break;
        }

        yield return LinkedLine.Plain($"Tales told here ({tales.Count}):");
        foreach (var tale in tales)
        {
            var historyEvent = world.Events[tale.Event];
            var text = new LinkedLineBuilder()
                .Text("- ").Link(TaleTitle(historyEvent, world), LegendRef.ForTale(tale.Event))
                .Text($", {TaleStages.Name(TaleStages.Of(tale.Happened, world.Date))}: ");
            foreach (var span in TaleText.Version(tale, settlement, world).Spans)
            {
                text = span.Link is { } link ? text.Link(span.Text, link) : text.Text(span.Text);
            }

            text.Text($" ({TaleYear(historyEvent, tale)})");

            if (tale.Hops == 0)
            {
                text.Text(" Seen here.");
            }
            else
            {
                text.Text(" Heard from ");
                if (tale.Source.Settlement is { } from)
                {
                    text.Link(world.SettlementById(from).Name, LegendRef.ForSettlement(from));
                }
                else if (tale.Source.Figure is { } figure)
                {
                    text.Link(world.FigureById(figure).Name, LegendRef.ForFigure(figure));
                }

                text.Text($" in {tale.LearnedOn}, after {tale.Hops} {(tale.Hops == 1 ? "retelling" : "retellings")}.");
            }

            yield return text.Build();
        }
    }

    // Up to three tellings to compare: the closest to the source, the farthest, and one between.
    private static List<(Settlement Teller, TaleFact Tale)> SampleTellers(List<(Settlement Teller, TaleFact Tale)> tellers)
    {
        var byHops = tellers.OrderBy(t => t.Tale.Hops).ThenBy(t => t.Teller.Id.Value).ToList();
        int[] picks = [0, byHops.Count / 2, byHops.Count - 1];
        return [.. picks.Distinct().Select(i => byHops[i])];
    }

    // "- In Wolfby, after 4 retellings: A great dragon burned a town near Redford, ..."
    private static LinkedLine HowTold(Settlement teller, TaleFact tale, HistoryEvent historyEvent, WorldState world)
    {
        var text = new LinkedLineBuilder().Text("- In ").Link(teller.Name, LegendRef.ForSettlement(teller.Id))
            .Text(tale.Hops == 0 ? ", where it was seen: " : $", after {tale.Hops} {(tale.Hops == 1 ? "retelling" : "retellings")}: ");
        foreach (var span in TaleText.Version(tale, teller, world).Spans)
        {
            text = span.Link is { } link ? text.Link(span.Text, link) : text.Text(span.Text);
        }

        return text.Text($" ({TaleYear(historyEvent, tale)})").Build();
    }

    // When a telling says it happened: the year while the tale is exact, later only roughly.
    private static string TaleYear(HistoryEvent historyEvent, TaleFact tale) =>
        TaleDrift.PlaceAfter(tale.Hops) == PlaceDetail.Exact
            ? historyEvent.Date.ToString()
            : $"about year {(int)(Math.Round(historyEvent.Date.Year / 10.0) * 10)}";

    // "Vyrnax was slain by Goldmere's defenders (year 412)."
    private static LinkedLine SentenceWithDate(HistoryEvent historyEvent, WorldState world)
    {
        var text = new LinkedLineBuilder();
        foreach (var span in HistoryText.Sentence(historyEvent, world).Spans)
        {
            text = span.Link is { } link ? text.Link(span.Text, link) : text.Text(span.Text);
        }

        return text.Text($" ({historyEvent.Date})").Build();
    }

    // "A world" line: how many tales are told, and how many are legends and myths.
    private static LinkedLine TalesLine(WorldState world, Dictionary<EventId, List<(Settlement Teller, TaleFact Tale)>> tellers)
    {
        var told = world.Tales.Where(tellers.ContainsKey).Select(id => TaleStages.Of(world.Events[id].Date, world.Date)).ToList();
        int forgotten = world.Tales.Count - told.Count;
        return LinkedLine.Plain(
            $"{world.Tales.Count} great events became tales. {told.Count} are still told: "
            + $"{told.Count(s => s == TaleStage.Myth)} myths, {told.Count(s => s == TaleStage.Legend)} legends and "
            + $"{told.Count(s => s == TaleStage.Recent)} recent tales; {forgotten} are forgotten. They are listed under Tales.");
    }

    private static string Capitalised(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
