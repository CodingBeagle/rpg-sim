namespace RpgSim.World.History;

/// <summary>
/// A point in the world's time, counted in minutes since history began:
/// year 1, month 1, day 1 at 00:00. The history simulation and the game share
/// this one clock. History advances a whole month at a time; play advances it
/// minute by minute.
/// </summary>
/// <remarks>
/// The calendar is regular: 12 months of 4 weeks of 7 days, so every month has
/// 28 days and a year has 336, with no leap years. Dates before the start, such
/// as the births of figures who exist when history begins, are negative.
/// </remarks>
/// <param name="MinutesSinceStart">Minutes since year 1, month 1, day 1, 00:00.</param>
public readonly record struct GameDate(long MinutesSinceStart)
{
    /// <summary>Minutes in an hour.</summary>
    public const int MinutesPerHour = 60;

    /// <summary>Hours in a day.</summary>
    public const int HoursPerDay = 24;

    /// <summary>Days in a week.</summary>
    public const int DaysPerWeek = 7;

    /// <summary>Weeks in a month.</summary>
    public const int WeeksPerMonth = 4;

    /// <summary>Months in a year.</summary>
    public const int MonthsPerYear = 12;

    /// <summary>Minutes in a day.</summary>
    public const int MinutesPerDay = MinutesPerHour * HoursPerDay;

    /// <summary>Days in a month; the same for every month.</summary>
    public const int DaysPerMonth = DaysPerWeek * WeeksPerMonth;

    /// <summary>Days in a year.</summary>
    public const int DaysPerYear = DaysPerMonth * MonthsPerYear;

    /// <summary>Minutes in a month.</summary>
    public const int MinutesPerMonth = MinutesPerDay * DaysPerMonth;

    /// <summary>The first minute of history.</summary>
    public static GameDate Start => new(0);

    /// <summary>The first minute of the month <paramref name="monthsSinceStart"/> months after the start.</summary>
    public static GameDate FromMonths(int monthsSinceStart) => new((long)monthsSinceStart * MinutesPerMonth);

    /// <summary>Whole months since history began, rounded down.</summary>
    public int MonthsSinceStart => (int)FloorDivide(MinutesSinceStart, MinutesPerMonth);

    /// <summary>The year, starting at 1.</summary>
    public int Year => (int)FloorDivide(MonthsSinceStart, MonthsPerYear) + 1;

    /// <summary>The month within the year, from 1 to 12.</summary>
    public int Month => (int)FloorModulo(MonthsSinceStart, MonthsPerYear) + 1;

    /// <summary>The day within the month, from 1 to 28.</summary>
    public int Day => (int)(FloorModulo(MinutesSinceStart, MinutesPerMonth) / MinutesPerDay) + 1;

    /// <summary>The week within the month, from 1 to 4.</summary>
    public int Week => ((Day - 1) / DaysPerWeek) + 1;

    /// <summary>The day within the week, from 1 to 7.</summary>
    public int DayOfWeek => ((Day - 1) % DaysPerWeek) + 1;

    /// <summary>The hour of the day, from 0 to 23.</summary>
    public int Hour => (int)(FloorModulo(MinutesSinceStart, MinutesPerDay) / MinutesPerHour);

    /// <summary>The minute of the hour, from 0 to 59.</summary>
    public int Minute => (int)FloorModulo(MinutesSinceStart, MinutesPerHour);

    /// <summary>Whether this is the first minute of a month, where history's monthly ticks fall.</summary>
    public bool IsStartOfMonth => FloorModulo(MinutesSinceStart, MinutesPerMonth) == 0;

    /// <summary>The first minute of the month after this one.</summary>
    public GameDate NextMonth() => FromMonths(MonthsSinceStart + 1);

    /// <summary>This date moved by <paramref name="minutes"/>, which may be negative.</summary>
    public GameDate AddMinutes(long minutes) => new(MinutesSinceStart + minutes);

    /// <summary>Whether this date comes before <paramref name="other"/>.</summary>
    public bool IsBefore(GameDate other) => MinutesSinceStart < other.MinutesSinceStart;

    /// <summary>
    /// "year 3, month 5" at the start of a month, where history happens, and
    /// "year 3, month 5, day 12, 08:30" at any other time.
    /// </summary>
    public override string ToString() =>
        IsStartOfMonth
            ? $"year {Year}, month {Month}"
            : $"year {Year}, month {Month}, day {Day}, {Hour:00}:{Minute:00}";

    // Division and remainder that round towards minus infinity, so dates
    // before the start still have days and hours in their normal ranges.
    private static long FloorDivide(long value, long divisor)
    {
        long quotient = value / divisor;
        return (value % divisor) < 0 ? quotient - 1 : quotient;
    }

    private static long FloorModulo(long value, long divisor) => value - (FloorDivide(value, divisor) * divisor);
}
