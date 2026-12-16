using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Knowledge;

public sealed class TaleTextTests
{
    private static readonly EntityKind _humans = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);

    private static readonly EntityKind _dragons = new(
        "dragon", "Dragon", "Dragons", KindCategory.Monster, new YearRange(2000, 5000), 50, 1200,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Mountain]);

    [Theory]
    [InlineData(0, 1.0, "Vyrnax burned Ashford, killing 100 and carrying off 400 gold.")]
    [InlineData(4, 1.5, "Vyrnax burned a town near Redford, killing about 150 and carrying off about 600 gold.")]
    [InlineData(8, 3.0, "A great dragon burned a town in the grassland far to the west, killing about 300 and carrying off about 1200 gold.")]
    public void A_burning_blurs_its_place_and_names_and_grows_its_numbers_with_each_retelling(int hops, double scale, string expected)
    {
        var (world, burning) = Burning();
        var teller = world.SettlementById(new SiteId(2));
        var tale = new TaleFact(GameDate.Start, FactSource.From(new SiteId(1)), hops, 85, burning.Id, burning.Date, scale);

        Assert.Equal(expected, TaleText.Version(tale, teller, world).PlainText);
    }

    [Fact]
    public void A_slain_raiders_tale_says_where_its_hoard_lies()
    {
        var (world, _) = Burning();
        var slain = world.Events.Add(new SettlementRaided(world.Events.NextId, GameDate.FromMonths(20), [], new FigureId(0), new SiteId(0), RaidOutcome.RaiderSlain, 12, 0.0, Health.Healthy));
        var teller = world.SettlementById(new SiteId(2));

        string Told(int hops) => TaleText.Version(new TaleFact(GameDate.Start, FactSource.FirstHand, hops, 90, slain.Id, slain.Date, 1.0), teller, world).PlainText;

        Assert.Equal("The people of Ashford slew Vyrnax, losing 12. Its hoard, 900 gold, still lies in its lair, Vyrnax's Lair.", Told(0));
        Assert.Equal("The people of Ashford slew a great dragon, losing 12. Its hoard, 900 gold, still lies in its lair in the mountain to the north.", Told(7));
        Assert.Equal("The people of a town in the grassland far to the west slew a great dragon, losing 12. Its hoard, 900 gold, still lies in its lair in the mountain to the north.", Told(10));
    }

    [Theory]
    [InlineData(5, 0, "east")]
    [InlineData(0, -5, "north")]
    [InlineData(-5, 5, "south-west")]
    [InlineData(-5, 1, "west")]
    public void Directions_are_told_from_the_teller_with_north_up_the_map(int dx, int dy, string expected) =>
        Assert.Equal(expected, TaleText.Direction(new RegionPosition(10, 10), new RegionPosition(10 + dx, 10 + dy)));

    // Ashford (west) is burned by Vyrnax; Redford lies next to it; Millby, far east, tells the tale and knows Redford.
    private static (WorldState World, SettlementRaided Burning) Burning()
    {
        var map = new RegionMap(32, 8);
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                map[x, y] = new Region(100, 15, 600, y == 0 ? Biome.Mountain : Biome.Grassland);
            }
        }

        var world = new WorldState(map);
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", _humans, new RegionPosition(2, 4), 100, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Redford", _humans, new RegionPosition(4, 4), 100, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(2), "Millby", _humans, new RegionPosition(28, 4), 100, GameDate.Start));
        var dragon = new Figure(new FigureId(0), "Vyrnax", null, null, _dragons, GameDate.FromMonths(-1200), 30000, new Personality([50, 50, 50, 50, 50, 50]), Sex.Male)
        {
            Home = new SiteId(3),
        };
        world.AddFigure(dragon);
        world.AddLair(new Lair(new SiteId(3), "Vyrnax's Lair", new RegionPosition(28, 0), dragon.Id, GameDate.Start) { Hoard = 900 });
        world.SettlementById(new SiteId(2)).Knowledge.Learn(
            new PlaceFact(GameDate.Start, FactSource.FirstHand, 0, 55, new SiteId(1), new RegionPosition(4, 4), 100, 0, GameDate.Start));
        var burning = world.Events.Add(new SettlementRaided(world.Events.NextId, GameDate.FromMonths(12), [], dragon.Id, new SiteId(0), RaidOutcome.Burned, 100, 400.0, Health.Healthy));
        return (world, (SettlementRaided)burning);
    }
}
