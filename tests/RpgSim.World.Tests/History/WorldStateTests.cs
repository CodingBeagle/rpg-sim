using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.History;

public sealed class WorldStateTests
{
    private static readonly EntityKind _humans = new(
        "human", "Human", "Humans", KindCategory.People, new YearRange(55, 80), 16, 10,
        [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.Survive], [Biome.Grassland]);

    [Fact]
    public void Settlements_and_lairs_share_one_id_sequence_and_one_site_per_region()
    {
        var world = new WorldState(new RegionMap(8, 8));
        world.AddLair(new Lair(new SiteId(0), "Vyrnax's Mountain Lair", new RegionPosition(2, 2), new FigureId(0), GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Ashford", _humans, new RegionPosition(4, 4), 100, GameDate.Start));

        Assert.Equal(new SiteId(2), world.NextSiteId);
        Assert.IsType<Lair>(world.SiteAt(new RegionPosition(2, 2)));
        Assert.Null(world.SettlementAt(new RegionPosition(2, 2)));
        Assert.Throws<ArgumentException>(() => world.SettlementById(new SiteId(0)));
        Assert.Throws<ArgumentException>(() =>
            world.AddSettlement(new Settlement(new SiteId(2), "Elmby", _humans, new RegionPosition(2, 2), 30, GameDate.Start)));
    }
}
