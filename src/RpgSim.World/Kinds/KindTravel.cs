namespace RpgSim.World.Kinds;

/// <summary>How members of a kind get around the region map.</summary>
/// <param name="RegionsPerMonth">How many regions a member covers in a month of travel.</param>
/// <param name="Flies">
/// Whether members fly: fliers go straight over land and sea, walkers keep
/// to land and go around water.
/// </param>
/// <param name="RestMonths">
/// How long a member takes, after coming home from a trip, before it is
/// fully keen to set out again: a year for people, years for a dragon.
/// </param>
public readonly record struct KindTravel(int RegionsPerMonth, bool Flies, int RestMonths = KindTravel.DefaultRestMonths)
{
    /// <summary>The rest after a trip for kinds that do not set their own: a year.</summary>
    public const int DefaultRestMonths = 12;

    /// <summary>One region a month on foot, for kinds built in code without travel data.</summary>
    public static KindTravel Default => new(1, Flies: false);
}
