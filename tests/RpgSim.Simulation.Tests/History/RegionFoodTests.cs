using RpgSim.Simulation.History;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.History;

public sealed class RegionFoodTests
{
    [Theory]
    [InlineData(Biome.Grassland)]
    [InlineData(Biome.Forest)]
    [InlineData(Biome.Taiga)]
    public void At_the_stable_population_each_worker_feeds_about_one_person(Biome biome)
    {
        int stable = RegionFood.StablePopulation(biome);

        Assert.True(stable > 0);
        Assert.InRange(RegionFood.HarvestPerPerson(biome, stable), 0.99, 1.01);
    }

    [Fact]
    public void Crowding_lowers_each_workers_harvest()
    {
        Assert.True(
            RegionFood.HarvestPerPerson(Biome.Grassland, 50) > RegionFood.HarvestPerPerson(Biome.Grassland, 400));
    }

    [Theory]
    [InlineData(Biome.Ocean)]
    [InlineData(Biome.Glacier)]
    [InlineData(Biome.Desert)]
    public void Barren_biomes_cannot_feed_a_settlement(Biome biome)
    {
        Assert.Equal(0, RegionFood.StablePopulation(biome));
    }

    [Fact]
    public void Fertile_land_feeds_more_people()
    {
        Assert.True(RegionFood.StablePopulation(Biome.Grassland) > RegionFood.StablePopulation(Biome.Taiga));
    }
}
