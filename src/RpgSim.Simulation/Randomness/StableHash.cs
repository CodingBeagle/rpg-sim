namespace RpgSim.Simulation.Randomness;

/// <summary>
/// Hash functions whose results never change between runs, machines or .NET
/// versions. Use these instead of <see cref="object.GetHashCode"/> wherever a
/// hash feeds the simulation: <c>string.GetHashCode</c> is randomized per
/// process, which would break seeded reproducibility.
/// </summary>
public static class StableHash
{
    private const ulong FnvOffsetBasis = 14695981039346656037;
    private const ulong FnvPrime = 1099511628211;

    /// <summary>Hashes a string (FNV-1a over its UTF-16 code units, then mixed).</summary>
    public static ulong Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        ulong hash = FnvOffsetBasis;
        foreach (char c in text)
        {
            hash ^= c;
            hash *= FnvPrime;
        }

        return Mix(hash);
    }

    /// <summary>Combines two values into one well-distributed hash. Order matters.</summary>
    public static ulong Combine(ulong first, ulong second) =>
        Mix(first ^ (Mix(second) + 0x9E3779B97F4A7C15 + (first << 6) + (first >> 2)));

    /// <summary>Combines three values into one well-distributed hash. Order matters.</summary>
    public static ulong Combine(ulong first, ulong second, ulong third) =>
        Combine(Combine(first, second), third);

    /// <summary>
    /// Scrambles the bits of <paramref name="value"/> so that nearby inputs give
    /// unrelated outputs (the SplitMix64 finalizer).
    /// </summary>
    public static ulong Mix(ulong value)
    {
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
        return value ^ (value >> 31);
    }
}
