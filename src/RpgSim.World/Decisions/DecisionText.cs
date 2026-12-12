using System.Globalization;
using RpgSim.World.History;
using RpgSim.World.Legends;

namespace RpgSim.World.Decisions;

/// <summary>Turns decisions into sentences, for the legends and the history text.</summary>
public static class DecisionText
{
    /// <summary>
    /// What the figure did, with linked names, such as "Stayed home in
    /// [Wolfby] (until year 15, month 8)."
    /// </summary>
    public static LinkedLine Sentence(DecisionLogEntry entry, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(world);

        var text = new LinkedLineBuilder();
        switch (entry.Decision)
        {
            case StayedHome d:
                text.Text("Stayed home in ").Link(world.SettlementById(d.Home).Name, LegendRef.ForSettlement(d.Home));
                break;
            default:
                throw new ArgumentException($"No description for {entry.Decision.GetType().Name}.", nameof(entry));
        }

        text.Text(entry.IsSpan ? $" (until {entry.Until})." : ".");
        return text.Build();
    }

    /// <summary>
    /// Why: the score, what it beat and the reasons, such as "Chosen (0.71)
    /// over visiting Redford (0.44): protect home (loyalty 82), survive."
    /// </summary>
    public static LinkedLine Why(FigureDecision decision, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(decision);
        ArgumentNullException.ThrowIfNull(world);

        var text = new LinkedLineBuilder().Text($"Chosen ({Score(decision.Score)})");
        if (decision.Alternatives.Count > 0)
        {
            text.Text(" over ").List(decision.Alternatives, (t, option) => Option(t, option, world).Text($" ({Score(option.Score)})"));
        }

        if (decision.Reasons.Count > 0)
        {
            text.Text(": ").Text(string.Join(", ", decision.Reasons));
        }

        return text.Text(".").Build();
    }

    /// <summary>One plain line per decision log entry, for the history text: "figure 3 year 1, month 1: Stayed home in Wolfby. Chosen (0.62): ...".</summary>
    public static string Describe(DecisionLogEntry entry, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{entry.Decision.Figure} {entry.From}: {Sentence(entry, world).PlainText} {Why(entry.Decision, world).PlainText}");
    }

    // How an option reads in "over ...", such as "staying home".
    private static LinkedLineBuilder Option(LinkedLineBuilder text, ConsideredOption option, WorldState world) =>
        (option.Action, option.Target) switch
        {
            (StayedHome.ActionId, _) => text.Text("staying home"),
            (_, { } site) => text.Text(option.Action + " ").Link(world.SettlementById(site).Name, LegendRef.ForSettlement(site)),
            _ => text.Text(option.Action),
        };

    private static string Score(double score) => score.ToString("0.00", CultureInfo.InvariantCulture);
}
