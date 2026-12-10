using RpgSim.Simulation.WorldGeneration;

namespace RpgSim.Simulation.Tests.WorldGeneration;

public sealed class ClimateStageTests
{
    private static readonly WorldGenSettings _settings = WorldGenSettings.Prototype;

    [Fact]
    public void South_is_warmer_than_north()
    {
        double north = ClimateStage.BaseTemperature(0, 0.0, _settings);
        double south = ClimateStage.BaseTemperature(_settings.Height - 1, 0.0, _settings);

        Assert.Equal(_settings.NorthTemperatureCelsius, north, precision: 9);
        Assert.Equal(_settings.SouthTemperatureCelsius, south, precision: 9);
    }

    [Fact]
    public void Higher_ground_is_colder_by_the_lapse_rate()
    {
        double low = ClimateStage.BaseTemperature(30, 0.0, _settings);
        double high = ClimateStage.BaseTemperature(30, 1000.0, _settings);

        Assert.Equal(6.5, low - high, precision: 9);
    }

    [Fact]
    public void Sea_depth_does_not_change_temperature()
    {
        Assert.Equal(
            ClimateStage.BaseTemperature(30, 0.0, _settings),
            ClimateStage.BaseTemperature(30, -3000.0, _settings));
    }

    [Fact]
    public void Distance_to_sea_counts_steps_from_the_nearest_sea_region()
    {
        // One sea region at the west edge of a 4x1 strip of land.
        double[,] elevations = new double[4, 1];
        elevations[0, 0] = -100.0;
        elevations[1, 0] = 10.0;
        elevations[2, 0] = 10.0;
        elevations[3, 0] = 10.0;

        int[,] distance = ClimateStage.DistanceToSea(elevations);

        Assert.Equal([0, 1, 2, 3], [distance[0, 0], distance[1, 0], distance[2, 0], distance[3, 0]]);
    }
}
