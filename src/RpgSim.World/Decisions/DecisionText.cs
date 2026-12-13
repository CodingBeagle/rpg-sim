using System.Globalization;
using RpgSim.World.History;
using RpgSim.World.Legends;
using RpgSim.World.Sites;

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
                text.Text(world.SiteById(d.Home) is Lair ? "Rested in " : "Stayed home in ").Site(world, d.Home).Text(entry.IsSpan ? $" (until {entry.Until})." : ".");
                break;
            case Explored d:
                text.Text(d.SetOut ? "Set out to explore toward " : "Kept exploring toward ").Text($"{d.Goal}; ");
                Road(text, d, world, arrived: d.End == d.Goal);
                break;
            case MovedLair d:
                text.Text(d.SetOut ? "Set out to make a new lair at " : "Flew on toward a new lair at ").Text($"{d.Goal}; ");
                Road(text, d, world, arrived: d.End == d.Goal);
                break;
            case TravelledToRaid d:
                Heading(text, world, d.SetOut, d.Victim, "Set out to raid ", "; ", "Flew on toward ");
                Road(text, d, world, Arrived(d, d.Victim, world), d.Victim);
                break;
            case TravelledToHunt { Path.Count: 0 } d:
                text.Text("Waited at ").Site(world, d.Lair).Text(" for ").Link(world.FigureById(d.Quarry).Name, LegendRef.ForFigure(d.Quarry))
                    .Text(" to come home.");
                break;
            case TravelledToHunt d:
                text.Text(d.SetOut ? "Set out to hunt " : "Travelled on to hunt ")
                    .Link(world.FigureById(d.Quarry).Name, LegendRef.ForFigure(d.Quarry)).Text(" at ").Site(world, d.Lair).Text("; ");
                Road(text, d, world, Arrived(d, d.Lair, world));
                break;
            case FollowedHunt d:
                text.Text("Went with ").Link(world.FigureById(d.Leader).Name, LegendRef.ForFigure(d.Leader))
                    .Text(" toward ").Site(world, d.Lair).Text($"; reached {d.At}.");
                break;
            case TravelledToTrade d:
                Heading(text, world, d.SetOut, d.Destination, "Set out for ", " to trade; ", "Travelled on toward ");
                Road(text, d, world, Arrived(d, d.Destination, world), d.Destination);
                break;
            case TravelledToSettle d:
                Heading(text, world, d.SetOut, d.NewHome, "Set out to make a new home in ", "; ", "Travelled on toward a new home in ");
                Road(text, d, world, Arrived(d, d.NewHome, world), d.NewHome);
                break;
            case TravelledHome d:
                Heading(text, world, d.SetOut, d.Home, "Turned for home to ", "; ", "Travelled on toward home in ");
                Road(text, d, world, Arrived(d, d.Home, world));
                break;
            default:
                throw new ArgumentException($"No description for {entry.Decision.GetType().Name}.", nameof(entry));
        }

        return text.Build();
    }

    // The month's movement and sightings, such as "went through (3, 4), (4, 5); saw [Redford]; arrived."
    // A destination abandoned by then is found empty: "arrived to find it abandoned."
    private static void Road(LinkedLineBuilder text, TravelDecision d, WorldState world, bool arrived, SiteId? destination = null)
    {
        text.Text(d.Path.Count == 0 ? $"stayed at {d.From}" : $"went through {string.Join(", ", d.Path)}");
        if (d.Seen.Count > 0)
        {
            text.Text("; saw ").List(d.Seen, (t, site) => t.Site(world, site));
        }

        bool ruined = destination is { } site
            && world.SiteById(site) is Settlement { AbandonedBy: { } abandonment }
            && !d.Date.IsBefore(world.Events[abandonment].Date);
        text.Text(!arrived ? "." : ruined ? "; arrived to find it abandoned." : "; arrived.");
    }

    private static bool Arrived(TravelDecision d, SiteId site, WorldState world) =>
        d.Path.Count > 0 && d.End == world.SiteById(site).Position;

    private static LinkedLineBuilder Site(this LinkedLineBuilder text, WorldState world, SiteId site) =>
        text.Link(world.SiteById(site).Name, LegendRef.ForSite(world.SiteById(site)));

    // "Set out for [Redford] to trade; " in the first month, "Travelled on toward [Redford]; " after.
    private static void Heading(
        LinkedLineBuilder text, WorldState world, bool setOut, SiteId site, string setOutText, string setOutAfter, string onwardText)
    {
        text.Text(setOut ? setOutText : onwardText).Site(world, site).Text(setOut ? setOutAfter : "; ");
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
            (TravelledHome.ActionId, _) => text.Text("heading home"),
            (Explored.ActionId, _) => text.Text("exploring"),
            (MovedLair.ActionId, _) => text.Text("moving its lair"),
            (TravelledToTrade.ActionId, { } site) => text.Text("trading in ").Site(world, site),
            (TravelledToRaid.ActionId, { } site) => text.Text("raiding ").Site(world, site),
            (TravelledToHunt.ActionId, { } site) when world.SiteById(site) is Lair lair =>
                text.Text("hunting ").Link(world.FigureById(lair.Owner).Name, LegendRef.ForFigure(lair.Owner)),
            (TravelledToSettle.ActionId, { } site) => text.Text("moving to ").Site(world, site),
            (_, { } site) => text.Text(option.Action + " ").Site(world, site),
            _ => text.Text(option.Action),
        };

    private static string Score(double score) => score.ToString("0.00", CultureInfo.InvariantCulture);
}
