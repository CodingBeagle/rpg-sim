using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Legends;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Legends;

public sealed class WorldLegendsTests
{
    private static readonly EntityKind _humans = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);

    private static readonly LegendRef _ashford = LegendRef.ForSettlement(new SiteId(0));
    private static readonly LegendRef _elmby = LegendRef.ForSettlement(new SiteId(1));

    // Ashford founds Elmby, they trade, and Elmby starves and is abandoned.
    private static WorldState SmallHistory()
    {
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", _humans, new RegionPosition(2, 3), 120, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Elmby", _humans, new RegionPosition(4, 3), 30, GameDate.FromMonths(28)));
        world.SettlementById(new SiteId(0)).AddTradePartner(new SiteId(1));
        world.SettlementById(new SiteId(1)).AddTradePartner(new SiteId(0));

        var log = world.Events;
        log.Add(new SettlementFounded(log.NextId, GameDate.Start, [], new SiteId(0), null, 120));
        log.Add(new SettlementFounded(log.NextId, GameDate.FromMonths(28), [], new SiteId(1), new SiteId(0), 30));
        log.Add(new TradeBegan(log.NextId, GameDate.FromMonths(28), [new EventId(1)], new SiteId(0), new SiteId(1)));
        log.Add(new FamineStruck(log.NextId, GameDate.FromMonths(40), [], new SiteId(1), 4));
        var abandoned = log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(50), [], new SiteId(1)));
        world.SettlementById(new SiteId(1)).Abandon(abandoned.Id);
        world.Date = GameDate.FromMonths(60);
        return world;
    }

    [Fact]
    public void Entries_are_the_world_then_peoples_then_settlements_by_name()
    {
        var legends = WorldLegends.Build(SmallHistory());

        Assert.Equal(["The World", "Humans", "Ashford", "Elmby"], legends.Entries.Select(e => e.Title));
        Assert.Equal(LegendRef.World, legends.Entries[0].Ref);
    }

    [Fact]
    public void A_lair_has_a_page_naming_its_owner_and_hoard_and_its_owners_kind_is_a_creature()
    {
        var dragons = new EntityKind(
            "dragon", "Dragon", "Dragons", KindCategory.Monster, new YearRange(2000, 5000), 50, 1200,
            [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Mountain]);
        var world = new WorldState(new RegionMap(8, 8));
        var dragon = new Figure(new FigureId(0), "Vyrnax", null, null, dragons, GameDate.FromMonths(-1200), 30000, new Personality([50, 50, 50, 50, 50, 50]), Sex.Male)
        {
            Home = new SiteId(0),
            Position = new RegionPosition(5, 5),
        };
        world.AddFigure(dragon);
        world.AddLair(new Lair(new SiteId(0), "Vyrnax's Mountain Lair", new RegionPosition(5, 5), dragon.Id, GameDate.Start) { Hoard = 320.4 });
        var appeared = world.Events.Add(new MonsterAppeared(world.Events.NextId, GameDate.Start, [], dragon.Id, new RegionPosition(5, 5)));
        world.Events.Add(new LairMade(world.Events.NextId, GameDate.Start, [appeared.Id], dragon.Id, new SiteId(0), null));

        var legends = WorldLegends.Build(world);

        var lair = legends.Get(LegendRef.ForLair(new SiteId(0)));
        Assert.Contains(lair.Description, line => line.PlainText.StartsWith("The lair of Vyrnax, a dragon", StringComparison.Ordinal));
        Assert.Contains(lair.Description, line => line.PlainText == "Its hoard holds 320 gold.");
        Assert.Equal([1], lair.Timeline.Select(item => item.Event!.Value.Value));
        Assert.Equal(LegendCategory.Creature, LegendRef.ForKind(dragons).Category);
        Assert.Equal([0], legends.Get(LegendRef.ForKind(dragons)).Timeline.Select(item => item.Event!.Value.Value));
        Assert.Contains(legends.Get(LegendRef.World).Timeline, item => item.Event == appeared.Id);
    }

    [Fact]
    public void A_burned_town_reads_as_ruins_and_a_bereaved_figure_shows_its_grudge()
    {
        var dragons = new EntityKind(
            "dragon", "Dragon", "Dragons", KindCategory.Monster, new YearRange(2000, 5000), 50, 1200,
            [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Mountain]);
        var world = SmallHistory();
        var dragon = new Figure(world.NextFigureId, "Vyrnax", null, null, dragons, GameDate.FromMonths(-1200), 30000, new Personality([50, 50, 50, 50, 50, 50]), Sex.Male)
        {
            Health = Health.Wounded,
            HealthSince = GameDate.FromMonths(60),
        };
        world.AddFigure(dragon);
        var widow = new Figure(world.NextFigureId, "Edda", new SiteId(0), "Ashford", _humans, GameDate.Start, 900, new Personality([50, 50, 50, 50, 50, 50]), Sex.Female)
        {
            Home = new SiteId(0),
        };
        world.AddFigure(widow);
        var log = world.Events;
        var raid = log.Add(new SettlementRaided(log.NextId, GameDate.FromMonths(60), [], dragon.Id, new SiteId(1), RaidOutcome.Burned, 20, 150.0, Health.Wounded));
        var ruin = log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(60), [raid.Id], new SiteId(2)));
        widow.AddGrudge(new Grudge(dragon.Id, Harm.PartnerKilled, raid.Id, 90));
        var ruins = new Settlement(new SiteId(2), "Oakby", _humans, new RegionPosition(6, 6), 5, GameDate.Start) { Wealth = 150.4 };
        world.AddSettlement(ruins);
        ruins.Abandon(ruin.Id);

        var legends = WorldLegends.Build(world);

        Assert.Equal("Vyrnax burned Elmby, killing 20 and carrying off 150 gold.", HistoryText.Sentence(raid, world).PlainText);
        var oakby = legends.Get(LegendRef.ForSettlement(new SiteId(2)));
        Assert.Contains(oakby.Description, line => line.PlainText == "In ruins: burned by Vyrnax in year 6, month 1.");
        Assert.Contains(oakby.Description, line => line.PlainText == "150 gold lies in the ruins.");
        Assert.Contains(
            legends.Get(LegendRef.ForFigure(widow.Id)).Description,
            line => line.PlainText == "Holds a strong grudge against Vyrnax, for the killing of a partner (year 6, month 1).");
        Assert.Contains(legends.Get(LegendRef.ForFigure(dragon.Id)).Description, line => line.PlainText == "Wounded since year 6, month 1.");

        var lair = new Lair(world.NextSiteId, "Vyrnax's Lair", new RegionPosition(7, 7), dragon.Id, GameDate.Start);
        world.AddLair(lair);
        var hunt = log.Add(new LairAttacked(
            log.NextId, GameDate.FromMonths(61), [], widow.Id, [], new SiteId(0), dragon.Id, lair.Id, HuntOutcome.MonsterWounded, 21, 3, 0.0, Health.BadlyWounded));
        Assert.Equal(
            "Edda of Ashford and a party of 21 from Ashford attacked Vyrnax in Vyrnax's Lair and left it badly wounded, but were driven off, losing 3.",
            HistoryText.Sentence(hunt, world).PlainText);
    }

    [Fact]
    public void A_tale_has_its_own_page_naming_who_tells_it_and_the_settlements_list_their_tales()
    {
        var world = SmallHistory();
        var fall = new EventId(4);
        world.AddTale(fall);
        world.SettlementById(new SiteId(0)).Tales.Learn(
            new TaleFact(GameDate.FromMonths(51), FactSource.From(new SiteId(1)), 2, 90, fall, GameDate.FromMonths(50), 1.3));
        world.Date = GameDate.FromMonths(50 + (60 * GameDate.MonthsPerYear));

        var legends = WorldLegends.Build(world);

        var tale = legends.Get(LegendRef.ForTale(fall));
        Assert.Equal(("The fall of Elmby", "A legend"), (tale.Title, tale.Subtitle));
        Assert.Contains(tale.Description, line => line.PlainText == "It is told in one settlement, the farthest after 2 retellings.");
        Assert.Contains(tale.Description, line => line.PlainText == "Told in Ashford (after 2 retellings).");
        Assert.Equal(LegendRef.ForTale(fall), legends.Entries[^1].Ref);
        Assert.Contains(
            legends.Get(_ashford).Description,
            line => line.PlainText.StartsWith("- The fall of Elmby, a legend: ", StringComparison.Ordinal)
                && line.PlainText.EndsWith("Heard from Elmby in year 5, month 4, after 2 retellings.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_tale_no_one_tells_any_more_is_forgotten()
    {
        var world = SmallHistory();
        world.AddTale(new EventId(4));

        var tale = WorldLegends.Build(world).Get(LegendRef.ForTale(new EventId(4)));

        Assert.True(tale.IsGone);
        Assert.Equal("A recent tale, forgotten", tale.Subtitle);
    }

    [Fact]
    public void A_settlement_timeline_holds_every_event_it_took_part_in()
    {
        var legends = WorldLegends.Build(SmallHistory());

        Assert.Equal([0, 1, 2], legends.Get(_ashford).Timeline.Select(item => item.Event!.Value.Value));
        Assert.Equal([1, 2, 3, 4], legends.Get(_elmby).Timeline.Select(item => item.Event!.Value.Value));
    }

    [Fact]
    public void The_world_and_people_timelines_leave_out_trade()
    {
        var legends = WorldLegends.Build(SmallHistory());

        Assert.Equal([0, 1, 3, 4], legends.Get(LegendRef.World).Timeline.Select(item => item.Event!.Value.Value));
        Assert.Equal([0, 1, 3, 4], legends.Get(LegendRef.ForKind(_humans)).Timeline.Select(item => item.Event!.Value.Value));
    }

    [Fact]
    public void An_abandoned_settlement_is_marked_gone_and_says_when()
    {
        var elmby = WorldLegends.Build(SmallHistory()).Get(_elmby);

        Assert.True(elmby.IsGone);
        Assert.Equal("Human settlement, abandoned", elmby.Subtitle);
        Assert.Contains(elmby.Description, line => line.PlainText == "Abandoned in year 5, month 3.");
        Assert.Contains(elmby.Description, line => line.PlainText == "Founded in year 3, month 5 by 30 settlers from Ashford.");
    }

    [Fact]
    public void Names_in_descriptions_and_timelines_link_to_their_entries()
    {
        var legends = WorldLegends.Build(SmallHistory());
        var ashford = legends.Get(_ashford);

        var trades = ashford.Description.Single(line => line.PlainText == "Once traded with Elmby.");
        Assert.Contains(trades.Spans, span => span is { Text: "Elmby", Link: { } link } && link == _elmby);

        var famine = legends.Get(_elmby).Timeline.Single(item => item.Event == new EventId(3)).Text;
        Assert.Equal("Famine struck Elmby; 4 starved.", famine.PlainText);
        Assert.Contains(famine.Spans, span => span.Link == _elmby);

        Assert.All(
            legends.Entries.SelectMany(e => e.Description.Concat(e.Timeline.Select(item => item.Text))).SelectMany(line => line.Spans),
            span => Assert.True(span.Link is null || legends.Contains(span.Link.Value), $"{span.Link} has no entry"));
    }

    [Fact]
    public void Search_matches_titles_ignoring_case()
    {
        var legends = WorldLegends.Build(SmallHistory());

        Assert.Equal(["Ashford"], legends.Search("ASH").Select(e => e.Title));
        Assert.Equal(legends.Entries, legends.Search("  "));
        Assert.Empty(legends.Search("zzz"));
    }
}
