using RpgSim.World.Regions;

namespace RpgSim.World.Tests.Regions;

public sealed class RegionPositionTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 3)]
    [InlineData(2, 2, 2)]
    [InlineData(-4, 1, 4)]
    public void Steps_count_diagonal_moves_as_one(int dx, int dy, int expected)
    {
        var from = new RegionPosition(10, 10);

        Assert.Equal(expected, from.StepsTo(new RegionPosition(10 + dx, 10 + dy)));
    }
}
