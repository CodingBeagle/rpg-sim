using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Legends;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.History;

public sealed class HistorySimulationTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();

    // Several tests read the same history, so it is computed once. Sixty
    // years is long enough for settlers to spread and short enough to stay fast.
    private static readonly Lazy<WorldState> _seedOneHistory = new(() =>
        HistorySimulation.Run(1, WorldGenSettings.Prototype, new HistorySettings(Years: 60), _kinds));

    [Fact]
    public void Each_people_starts_with_its_first_settlements_in_its_habitats()
    {
        var settings = new HistorySettings();
        var simulation = HistorySimulation.Begin(1, WorldGenSettings.Prototype, settings, _kinds);
        var world = simulation.World;

        foreach (var people in _kinds.All.Where(kind => kind.Category == KindCategory.People))
        {
            var settlements = world.Settlements.Where(s => s.People == people).ToList();

            Assert.Equal(settings.InitialSettlementsPerPeople, settlements.Count);
            Assert.All(settlements, s => Assert.Contains(world.Map[s.Position.X, s.Position.Y].Biome, people.Habitats));
        }
    }

    [Fact]
    public void First_settlements_are_spread_apart()
    {
        var world = HistorySimulation.Begin(1, WorldGenSettings.Prototype, new HistorySettings(), _kinds).World;

        foreach (var a in world.Settlements)
        {
            foreach (var b in world.Settlements.Where(b => b.Id.Value > a.Id.Value))
            {
                Assert.True(
                    a.Position.StepsTo(b.Position) >= SettlementPlacement.InitialSpacing,
                    $"{a} and {b} are too close");
            }
        }
    }

    [Fact]
    public void Advancing_a_month_moves_the_calendar()
    {
        var simulation = HistorySimulation.Begin(1, WorldGenSettings.Prototype, HistorySettings.Prototype, _kinds);

        simulation.AdvanceMonth();
        simulation.AdvanceMonth();

        Assert.Equal(new GameDate(2), simulation.World.Date);
    }

    [Fact]
    public void Running_history_takes_the_configured_number_of_years()
    {
        var world = HistorySimulation.Run(1, WorldGenSettings.Prototype, new HistorySettings(Years: 3), _kinds);

        Assert.Equal(new GameDate(36), world.Date);
    }

    [Fact]
    public void Same_seed_gives_an_identical_history()
    {
        var settings = new HistorySettings(Years: 20);
        var first = HistorySimulation.Run(5, WorldGenSettings.Prototype, settings, _kinds);
        var second = HistorySimulation.Run(5, WorldGenSettings.Prototype, settings, _kinds);

        Assert.Equal(HistoryText.DescribeAll(first), HistoryText.DescribeAll(second));
    }

    [Fact]
    public void Settlements_spread_over_sixty_years()
    {
        var world = _seedOneHistory.Value;

        int founded = world.Events.All.OfType<SettlementFounded>().Count(e => e.Origin is not null);

        Assert.True(founded >= 10, $"Only {founded} settlements were founded by settlers");
    }

    [Fact]
    public void Living_settlements_never_crowd_each_other()
    {
        var living = _seedOneHistory.Value.Settlements.Where(s => !s.IsAbandoned).ToList();

        foreach (var a in living)
        {
            foreach (var b in living.Where(b => b.Id.Value > a.Id.Value))
            {
                Assert.True(
                    a.Position.StepsTo(b.Position) >= SettlementPlacement.MinimumSpacing,
                    $"{a} and {b} are too close");
            }
        }
    }

    [Fact]
    public void Trade_links_join_nearby_settlements_of_the_same_people_both_ways()
    {
        var world = _seedOneHistory.Value;

        foreach (var trade in world.Events.All.OfType<TradeBegan>())
        {
            Settlement first = world.SettlementById(trade.First);
            Settlement second = world.SettlementById(trade.Second);

            Assert.Equal(first.People, second.People);
            Assert.True(first.Position.StepsTo(second.Position) <= SettlementFounding.TradeRange);
            Assert.Contains(second.Id, first.TradePartners);
            Assert.Contains(first.Id, second.TradePartners);
            Assert.Single(trade.Causes);
            Assert.IsType<SettlementFounded>(world.Events[trade.Causes[0]]);
        }
    }

    [Fact]
    public void Settlements_stay_within_sane_bounds()
    {
        foreach (var settlement in _seedOneHistory.Value.Settlements)
        {
            Assert.InRange(settlement.Population, 0, (int)RegionFood.BaseCapacity * 2);
            Assert.True(settlement.Food >= 0.0, $"{settlement} has negative food");
            Assert.True(settlement.Wealth is >= 0.0 and < 100_000.0, $"{settlement} has wealth {settlement.Wealth}");
        }
    }

    [Fact]
    public void Seed_1_legends_have_a_page_per_settlement_and_every_link_works()
    {
        var world = _seedOneHistory.Value;
        var legends = WorldLegends.Build(world);

        Assert.All(world.Settlements, s => Assert.True(legends.Contains(LegendRef.ForSettlement(s.Id)), $"{s} has no page"));
        Assert.NotEmpty(world.Lairs);
        Assert.All(world.Lairs, l => Assert.True(legends.Contains(LegendRef.ForLair(l.Id)), $"{l} has no page"));
        Assert.All(
            legends.Entries.SelectMany(e => e.Description.Concat(e.Timeline.Select(item => item.Text))).SelectMany(line => line.Spans),
            span => Assert.True(span.Link is null || legends.Contains(span.Link.Value), $"{span.Link} has no page"));

        int sitesInEvents = world.Events.All.Sum(e => e.Sites.Distinct().Count());
        int siteTimelineItems = legends.Entries
            .Where(e => e.Ref.Category is LegendCategory.Settlement or LegendCategory.Lair)
            .Sum(e => e.Timeline.Count);
        Assert.Equal(sitesInEvents, siteTimelineItems);
    }

    [Fact]
    public void The_first_ten_years_of_seed_1_never_change_unintentionally()
    {
        // The snapshot is the seed-1 event log for ten years, as text, so a
        // change to history shows up as a readable diff. If you changed the
        // simulation on purpose, regenerate the file (see the Simulation
        // README) and review the diff like any other change.
        string snapshotPath = Path.Combine(AppContext.BaseDirectory, "History", "Snapshots", "seed-1-ten-years.txt");
        string expected = File.ReadAllText(snapshotPath).ReplaceLineEndings("\n");
        var world = HistorySimulation.Run(1, WorldGenSettings.Prototype, new HistorySettings(Years: 10), _kinds);

        Assert.Equal(expected, HistoryText.DescribeAll(world));
    }
}
