using RpgSim.World.History;
using RpgSim.World.Knowledge;

namespace RpgSim.World.Tests.Knowledge;

public sealed class TaleStagesTests
{
    [Theory]
    [InlineData(0, TaleStage.Recent)]
    [InlineData(49, TaleStage.Recent)]
    [InlineData(50, TaleStage.Legend)]
    [InlineData(199, TaleStage.Legend)]
    [InlineData(200, TaleStage.Myth)]
    public void A_tale_becomes_a_legend_at_50_years_and_a_myth_at_200(int years, TaleStage expected)
    {
        var happened = GameDate.FromMonths(3);
        var now = GameDate.FromMonths(3 + (years * GameDate.MonthsPerYear));

        Assert.Equal(expected, TaleStages.Of(happened, now));
    }
}
