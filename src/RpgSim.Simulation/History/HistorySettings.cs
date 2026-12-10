namespace RpgSim.Simulation.History;

/// <summary>The knobs for running history. The same settings and seed always give the same history.</summary>
/// <param name="Years">How many years of history to simulate before the world is ready.</param>
/// <param name="InitialSettlementsPerPeople">How many settlements each people starts with in year 1.</param>
public sealed record HistorySettings(int Years = 200, int InitialSettlementsPerPeople = 4)
{
    /// <summary>The settings agreed for the history prototype: 200 years.</summary>
    public static HistorySettings Prototype { get; } = new();
}
