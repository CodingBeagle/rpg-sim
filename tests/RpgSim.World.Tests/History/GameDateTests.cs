using RpgSim.World.History;

namespace RpgSim.World.Tests.History;

public sealed class GameDateTests
{
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(11, 1, 12)]
    [InlineData(12, 2, 1)]
    [InlineData(2399, 200, 12)]
    public void Months_since_start_map_to_year_and_month(int months, int year, int month)
    {
        var date = new GameDate(months);

        Assert.Equal(year, date.Year);
        Assert.Equal(month, date.Month);
    }

    [Fact]
    public void Next_is_one_month_later()
    {
        var date = new GameDate(11).Next();

        Assert.Equal((2, 1), (date.Year, date.Month));
        Assert.True(new GameDate(11).IsBefore(date));
        Assert.False(date.IsBefore(date));
    }

    [Fact]
    public void Dates_read_as_year_and_month()
    {
        Assert.Equal("year 3, month 5", new GameDate(28).ToString());
    }
}
