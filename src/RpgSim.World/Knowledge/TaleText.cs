using System.Globalization;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Legends;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Knowledge;

/// <summary>
/// A tale as one settlement tells it: its numbers grown by the tale's
/// <see cref="TaleFact.Scale"/>, its places and names blurred by its hops
/// (see <see cref="TaleDrift"/>). Places are told from where the teller
/// stands, so tellers in different places point different ways.
/// </summary>
public static class TaleText
{
    // Further than this many regions, a direction is "far to the ...".
    private const int FarSteps = 8;

    /// <summary>
    /// <paramref name="tale"/> as <paramref name="teller"/> tells it, such as
    /// "A great dragon burned a town near Wolfby, killing about 240 and
    /// carrying off about 700 gold."
    /// </summary>
    public static LinkedLine Version(TaleFact tale, Settlement teller, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(tale);
        ArgumentNullException.ThrowIfNull(teller);
        ArgumentNullException.ThrowIfNull(world);

        var telling = new Telling(tale, teller, world);
        var text = new LinkedLineBuilder();
        switch (world.Events[tale.Event])
        {
            case SettlementRaided { Outcome: RaidOutcome.Burned } raid:
                telling.Monster(text, raid.Raider, capital: true).Text(" burned ");
                telling.Place(text, raid.Settlement, "a town");
                text.Text(", killing ");
                telling.Number(text, raid.Killed).Text(" and carrying off ");
                telling.Number(text, raid.Gold).Text(" gold.");
                break;
            case SettlementRaided { Outcome: RaidOutcome.RaiderSlain } raid:
                text.Text("The people of ");
                telling.Hero(text, raid.Settlement);
                text.Text(" slew ");
                telling.Monster(text, raid.Raider, capital: false).Text(", losing ");
                telling.Number(text, raid.Killed).Text(".");
                telling.Hoard(text, raid.Raider, sameLair: false);
                break;
            case LairAttacked { Outcome: HuntOutcome.MonsterSlain } hunt:
                telling.Hunter(text, hunt).Text(" slew ");
                telling.Monster(text, hunt.Monster, capital: false).Text(" in ");
                telling.Place(text, hunt.Lair, "a lair");
                text.Text(", losing ");
                telling.Number(text, hunt.Killed).Text(" and carrying off ");
                telling.Number(text, hunt.Gold).Text(" gold.");
                telling.Hoard(text, hunt.Monster, sameLair: true);
                break;
            case SettlementAbandoned gone:
                text.Text("The last people of ");
                telling.Place(text, gone.Settlement, "a town");
                text.Text(" left it");
                if (gone.Causes.Select(id => world.Events[id]).OfType<SettlementRaided>().FirstOrDefault() is { } burning)
                {
                    text.Text(" in ruins after ");
                    telling.Monster(text, burning.Raider, capital: false).Text(" burned it");
                }

                text.Text(".");
                break;
            case var other:
                foreach (var span in HistoryText.Sentence(other, world).Spans)
                {
                    text = span.Link is { } link ? text.Link(span.Text, link) : text.Text(span.Text);
                }

                break;
        }

        return text.Build();
    }

    /// <summary>"north", "south-east" and so on: the way from <paramref name="from"/> to <paramref name="to"/>, north being up the map.</summary>
    public static string Direction(RegionPosition from, RegionPosition to)
    {
        int dx = to.X - from.X;
        int dy = to.Y - from.Y;
        // Octants of the compass; atan2 with y flipped so north is up the map.
        double angle = Math.Atan2(-dy, dx) * 180.0 / Math.PI;
        int octant = (((int)Math.Round(angle / 45.0) % 8) + 8) % 8;
        return octant switch
        {
            0 => "east",
            1 => "north-east",
            2 => "north",
            3 => "north-west",
            4 => "west",
            5 => "south-west",
            6 => "south",
            _ => "south-east",
        };
    }

    // One telling: the tale, who tells it and the world it is told in.
    private sealed record Telling(TaleFact Tale, Settlement Teller, WorldState World)
    {
        // A number as told: exact when seen, otherwise grown and rounded to two figures.
        public LinkedLineBuilder Number(LinkedLineBuilder text, double truth)
        {
            if (Tale.Scale == 1.0)
            {
                return text.Number((int)Math.Round(truth));
            }

            double told = truth * Tale.Scale;
            double rounded = told < 100 ? Math.Round(told) : RoundToTwoFigures(told);
            return text.Text("about ").Text(((long)rounded).ToString(CultureInfo.InvariantCulture));
        }

