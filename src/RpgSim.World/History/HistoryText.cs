using System.Globalization;
using RpgSim.World.Legends;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Turns events into plain English sentences, for the text export, the
/// snapshot tests and the legends viewer.
/// </summary>
public static class HistoryText
{
    /// <summary>
    /// One line for <paramref name="historyEvent"/>, such as
    /// <c>#12 year 3, month 5: Famine struck Ashford; 14 starved.</c>
    /// Causes are listed at the end when there are any.
    /// </summary>
    public static string Describe(HistoryEvent historyEvent, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(historyEvent);

        string what = Sentence(historyEvent, world).PlainText;
        string causes = historyEvent.Causes.Count == 0
            ? string.Empty
            : $" (because of {string.Join(", ", historyEvent.Causes)})";

        return string.Create(CultureInfo.InvariantCulture, $"{historyEvent.Id} {historyEvent.Date}: {what}{causes}");
    }

    /// <summary>Every event in the log, one line each, oldest first.</summary>
    public static string DescribeAll(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return string.Concat(world.Events.All.Select(e => Describe(e, world) + "\n"));
    }

    /// <summary>
    /// What happened in <paramref name="historyEvent"/>, as a sentence whose
    /// names link to their legends entries, such as "Famine struck
    /// [Ashford]; 14 starved." No id, date or causes.
    /// </summary>
    public static LinkedLine Sentence(HistoryEvent historyEvent, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(historyEvent);
        ArgumentNullException.ThrowIfNull(world);

        var text = new LinkedLineBuilder();
        switch (historyEvent)
        {
            case SettlementFounded { Origin: null } e:
                var people = world.SettlementById(e.Settlement).People;
                text.Number(e.Settlers).Text(" ")
                    .Link(people.PluralName.ToLowerInvariant(), LegendRef.ForPeople(people))
                    .Text(" founded ").Settlement(world, e.Settlement)
                    .Text($" at {world.SettlementById(e.Settlement).Position}.");
                break;
            case SettlementFounded { Origin: { } origin } e:
                text.Number(e.Settlers).Text(" settlers from ").Settlement(world, origin)
                    .Text(" founded ").Settlement(world, e.Settlement)
                    .Text($" at {world.SettlementById(e.Settlement).Position}.");
                break;
            case TradeBegan e:
                text.Settlement(world, e.First).Text(" and ").Settlement(world, e.Second).Text(" began to trade.");
                break;
            case FamineStruck e:
                text.Text("Famine struck ").Settlement(world, e.Settlement).Text("; ").Number(e.Deaths).Text(" starved.");
                break;
            case SettlementAbandoned e:
                text.Text("The last people of ").Settlement(world, e.Settlement).Text(" abandoned it.");
                break;
            default:
                throw new ArgumentException($"No description for {historyEvent.GetType().Name}.", nameof(historyEvent));
        }

        return text.Build();
    }

    /// <summary>Adds a settlement's name, linked to its entry.</summary>
    private static LinkedLineBuilder Settlement(this LinkedLineBuilder text, WorldState world, SiteId id) =>
        text.Link(world.SettlementById(id).Name, LegendRef.ForSettlement(id));
}
