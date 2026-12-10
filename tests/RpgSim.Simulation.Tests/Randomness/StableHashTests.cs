using RpgSim.Simulation.Randomness;

namespace RpgSim.Simulation.Tests.Randomness;

public sealed class StableHashTests
{
    [Fact]
    public void String_hash_never_changes_between_runs_or_versions()
    {
        // Unlike string.GetHashCode, this must be the same in every process.
        // Only change the expected value on purpose: it reshuffles every fork.
        Assert.Equal(3426308773526956421UL, StableHash.Of("terrain"));
    }

    [Fact]
    public void Different_strings_hash_differently()
    {
        Assert.NotEqual(StableHash.Of("terrain"), StableHash.Of("climate"));
        Assert.NotEqual(StableHash.Of("ab"), StableHash.Of("ba"));
    }

    [Fact]
    public void Combine_depends_on_order()
    {
        Assert.NotEqual(StableHash.Combine(1, 2), StableHash.Combine(2, 1));
        Assert.NotEqual(StableHash.Combine(1, 2, 3), StableHash.Combine(3, 2, 1));
    }

    [Fact]
    public void Combine_spreads_neighbouring_inputs_apart()
    {
        // Neighbouring grid cells must not get similar hashes, or noise and
        // per-entity forks would show patterns.
        ulong a = StableHash.Combine(0, 0);
        ulong b = StableHash.Combine(0, 1);

        int differingBits = (int)ulong.PopCount(a ^ b);
        Assert.InRange(differingBits, 16, 48);
    }
}
