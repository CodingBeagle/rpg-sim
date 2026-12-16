namespace RpgSim.World.Knowledge;

/// <summary>
/// How a tale drifts with each retelling (decided with the maintainer 2026-12-16):
/// its numbers grow by a random factor each time, its places blur from the
/// exact site, to "near" a settlement the teller knows, to a biome and a
/// direction from the teller, and its names fade, the monster's first.
/// </summary>
public static class TaleDrift
{
    /// <summary>The smallest factor one retelling multiplies a tale's numbers by.</summary>
    public const double MinGrowth = 0.9;

    /// <summary>The largest factor (exclusive) one retelling multiplies a tale's numbers by.</summary>
    public const double MaxGrowth = 1.4;

    /// <summary>A place told with more retellings than this is only "near" a settlement the teller knows.</summary>
    public const int ExactPlaceUpTo = 2;

    /// <summary>A place told with more retellings than this is only a biome and a direction from the teller.</summary>
    public const int NearPlaceUpTo = 6;

    /// <summary>After this many retellings the monster's name is forgotten: "a great dragon".</summary>
    public const int MonsterNamedUpTo = 5;

    /// <summary>After this many retellings the hero's or the defending settlement's name is forgotten.</summary>
    public const int HeroNamedUpTo = 9;

    /// <summary>How sharply a place is told after <paramref name="hops"/> retellings.</summary>
    public static PlaceDetail PlaceAfter(int hops) =>
        hops <= ExactPlaceUpTo ? PlaceDetail.Exact
        : hops <= NearPlaceUpTo ? PlaceDetail.Near
        : PlaceDetail.Direction;
}

/// <summary>How sharply a tale tells where something happened.</summary>
public enum PlaceDetail
{
    /// <summary>The site itself, by name.</summary>
    Exact,

    /// <summary>Near a settlement the teller knows.</summary>
    Near,

    /// <summary>Only the biome and the direction from the teller.</summary>
    Direction,
}
