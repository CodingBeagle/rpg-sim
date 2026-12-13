using System.Globalization;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Sites;

namespace RpgSim.World.Legends;

// The figure pages, and the figures on settlement pages.
public sealed partial class WorldLegends
{
    // A trait this far from the middle (50) is worth mentioning, and twice as far is "very".
    private const int NotableTraitDistance = 15;

    private static LegendEntry FigureEntry(
        WorldState world, Figure figure, Dictionary<LegendRef, List<LegendTimelineItem>> timelines)
    {
        string sex = figure.Sex == Sex.Male ? "male" : "female";
        string kind = figure.Kind.Name.ToLowerInvariant();
        var description = new List<LinkedLine>();

        var bornLine = new LinkedLineBuilder().Text($"A {sex} ").Link(kind, LegendRef.ForKind(figure.Kind));
        if (figure.Birthplace is { } birthplace)
        {
            bornLine.Text(" from ").Link(world.SettlementById(birthplace).Name, LegendRef.ForSettlement(birthplace));
        }

        bornLine.Text(figure.Born.MonthsSinceStart >= 0 ? $", born in {figure.Born}." : ", born before the records began.");
        description.Add(bornLine.Build());

        if (figure.Died is { } died)
        {
            var killed = world.Events.All.OfType<FigureKilled>().FirstOrDefault(e => e.Figure == figure.Id);
            if (killed is null)
            {
                description.Add(LinkedLine.Plain(Invariant($"Died of old age in {died}, aged {figure.AgeInYears(died)}.")));
            }
            else
            {
                var deathLine = new LinkedLineBuilder();
                if (killed.Killer is { } killer)
                {
                    deathLine.Text("Killed by ").Link(world.FigureById(killer).Name, LegendRef.ForFigure(killer)).Text(" at ");
                }
                else
                {
                    deathLine.Text("Slain by the people of ");
                }

                var place = world.SiteById(killed.Place);
                description.Add(deathLine.Link(place.Name, LegendRef.ForSite(place))
                    .Text(Invariant($" in {died}, aged {figure.AgeInYears(died)}.")).Build());
            }
        }
        else
        {
            var living = new LinkedLineBuilder().Text("Aged ").Number(figure.AgeInYears(world.Date));
            if (figure.Home is { } home)
            {
                var site = world.SiteById(home);
                living.Text(site switch
                {
                    Settlement settlement when settlement.LeaderId == figure.Id => ", the leader of ",
                    Lair => ", living in its lair, ",
                    _ => ", living in ",
                }).Link(site.Name, LegendRef.ForSite(site)).Text(".");
            }
            else
            {
                living.Text(", with no home.");
            }

            if (figure.Home is not { } homeId || world.SiteById(homeId).Position != figure.Position)
            {
                living.Text($" Now travelling, at {figure.Position}.");
            }

            description.Add(living.Build());
        }

        if (figure.IsAlive && figure.Health != Health.Healthy)
        {
            string hurt = figure.Health == Health.BadlyWounded ? "Badly wounded" : "Wounded";
            description.Add(LinkedLine.Plain(figure.HealthSince is { } since ? $"{hurt} since {since}." : $"{hurt}."));
        }

        foreach (var grudge in figure.Grudges.Where(g => figure.IsAlive && world.FigureById(g.Against).IsAlive))
        {
            description.Add(new LinkedLineBuilder()
                .Text($"Holds a {GrudgeWord(grudge.Strength)} grudge against ")
                .Link(world.FigureById(grudge.Against).Name, LegendRef.ForFigure(grudge.Against))
                .Text($", for {HarmWords(grudge.Harm)} ({world.Events[grudge.Cause].Date}).")
                .Build());
        }

        if (figure.Wealth > 0.0)
        {
            description.Add(new LinkedLineBuilder().Text("Owns ").Number((int)Math.Round(figure.Wealth)).Text(" gold from trading.").Build());
        }

        var led = world.Events.All.OfType<BecameLeader>().Where(e => e.Figure == figure.Id).ToList();
        if (led.Count > 0 && !(figure.IsAlive && figure.Home is { } current && world.SiteById(current) is Settlement ledNow && ledNow.LeaderId == figure.Id))
        {
            description.Add(new LinkedLineBuilder()
                .Text("Once led ")
                .List(led, (text, e) => text.Link(world.SettlementById(e.Settlement).Name, LegendRef.ForSettlement(e.Settlement)))
                .Text(".")
                .Build());
        }

        description.Add(LinkedLine.Plain(Temperament(figure.Personality)));
        description.Add(new LinkedLineBuilder()
            .Text("Traits: ")
            .List(Enum.GetValues<Trait>(), (text, trait) => text
                .Text(trait.ToString().ToLowerInvariant()).Text(" ").Number(figure.Personality[trait]))
            .Text(" (out of 100).")
            .Build());

        AddFigureList(world, description, "Parents: ", figure.Related(RelationshipType.Parent));
        AddFigureList(world, description, "Partner: ", figure.Related(RelationshipType.Partner));
        AddFigureList(world, description, "Children: ", figure.Related(RelationshipType.Child));
        AddFigureList(world, description, "Close friends: ", figure.Related(RelationshipType.Friend));
        description.AddRange(KnowledgeText.KnowsOf(figure.Knowledge, world));

        var target = LegendRef.ForFigure(figure.Id);
        string subtitle = $"{(figure.Sex == Sex.Male ? "Male" : "Female")} {kind}" + (figure.IsAlive ? string.Empty : ", dead");
        return new LegendEntry(target, figure.Name, subtitle, description, LifeOf(world, figure, TimelineOf(timelines, target)), !figure.IsAlive);
    }

