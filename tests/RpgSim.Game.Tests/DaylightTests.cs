using RpgSim.World.History;

namespace RpgSim.Game.Tests;

public sealed class DaylightTests
{
    [Theory]
    [InlineData(0, 0, DayPhase.Night)]
    [InlineData(4, 59, DayPhase.Night)]
    [InlineData(5, 0, DayPhase.Dawn)]
    [InlineData(7, 0, DayPhase.Morning)]
    [InlineData(11, 0, DayPhase.Noon)]
    [InlineData(13, 0, DayPhase.Afternoon)]
    [InlineData(17, 0, DayPhase.Evening)]
    [InlineData(21, 0, DayPhase.Night)]
    [InlineData(23, 59, DayPhase.Night)]
    public void The_phase_follows_the_hour(int hour, int minute, DayPhase phase)
    {
        Assert.Equal(phase, Daylight.PhaseAt(At(hour, minute)));
    }

    [Fact]
    public void It_is_light_all_day_dark_at_night_and_in_between_at_dusk_and_dawn()
    {
        Assert.Equal(0.0, Daylight.DarknessAt(At(12, 0)));
        Assert.Equal(0.7, Daylight.DarknessAt(At(2, 0)), precision: 9);
        Assert.Equal(0.35, Daylight.DarknessAt(At(19, 0)), precision: 9);
        Assert.Equal(0.35, Daylight.DarknessAt(At(6, 0)), precision: 9);
        Assert.True(Daylight.DarknessAt(At(20, 0)) > Daylight.DarknessAt(At(18, 0)));
    }

    private static GameDate At(int hour, int minute) => GameDate.FromMonths(12).AddMinutes((hour * 60) + minute);
}
