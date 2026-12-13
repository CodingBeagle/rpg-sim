namespace RpgSim.Simulation.History;

/// <summary>
/// The knobs for running history. The same settings and seed always give
/// the same history. The defaults start the peoples in year 1, which suits
/// short runs; <see cref="Prototype"/> is the agreed full run.
/// </summary>
/// <param name="Years">How many years of history to simulate in all, the Age of Legends included.</param>
/// <param name="AgeOfLegendsYears">
/// How many years the Age of Legends lasts, when only legendary monsters
/// such as dragons live; the peoples appear when it ends. 0 starts them in
/// year 1, with no Age of Legends.
/// </param>
/// <param name="InitialSettlementsPerPeople">How many settlements each people starts with when it appears.</param>
/// <param name="InitialMonstersPerKind">How many grown members of each monster kind (such as dragons) appear in year 1.</param>
public sealed record HistorySettings(
    int Years = 200, int AgeOfLegendsYears = 0, int InitialSettlementsPerPeople = 4, int InitialMonstersPerKind = 1)
{
    /// <summary>
    /// The settings agreed for the history prototype: a 300-year Age of
    /// Legends with one dragon, then 200 years with the peoples.
    /// </summary>
    public static HistorySettings Prototype { get; } = new(Years: 500, AgeOfLegendsYears: 300);
}
