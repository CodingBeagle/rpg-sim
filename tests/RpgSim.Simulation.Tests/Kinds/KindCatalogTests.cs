using RpgSim.Simulation.Kinds;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Tests.Kinds;

public sealed class KindCatalogTests
{
    [Fact]
    public void Bundled_kinds_are_the_prototype_humans_orcs_and_dragons()
    {
        var catalog = KindLoader.LoadBundled();

        Assert.Equal(["dragon", "human", "orc"], catalog.All.Select(kind => kind.Id));
        Assert.Equal(KindCategory.People, catalog.Get("human").Category);
        Assert.Equal(KindCategory.People, catalog.Get("orc").Category);
        Assert.Equal(KindCategory.Monster, catalog.Get("dragon").Category);
    }

    [Fact]
    public void Peoples_have_settlement_names_and_monsters_do_not()
    {
        var catalog = KindLoader.LoadBundled();

        Assert.NotNull(catalog.Get("human").SettlementNames);
        Assert.NotNull(catalog.Get("orc").SettlementNames);
        Assert.Null(catalog.Get("dragon").SettlementNames);
    }

    [Fact]
    public void Human_strength_is_the_unit_of_the_strength_scale()
    {
        Assert.Equal(10, KindLoader.LoadBundled().Get("human").Strength);
    }

    [Fact]
    public void Dragons_are_greedy_and_long_lived()
    {
        var dragon = KindLoader.LoadBundled().Get("dragon");

        Assert.True(dragon.RangeOf(Trait.Greed).Min >= 70);
        Assert.True(dragon.LifespanYears.Min >= 400);
        Assert.Contains(Goal.GainWealth, dragon.Goals);
    }

    [Fact]
    public void Kinds_are_sorted_by_id_whatever_order_they_are_given_in()
    {
        var bundled = KindLoader.LoadBundled().All;

        var catalog = new KindCatalog(bundled.Reverse());

        Assert.Equal(bundled, catalog.All);
    }

    [Fact]
    public void Duplicate_ids_are_rejected()
    {
        var human = KindLoader.LoadBundled().Get("human");

        Assert.Throws<KindDefinitionException>(() => new KindCatalog([human, human]));
    }

    [Fact]
    public void Unknown_id_is_reported_by_name()
    {
        var catalog = KindLoader.LoadBundled();

        var error = Assert.Throws<KeyNotFoundException>(() => catalog.Get("elf"));
        Assert.Contains("elf", error.Message, StringComparison.Ordinal);
        Assert.False(catalog.TryGet("elf", out _));
    }
}