    // The figure's events and decisions in date order. In the same month,
    // events come first (they happen before the month's decisions are made),
    // except those that came of one of the figure's decisions, such as an
    // arrival, which follow it.
    private static List<LegendTimelineItem> LifeOf(WorldState world, Figure figure, List<LegendTimelineItem> events)
    {
        var decisions = figure.Decisions.Entries
            .Select(entry => new LegendTimelineItem(
                entry.From, null, DecisionText.Sentence(entry, world), DecisionText.Why(entry.Decision, world)))
            .ToList();

        var life = new List<LegendTimelineItem>(events.Count + decisions.Count);
        int e = 0;
        int d = 0;
        while (e < events.Count || d < decisions.Count)
        {
            bool takeEvent = d == decisions.Count
                || (e < events.Count && !decisions[d].Date.IsBefore(events[e].Date) && !FollowsDecision(world, figure, events[e], d));
            life.Add(takeEvent ? events[e++] : decisions[d++]);
        }

        return life;
    }

    // Whether the event came of the figure's decision number 'index' or a later one.
    private static bool FollowsDecision(WorldState world, Figure figure, LegendTimelineItem item, int index) =>
        item.Event is { } id && world.Events[id].Decisions.Any(r => r.Figure == figure.Id && r.Index >= index);

    private static void AddLeadership(WorldState world, Settlement settlement, List<LinkedLine> description)
    {
        if (settlement.LeaderId is { } leader)
        {
            description.Add(new LinkedLineBuilder()
                .Text("Led by ").Link(world.FigureById(leader).Name, LegendRef.ForFigure(leader)).Text(".")
                .Build());
        }

        var notables = settlement.Residents.Where(id => id != settlement.LeaderId).ToList();
        AddFigureList(world, description, "Notable figures: ", notables);

        var pastLeaders = world.Events.All.OfType<BecameLeader>()
            .Where(e => e.Settlement == settlement.Id && e.Figure != settlement.LeaderId)
            .Select(e => e.Figure)
            .ToList();
        AddFigureList(world, description, "Past leaders: ", pastLeaders);
    }

    private static void AddFigureList(WorldState world, List<LinkedLine> description, string lead, IEnumerable<FigureId> figures)
    {
        var list = figures.ToList();
        if (list.Count > 0)
        {
            description.Add(new LinkedLineBuilder()
                .Text(lead)
                .List(list, (text, id) => text.Link(world.FigureById(id).Name, LegendRef.ForFigure(id)))
                .Text(".")
                .Build());
        }
    }

    private static string GrudgeWord(int strength) => strength switch
    {
        >= 70 => "strong",
        >= 35 => "lasting",
        _ => "faint",
    };

    private static string HarmWords(Harm harm) => harm switch
    {
        Harm.PartnerKilled => "the killing of a partner",
        Harm.ChildKilled => "the killing of a child",
        Harm.ParentKilled => "the killing of a parent",
        Harm.FriendKilled => "the killing of a close friend",
        Harm.HomeDestroyed => "the destruction of a home",
        Harm.Attacked => "an attack on it",
        _ => harm.ToString(),
    };

    // A personality in words, such as "Very ambitious, brave and solitary."
    private static string Temperament(Personality personality)
    {
        var words = new List<string>();
        foreach (var trait in Enum.GetValues<Trait>())
        {
            int distance = personality[trait] - 50;
            if (Math.Abs(distance) < NotableTraitDistance)
            {
                continue;
            }

            var (high, low) = TraitWords(trait);
            string word = distance > 0 ? high : low;
            words.Add(Math.Abs(distance) >= NotableTraitDistance * 2 ? "very " + word : word);
        }

        if (words.Count == 0)
        {
            return "Even-tempered in every way.";
        }

        string joined = words.Count == 1 ? words[0] : string.Join(", ", words[..^1]) + " and " + words[^1];
        return string.Concat(joined[..1].ToUpper(CultureInfo.InvariantCulture), joined.AsSpan(1), ".");
    }

    private static (string High, string Low) TraitWords(Trait trait) => trait switch
    {
        Trait.Aggression => ("aggressive", "peaceful"),
        Trait.Greed => ("greedy", "generous"),
        Trait.Courage => ("brave", "cowardly"),
        Trait.Ambition => ("ambitious", "unambitious"),
        Trait.Sociability => ("sociable", "solitary"),
        Trait.Loyalty => ("loyal", "fickle"),
        _ => (trait.ToString().ToLowerInvariant(), "not " + trait.ToString().ToLowerInvariant()),
    };
}
