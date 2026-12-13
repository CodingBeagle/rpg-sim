using System.Globalization;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.Legends;
using RpgSim.World.Sites;

namespace RpgSim.World.History;

/// <summary>
/// Turns events into plain English sentences, for the snapshot tests and
/// the legends viewer (and a text export, once there is one).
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
        string decisions = historyEvent.Decisions.Count == 0
            ? string.Empty
            : $" (decided in {string.Join(", ", historyEvent.Decisions)})";

        return string.Create(CultureInfo.InvariantCulture, $"{historyEvent.Id} {historyEvent.Date}: {what}{causes}{decisions}");
    }

    /// <summary>
    /// Every event in the log, one line each, oldest first; then every
    /// figure's decisions, figure by figure, each oldest first.
    /// </summary>
    public static string DescribeAll(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        string events = string.Concat(world.Events.All.Select(e => Describe(e, world) + "\n"));
        var decisions = world.Figures.SelectMany(f => f.Decisions.Entries).Select(entry => DecisionText.Describe(entry, world) + "\n").ToList();
        return decisions.Count == 0 ? events : events + "\nDecisions:\n" + string.Concat(decisions);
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
                    .Link(people.PluralName.ToLowerInvariant(), LegendRef.ForKind(people))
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
            case FigureEmerged e:
                var emerged = world.FigureById(e.Figure);
                text.Figure(world, e.Figure)
                    .Text($", a {SexWord(emerged.Sex)} {emerged.Kind.Name.ToLowerInvariant()} aged ").Number(emerged.AgeInYears(e.Date))
                    .Text(", rose to prominence in ").Settlement(world, e.Settlement).Text(".");
                break;
            case BecameLeader e:
                Leader(text, world, e);
                break;
            case FigureDied e:
                text.Figure(world, e.Figure).Text(" died of old age at ").Number(e.AgeYears).Text(".");
                break;
            case FriendshipFormed e:
                text.Figure(world, e.First).Text(" and ").Figure(world, e.Second).Text(" became close friends.");
                break;
            case PartnersJoined e:
                text.Figure(world, e.First).Text(" and ").Figure(world, e.Second).Text(" became partners.");
                break;
            case FigureBorn e:
                text.Figure(world, e.Figure).Text(" was born to ").Figure(world, e.Mother).Text(" and ").Figure(world, e.Father).Text(".");
                break;
            case FigureMoved { From: { } from, To: { } to } e:
                text.Figure(world, e.Figure).Text(" left ").Settlement(world, from).Text(" and settled in ").Settlement(world, to).Text(".");
                break;
            case FigureMoved { To: { } to } e:
                text.Figure(world, e.Figure).Text(" settled in ").Settlement(world, to).Text(".");
                break;
            case FigureMoved { From: { } from } e:
                text.Figure(world, e.Figure).Text(" left ").Settlement(world, from).Text(" with nowhere to go.");
                break;
            case FigureTraded e:
                text.Figure(world, e.Figure).Text(" arrived in ").Settlement(world, e.Settlement).Text(" and traded, earning ")
                    .Number((int)Math.Round(e.Gold)).Text(" gold");
                if (e.Home is { } home)
                {
                    text.Text(" and as much for ").Settlement(world, home);
                }

                text.Text(".");
                break;
            case FigureReturned e:
                text.Figure(world, e.Figure).Text(" came home to ").Site(world, e.Home).Text(".");
                break;
            case SettlementRaided e:
                Raid(text, world, e);
                break;
            case LairAttacked e:
                Hunt(text, world, e);
                break;
            case FigureKilled { Killer: { } killer } e:
                text.Figure(world, e.Figure).Text(" was killed by ").Figure(world, killer).Text(" at ").Site(world, e.Place).Text(".");
                break;
            case FigureKilled e:
                text.Figure(world, e.Figure).Text(" was slain by the people of ").Site(world, e.Place).Text(".");
                break;
            case AgeBegan e:
                text.Text($"The {e.Age} began.");
                break;
            case MonsterAppeared e:
                var monster = world.FigureById(e.Figure);
                text.Figure(world, e.Figure)
                    .Text($", a {SexWord(monster.Sex)} ").Link(monster.Kind.Name.ToLowerInvariant(), LegendRef.ForKind(monster.Kind))
                    .Text(" aged ").Number(monster.AgeInYears(e.Date))
                    .Text($", appeared in the {world.Map[e.Region.X, e.Region.Y].Biome.ToString().ToLowerInvariant()} at {e.Region}.");
                break;
            case LairMade { Former: null } e:
                text.Figure(world, e.Figure).Text(" made its lair at ").Site(world, e.Lair).Text(".");
                break;
            case LairMade { Former: { } former } e:
                text.Figure(world, e.Figure).Text(" left ").Site(world, former).Text(" and made a new lair at ").Site(world, e.Lair).Text(".");
                break;
            default:
                throw new ArgumentException($"No description for {historyEvent.GetType().Name}.", nameof(historyEvent));
        }

        return text.Build();
    }

    // "Morvex burned Wolfby, killing 120 and carrying off 600 gold." and the like.
    private static void Raid(LinkedLineBuilder text, WorldState world, SettlementRaided e)
    {
        text.Figure(world, e.Raider);
        switch (e.Outcome)
        {
            case RaidOutcome.Burned:
            case RaidOutcome.Looted:
                text.Text(e.Outcome == RaidOutcome.Burned ? " burned " : " raided and looted ").Settlement(world, e.Settlement)
                    .Text(", killing ").Number(e.Killed).Text(" and carrying off ").Number((int)Math.Round(e.Gold)).Text(" gold.");
                break;
            case RaidOutcome.Repelled:
                text.Text(" attacked ").Settlement(world, e.Settlement).Text(", killing ").Number(e.Killed)
                    .Text(e.RaiderHealth == Health.BadlyWounded ? ", but was driven off badly wounded." : ", but was driven off wounded.");
                break;
            case RaidOutcome.RaiderSlain:
                text.Text(" attacked ").Settlement(world, e.Settlement).Text(", killing ").Number(e.Killed).Text(", and was slain.");
                break;
        }
    }

    // "Edda of Ashford and a party of 21 from Ashford slew Morvex in Morvex's Lair, carrying off 300 gold." and the like.
    private static void Hunt(LinkedLineBuilder text, WorldState world, LairAttacked e)
    {
        text.Figure(world, e.Hunter).Text(" and a party of ").Number(e.Fighters);
        if (e.From is { } from)
        {
            text.Text(" from ").Settlement(world, from);
        }

        switch (e.Outcome)
        {
            case HuntOutcome.MonsterSlain:
                text.Text(" slew ").Figure(world, e.Monster).Text(" in ").Site(world, e.Lair)
                    .Text(", losing ").Number(e.Killed).Text(" and carrying off ").Number((int)Math.Round(e.Gold)).Text(" gold.");
                break;
            case HuntOutcome.MonsterWounded:
                text.Text(" attacked ").Figure(world, e.Monster).Text(" in ").Site(world, e.Lair)
                    .Text(e.MonsterHealth == Health.BadlyWounded ? " and left it badly wounded" : " and wounded it")
                    .Text(", but were driven off, losing ").Number(e.Killed).Text(".");
                break;
            case HuntOutcome.PartyDrivenOff:
                text.Text(" attacked ").Figure(world, e.Monster).Text(" in ").Site(world, e.Lair)
                    .Text(" and were driven off, losing ").Number(e.Killed).Text(".");
                break;
        }
    }

    private static void Leader(LinkedLineBuilder text, WorldState world, BecameLeader e)
    {
        string their = world.FigureById(e.Figure).Sex == Sex.Male ? "his" : "her";
        text.Figure(world, e.Figure);
        switch (e.How, e.Predecessor)
        {
            case (_, null):
                text.Text(" became the first leader of ").Settlement(world, e.Settlement).Text(".");
                break;
            case (Succession.Child, { } parent):
                string parentWord = world.FigureById(parent).Sex == Sex.Male ? "father" : "mother";
                text.Text(" inherited the leadership of ").Settlement(world, e.Settlement)
                    .Text($" from {their} {parentWord} ").Figure(world, parent).Text(".");
                break;
            case (Succession.Partner, { } partner):
                text.Text($" succeeded {their} late partner ").Figure(world, partner)
                    .Text(" as leader of ").Settlement(world, e.Settlement).Text(".");
                break;
            case (Succession.Chosen, { } predecessor):
                text.Text(" was chosen to lead ").Settlement(world, e.Settlement).Text(" after ").Figure(world, predecessor).Text(".");
                break;
            case (_, { } predecessor):
                text.Text(" became the leader of ").Settlement(world, e.Settlement).Text(" after ").Figure(world, predecessor).Text(".");
                break;
        }
    }

    private static string SexWord(Sex sex) => sex == Sex.Male ? "male" : "female";

    /// <summary>Adds a figure's name, linked to its entry.</summary>
    private static LinkedLineBuilder Figure(this LinkedLineBuilder text, WorldState world, FigureId id) =>
        text.Link(world.FigureById(id).Name, LegendRef.ForFigure(id));

    /// <summary>Adds a settlement's name, linked to its entry.</summary>
    private static LinkedLineBuilder Settlement(this LinkedLineBuilder text, WorldState world, SiteId id) =>
        text.Link(world.SettlementById(id).Name, LegendRef.ForSettlement(id));

    private static LinkedLineBuilder Site(this LinkedLineBuilder text, WorldState world, SiteId id) =>
        text.Link(world.SiteById(id).Name, LegendRef.ForSite(world.SiteById(id)));
}
