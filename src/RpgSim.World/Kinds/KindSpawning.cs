namespace RpgSim.World.Kinds;

/// <summary>
/// How a kind that does not breed, such as dragons, comes into the world: a
/// grown member may appear once every <c>EveryYears</c> years, with
/// probability <c>Chance</c>.
/// </summary>
/// <param name="EveryYears">How many years apart the chances come.</param>
/// <param name="Chance">The probability, from 0 to 1, that a new member appears at each chance.</param>
public readonly record struct KindSpawning(int EveryYears, double Chance);
