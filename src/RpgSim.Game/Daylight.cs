using RpgSim.World.History;

namespace RpgSim.Game;

/// <summary>
/// The time of day and how light it is. Sunrise and sunset are fixed for now:
/// dawn 05–07, morning 07–11, noon 11–13, afternoon 13–17, evening 17–21 and
/// night 21–05. Later they may move with the seasons.
/// </summary>
public static class Daylight
{
    // How dark full night is, from 0 (full daylight) to 1 (black).
    private const double NightDarkness = 0.7;

    /// <summary>The part of the day <paramref name="date"/> falls in.</summary>
    public static DayPhase PhaseAt(GameDate date) => date.Hour switch
    {
        < 5 => DayPhase.Night,
        < 7 => DayPhase.Dawn,
        < 11 => DayPhase.Morning,
        < 13 => DayPhase.Noon,
        < 17 => DayPhase.Afternoon,
        < 21 => DayPhase.Evening,
        _ => DayPhase.Night,
    };

    /// <summary>
    /// How dark it is at <paramref name="date"/>, from 0 (full daylight) to
    /// <see cref="NightDarkness"/> at night. It fades in through the evening
    /// and out through the dawn, minute by minute.
    /// </summary>
    public static double DarknessAt(GameDate date)
    {
        double hour = date.Hour + (date.Minute / 60.0);
        return hour switch
        {
            < 5.0 => NightDarkness,
            < 7.0 => NightDarkness * (7.0 - hour) / 2.0,
            < 17.0 => 0.0,
            < 21.0 => NightDarkness * (hour - 17.0) / 4.0,
            _ => NightDarkness,
        };
    }
}
