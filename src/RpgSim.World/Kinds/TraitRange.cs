namespace RpgSim.World.Kinds;

/// <summary>The values a trait can roll for members of a kind, both ends included, within 0 to 100.</summary>
public readonly record struct TraitRange(int Min, int Max);
