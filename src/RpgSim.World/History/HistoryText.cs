using System.Globalization;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Turns events into plain English sentences, for the text export, the
/// snapshot tests and, later, the legends viewer.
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
        ArgumentNullException.ThrowIfNull(world);

        string what = historyEvent switch
        {
            SettlementFounded { Origin: null } e =>
                $"{e.Settlers} {Settlement(world, e.Settlement).People.PluralName.ToLowerInvariant()} founded {Name(world, e.Settlement)} at {Settlement(world, e.Settlement).Position}.",
            SettlementFounded { Origin: { } origin } e =>
                $"{e.Settlers} settlers from {Name(world, origin)} founded {Name(world, e.Settlement)} at {Settlement(world, e.Settlement).Position}.",
            TradeBegan e => $"{Name(world, e.First)} and {Name(world, e.Second)} began to trade.",
            FamineStruck e => $"Famine struck {Name(world, e.Settlement)}; {e.Deaths} starved.",
            SettlementAbandoned e => $"The last people of {Name(world, e.Settlement)} abandoned it.",
            _ => throw new ArgumentException($"No description for {historyEvent.GetType().Name}.", nameof(historyEvent)),
        };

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

    private static Settlement Settlement(WorldState world, SiteId id) => world.SettlementById(id);

    private static string Name(WorldState world, SiteId id) => world.SettlementById(id).Name;
}
