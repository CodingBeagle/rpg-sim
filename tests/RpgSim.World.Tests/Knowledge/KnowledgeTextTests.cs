using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Knowledge;

public sealed class KnowledgeTextTests
{
    [Fact]
    public void A_known_place_says_what_was_believed_and_who_told_it()
    {
        var people = new EntityKind(
            "human", "Human", "Humans", KindCategory.People, new YearRange(60, 80), 16, 10,
            [.. Enum.GetValues<Trait>().Select(_ => new TraitRange(0, 100))], [Goal.GainWealth], [Biome.Grassland]);
        var world = new WorldState(new RegionMap(8, 8));
        world.AddSettlement(new Settlement(new SiteId(0), "Ashford", people, new RegionPosition(1, 1), 100, GameDate.Start));
        world.AddSettlement(new Settlement(new SiteId(1), "Redford", people, new RegionPosition(5, 2), 100, GameDate.Start));
        var fact = new PlaceFact(GameDate.FromMonths(24), FactSource.From(new SiteId(0)), 2, 25, new SiteId(1), new RegionPosition(5, 2), 412, 1437.4, GameDate.FromMonths(12));

        Assert.Equal(
            "- Redford at (5, 2): about 412 people and 1437 gold, as of year 2, month 1. Heard from Ashford in year 3, month 1, after 2 retellings.",
            KnowledgeText.Line(fact, world).PlainText);
    }
}
