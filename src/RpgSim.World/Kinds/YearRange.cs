namespace RpgSim.World.Kinds;

/// <summary>A span of years, both ends included, such as a kind's lifespan.</summary>
public readonly record struct YearRange(int Min, int Max);