        // The monster by name while it is remembered, then "a great dragon".
        public LinkedLineBuilder Monster(LinkedLineBuilder text, FigureId monster, bool capital)
        {
            var figure = World.FigureById(monster);
            if (Tale.Hops <= TaleDrift.MonsterNamedUpTo)
            {
                return text.Link(figure.Name, LegendRef.ForFigure(monster));
            }

            return text.Text((capital ? "A" : "a") + " great " + figure.Kind.Name.ToLowerInvariant());
        }

        // The defending settlement by name while it is remembered, then where it lies.
        public LinkedLineBuilder Hero(LinkedLineBuilder text, SiteId settlement)
        {
            if (Tale.Hops <= TaleDrift.HeroNamedUpTo)
            {
                return text.Link(World.SettlementById(settlement).Name, LegendRef.ForSettlement(settlement));
            }

            return Far(text.Text("a town"), World.SiteById(settlement).Position);
        }

        // The hunter and its party while remembered, then "a band of humans".
        public LinkedLineBuilder Hunter(LinkedLineBuilder text, LairAttacked hunt)
        {
            var hunter = World.FigureById(hunt.Hunter);
            if (Tale.Hops > TaleDrift.HeroNamedUpTo)
            {
                return text.Text("A band of " + hunter.Kind.PluralName.ToLowerInvariant());
            }

            text.Link(hunter.Name, LegendRef.ForFigure(hunter.Id)).Text(" and a party of ");
            Number(text, hunt.Fighters);
            if (hunt.From is { } from)
            {
                text.Text(" from ").Link(World.SettlementById(from).Name, LegendRef.ForSettlement(from));
            }

            return text;
        }

        // Where a site is, as sharply as the tale remembers: its name, near a
        // settlement the teller knows, or a biome and a direction from the teller.
        public LinkedLineBuilder Place(LinkedLineBuilder text, SiteId siteId, string what)
        {
            var site = World.SiteById(siteId);
            switch (TaleDrift.PlaceAfter(Tale.Hops))
            {
                case PlaceDetail.Exact:
                    return text.Link(site.Name, LegendRef.ForSite(site));
                case PlaceDetail.Near when NearestKnown(site) is { } landmark:
                    return text.Text(what + " near ").Link(landmark.Name, LegendRef.ForSettlement(landmark.Id));
                default:
                    return Far(text.Text(what), site.Position);
            }
        }

        // "Its hoard of about 900 gold still lies in its lair in the hills far to the east."
        public void Hoard(LinkedLineBuilder text, FigureId monster, bool sameLair)
        {
            if (World.FigureById(monster).Home is not { } home || World.SiteById(home) is not Lair lair || lair.Hoard < 1)
            {
                return;
            }

            text.Text(sameLair ? " The rest of its hoard, " : " Its hoard, ");
            Number(text, lair.Hoard).Text(" gold, still lies ");
            if (sameLair)
            {
                text.Text("there.");
                return;
            }

            text.Text("in its lair");
            if (TaleDrift.PlaceAfter(Tale.Hops) == PlaceDetail.Exact)
            {
                text.Text(", ").Link(lair.Name, LegendRef.ForLair(lair.Id)).Text(".");
                return;
            }

            if (TaleDrift.PlaceAfter(Tale.Hops) == PlaceDetail.Near && NearestKnown(lair) is { } landmark)
            {
                text.Text(" near ").Link(landmark.Name, LegendRef.ForSettlement(landmark.Id)).Text(".");
                return;
            }

            Far(text, lair.Position).Text(".");
        }

        // " in the hills far to the east" (or "here", when it is where the teller stands).
        private LinkedLineBuilder Far(LinkedLineBuilder text, RegionPosition position)
        {
            var biome = World.Map[position.X, position.Y].Biome;
            int steps = Teller.Position.StepsTo(position);
            if (steps == 0)
            {
                return text.Text(" here");
            }

            return text.Text($" in the {WorldLegends.BiomeName(biome)} {(steps > FarSteps ? "far " : string.Empty)}to the {Direction(Teller.Position, position)}");
        }

        // The settlement nearest to the site among the teller and the places it knows, other than the site itself.
        private Settlement? NearestKnown(Site site)
        {
            var known = Teller.Knowledge.Places
                .Select(place => World.SiteById(place.Site))
                .OfType<Settlement>()
                .Append(Teller)
                .Where(s => s.Id != site.Id);
            return known
                .OrderBy(s => s.Position.StepsTo(site.Position))
                .ThenBy(s => s.Id.Value)
                .FirstOrDefault();
        }

        private static double RoundToTwoFigures(double value)
        {
            double magnitude = 1;
            while (value >= magnitude * 100)
            {
                magnitude *= 10;
            }

            return Math.Round(value / magnitude) * magnitude;
        }
    }
}
