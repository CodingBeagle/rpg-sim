namespace RpgSim.World.Kinds;

/// <summary>How members of a kind get around the region map.</summary>
/// <param name="RegionsPerMonth">How many regions a member covers in a month of travel.</param>
/// <param name="Flies">
/// Whether members fly: fliers go straight over land and sea, walkers keep
/// to land and go around water.
/// </param>
public readonly record struct KindTravel(int RegionsPerMonth, bool Flies)
{
    /// <summary>One region a month on foot, for kinds built in code without travel data.</summary>
    public static KindTravel Default => new(1, Flies: false);
}
