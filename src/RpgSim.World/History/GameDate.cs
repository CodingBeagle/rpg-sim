namespace RpgSim.World.History;

/// <summary>
/// A point in the world's history, counted in whole months since history
/// began. The first month is year 1, month 1. The simulation advances one
/// month at a time.
/// </summary>
public readonly record struct GameDate(int MonthsSinceStart)
{
    /// <summary>Months in a year.</summary>
    public const int MonthsPerYear = 12;

    /// <summary>The first month of history.</summary>
    public static GameDate Start => new(0);

    /// <summary>The year, starting at 1.</summary>
    public int Year => (MonthsSinceStart / MonthsPerYear) + 1;

    /// <summary>The month within the year, from 1 to 12.</summary>
    public int Month => (MonthsSinceStart % MonthsPerYear) + 1;

    /// <summary>The month after this one.</summary>
    public GameDate Next() => new(MonthsSinceStart + 1);

    /// <summary>Whether this month comes before <paramref name="other"/>.</summary>
    public bool IsBefore(GameDate other) => MonthsSinceStart < other.MonthsSinceStart;

    public override string ToString() => $"year {Year}, month {Month}";
}
