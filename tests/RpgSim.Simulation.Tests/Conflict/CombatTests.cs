using RpgSim.Simulation.Conflict;
using RpgSim.Simulation.Kinds;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Conflict;

public sealed class CombatTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();

    [Fact]
    public void Even_sides_have_an_even_chance_and_a_much_stronger_side_nearly_always_wins()
    {
        Assert.Equal(0.5, Combat.WinChance(100, 100), 9);
        Assert.Equal(1.0, Combat.WinChance(100, 400) + Combat.WinChance(400, 100), 9);
        Assert.Equal(8.0 / 9.0, Combat.WinChance(400, 100), 9);
        Assert.True(Combat.WinChance(10_000, 100) > 0.999);
    }

    [Fact]
    public void A_settlement_fights_with_a_tenth_of_its_people_helped_by_fighting_at_home()
    {
        var town = new Settlement(new SiteId(0), "Ashford", _kinds.Get("human"), new RegionPosition(0, 0), 400, GameDate.Start);

        Assert.Equal(0.1 * 400 * 10 * 1.25, Combat.SettlementStrength(town), 9);
    }

    [Theory]
    [InlineData(Health.Healthy, 1200)]
    [InlineData(Health.Wounded, 600)]
    [InlineData(Health.BadlyWounded, 300)]
    public void Wounds_weaken_a_fighter(Health health, double strength)
    {
        var dragon = new Figure(
            new FigureId(0), "Vyrnax", null, null, _kinds.Get("dragon"), GameDate.Start, 1000, new Personality([50, 50, 50, 50, 50, 50]), Sex.Male)
        {
            Health = health,
        };

        Assert.Equal(strength, Combat.FigureStrength(dragon), 9);
    }
}
