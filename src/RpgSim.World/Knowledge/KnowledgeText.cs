using System.Globalization;
using RpgSim.World.History;
using RpgSim.World.Legends;
using RpgSim.World.Sites;

namespace RpgSim.World.Knowledge;

/// <summary>Turns facts into lines for the legends: what is known, and how it was learned.</summary>
public static class KnowledgeText
{
    /// <summary>
    /// The "Knows of" lines for a holder's knowledge, most interesting first:
    /// a heading, then one line per fact. Nothing if it knows nothing.
    /// </summary>
    public static IEnumerable<LinkedLine> KnowsOf(KnowledgeStore knowledge, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(knowledge);
        ArgumentNullException.ThrowIfNull(world);

        if (knowledge.Facts.Count == 0)
        {
            yield break;
        }

        yield return LinkedLine.Plain(string.Create(CultureInfo.InvariantCulture, $"Knows of ({knowledge.Facts.Count}):"));
        foreach (var fact in knowledge.Facts)
        {
            yield return Line(fact, world);
        }
    }

    /// <summary>
    /// One fact, such as "- [Redford] at (12, 40): about 412 people and 1,437
    /// gold, as of year 80. Heard from [Ashford] in year 85, after 2 retellings."
    /// </summary>
    public static LinkedLine Line(Fact fact, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(fact);
        ArgumentNullException.ThrowIfNull(world);

        var text = new LinkedLineBuilder().Text("- ");
        switch (fact)
        {
            case PlaceFact place when world.SiteById(place.Site) is Lair lair:
                text.Link(lair.Name, LegendRef.ForLair(lair.Id))
                    .Text($" at {place.Position}: the lair of ").Link(world.FigureById(lair.Owner).Name, LegendRef.ForFigure(lair.Owner))
                    .Text(", with ").Number((int)Math.Round(place.Wealth)).Text($" gold in its hoard, as of {place.AsOf}.");
                break;
            case PlaceFact place:
                text.Link(world.SettlementById(place.Site).Name, LegendRef.ForSettlement(place.Site))
                    .Text($" at {place.Position}: about ").Number(place.Population).Text(" people and ")
                    .Number((int)Math.Round(place.Wealth)).Text($" gold, as of {place.AsOf}.");
                break;
            case EventFact known:
                foreach (var span in HistoryText.Sentence(world.Events[known.Event], world).Spans)
                {
                    text = span.Link is { } link ? text.Link(span.Text, link) : text.Text(span.Text);
                }

                text.Text($" ({known.Happened})");
                break;
        }

        text.Text(" ");
        HowLearned(text, fact, world);
        return text.Build();
    }

    private static void HowLearned(LinkedLineBuilder text, Fact fact, WorldState world)
    {
        if (fact.Source.IsFirstHand)
        {
            text.Text($"Seen first-hand in {fact.LearnedOn}.");
            return;
        }

        text.Text("Heard from ");
        if (fact.Source.Settlement is { } settlement)
        {
            text.Link(world.SettlementById(settlement).Name, LegendRef.ForSettlement(settlement));
        }
        else if (fact.Source.Figure is { } figure)
        {
            text.Link(world.FigureById(figure).Name, LegendRef.ForFigure(figure));
        }

        text.Text($" in {fact.LearnedOn}, after ").Number(fact.Hops).Text(fact.Hops == 1 ? " retelling." : " retellings.");
    }
}
