namespace RpgSim.Simulation.Randomness;

/// <summary>
/// The only source of randomness in the simulation. Given the same seed it
/// produces the same numbers on every machine and .NET version, which is what
/// lets a world and its whole history be reproduced from one seed.
/// </summary>
/// <remarks>
/// <para>
/// The algorithm is xoshiro256** seeded through SplitMix64. We own it instead
/// of using <see cref="Random"/>, whose algorithm is not promised to stay the
/// same across .NET versions.
/// </para>
/// <para>
/// Give each system its own stream with <see cref="Fork(string)"/> rather than
/// sharing one generator. A fork depends only on this generator's seed and the
/// fork's name, not on how many numbers were drawn before, so adding a random
/// call in one system does not change the results of every other system.
/// </para>
/// <para>Not thread-safe: the simulation loop is single-threaded by design.</para>
/// </remarks>
public sealed class SeededRandom
{
    // 2^-53: turns the top 53 bits of a ulong into a double in [0, 1).
    private const double UnitDoubleScale = 1.0 / (1UL << 53);

    private ulong _s0;
    private ulong _s1;
    private ulong _s2;
    private ulong _s3;

    /// <summary>Creates a generator. The same seed always gives the same sequence.</summary>
    public SeededRandom(ulong seed)
    {
        Seed = seed;

        // SplitMix64 spreads one 64-bit seed over the 256-bit state. It never
        // yields an all-zero state, the one state xoshiro cannot leave.
        ulong splitMix = seed;
        _s0 = NextSplitMix(ref splitMix);
        _s1 = NextSplitMix(ref splitMix);
        _s2 = NextSplitMix(ref splitMix);
        _s3 = NextSplitMix(ref splitMix);
    }

    /// <summary>The seed this generator was created from.</summary>
    public ulong Seed { get; }

    /// <summary>
    /// Creates an independent generator for a named purpose, such as
    /// <c>"terrain"</c> or <c>"names"</c>. The result depends only on
    /// <see cref="Seed"/> and <paramref name="name"/>.
    /// </summary>
    public SeededRandom Fork(string name) => new(StableHash.Combine(Seed, StableHash.Of(name)));

    /// <summary>
    /// Creates an independent generator for a numbered purpose, such as one per
    /// entity id. The result depends only on <see cref="Seed"/> and
    /// <paramref name="streamId"/>.
    /// </summary>
    public SeededRandom Fork(ulong streamId) => new(StableHash.Combine(Seed, streamId));

    /// <summary>Returns 64 random bits.</summary>
    public ulong NextUInt64()
    {
        ulong result = ulong.RotateLeft(_s1 * 5, 7) * 9;
        ulong t = _s1 << 17;

        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = ulong.RotateLeft(_s3, 45);

        return result;
    }

    /// <summary>Returns an integer in [0, <paramref name="maxExclusive"/>), every value equally likely.</summary>
    public int NextInt(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);

        // Lemire's method: multiply instead of modulo, and reject the few
        // values that would make small results slightly more likely.
        uint bound = (uint)maxExclusive;
        ulong product = (ulong)NextUInt32() * bound;
        uint low = (uint)product;
        if (low < bound)
        {
            uint threshold = (0u - bound) % bound;
            while (low < threshold)
            {
                product = (ulong)NextUInt32() * bound;
                low = (uint)product;
            }
        }

        return (int)(product >> 32);
    }

    /// <summary>Returns an integer in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).</summary>
    public int NextInt(int minInclusive, int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(minInclusive, maxExclusive);

        long range = (long)maxExclusive - minInclusive;
        if (range <= int.MaxValue)
        {
            return minInclusive + NextInt((int)range);
        }

        // Ranges wider than int.MaxValue: rare, so simple rejection is fine.
        while (true)
        {
            long candidate = (long)(NextUInt64() >> 31) + minInclusive;
            if (candidate < maxExclusive)
            {
                return (int)candidate;
            }
        }
    }

    /// <summary>Returns a number in [0, 1).</summary>
    public double NextDouble() => (NextUInt64() >> 11) * UnitDoubleScale;

    /// <summary>Returns true with the given probability, from 0 (never) to 1 (always).</summary>
    public bool Chance(double probability)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(probability, 0.0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(probability, 1.0);

        return NextDouble() < probability;
    }

    private uint NextUInt32() => (uint)(NextUInt64() >> 32);

    private static ulong NextSplitMix(ref ulong state)
    {
        state += 0x9E3779B97F4A7C15;
        return StableHash.Mix(state);
    }
}
