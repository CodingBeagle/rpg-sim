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
        var date = GameDate.FromMonths(months);

        Assert.Equal(year, date.Year);
        Assert.Equal(month, date.Month);
    }

    [Fact]
    public void Next_month_is_the_first_minute_of_the_following_month()
    {
        var date = GameDate.FromMonths(11).AddMinutes(500).NextMonth();

        Assert.Equal((2, 1), (date.Year, date.Month));
        Assert.True(GameDate.FromMonths(11).IsBefore(date));
        Assert.False(date.IsBefore(date));
        Assert.Equal(GameDate.FromMonths(12), date);
    }

    [Fact]
    public void A_month_has_four_weeks_of_seven_days_and_a_year_has_336_days()
    {
        Assert.Equal(28, GameDate.DaysPerMonth);
        Assert.Equal(336, GameDate.DaysPerYear);
        Assert.Equal(GameDate.FromMonths(1), GameDate.Start.AddMinutes(28L * 24 * 60));
    }

    [Theory]
    [InlineData(0, 1, 1, 1, 0, 0)]
    [InlineData(59, 1, 1, 1, 0, 59)]
    [InlineData(60, 1, 1, 1, 1, 0)]
    [InlineData((24 * 60) - 1, 1, 1, 1, 23, 59)]
    [InlineData(24 * 60, 1, 2, 1, 0, 0)]
    [InlineData(7 * 24 * 60, 1, 8, 2, 0, 0)]
    [InlineData((28 * 24 * 60) - 1, 1, 28, 4, 23, 59)]
    [InlineData(28 * 24 * 60, 2, 1, 1, 0, 0)]
    public void Minutes_map_to_month_day_week_hour_and_minute(long minutes, int month, int day, int week, int hour, int minute)
    {
        var date = new GameDate(minutes);

        Assert.Equal((month, day, week, hour, minute), (date.Month, date.Day, date.Week, date.Hour, date.Minute));
    }

    [Fact]
    public void Days_of_the_week_run_from_1_to_7_and_start_again_each_week()
    {
        var days = Enumerable.Range(0, 9).Select(d => GameDate.Start.AddMinutes((long)d * GameDate.MinutesPerDay).DayOfWeek);

        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 1, 2], days);
    }

    [Fact]
    public void Dates_before_the_start_keep_their_parts_in_range()
    {
        var lastMinuteBefore = GameDate.Start.AddMinutes(-1);

        Assert.Equal((0, 12, 28, 23, 59), (lastMinuteBefore.Year, lastMinuteBefore.Month, lastMinuteBefore.Day, lastMinuteBefore.Hour, lastMinuteBefore.Minute));
        Assert.Equal(-1, lastMinuteBefore.MonthsSinceStart);
        Assert.Equal((-29, 1), (GameDate.FromMonths(-360).Year, GameDate.FromMonths(-360).Month));
    }

    [Fact]
    public void Dates_thousands_of_years_back_do_not_overflow()
    {
        var ancient = GameDate.FromMonths(-5000 * GameDate.MonthsPerYear);

        Assert.Equal(-4999, ancient.Year);
        Assert.True(ancient.IsBefore(GameDate.Start));
    }

    [Fact]
    public void Dates_read_as_year_and_month()
    {
        Assert.Equal("year 3, month 5", GameDate.FromMonths(28).ToString());
    }

    [Fact]
    public void Dates_within_a_month_also_read_with_day_and_time()
    {
        var date = GameDate.FromMonths(28).AddMinutes((11L * GameDate.MinutesPerDay) + (8 * 60) + 30);

        Assert.Equal("year 3, month 5, day 12, 08:30", date.ToString());
        Assert.False(date.IsStartOfMonth);
    }
}
