using RpgSim.Simulation.Randomness;

namespace RpgSim.Simulation.Tests.Randomness;

public sealed class SeededRandomTests
{
    [Fact]
    public void Same_seed_gives_the_same_sequence()
    {
        var first = new SeededRandom(42);
        var second = new SeededRandom(42);

        for (int i = 0; i < 1000; i++)
        {
            Assert.Equal(first.NextUInt64(), second.NextUInt64());
        }
    }

    [Fact]
    public void Different_seeds_give_different_sequences()
    {
        var first = new SeededRandom(1);
        var second = new SeededRandom(2);

        Assert.NotEqual(first.NextUInt64(), second.NextUInt64());
    }

    [Fact]
    public void Sequence_never_changes_between_versions()
    {
        // Every saved world depends on these exact numbers. If this test
        // fails, the generator changed and old seeds no longer reproduce
        // their worlds: only change the expected values on purpose.
        var random = new SeededRandom(12345);

        ulong[] expected = [13720838825685603483, 2398916695208396998, 17770384849984869256];
        ulong[] actual = [random.NextUInt64(), random.NextUInt64(), random.NextUInt64()];

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1000)]
    [InlineData(int.MaxValue)]
    public void NextInt_stays_below_the_bound(int maxExclusive)
    {
        var random = new SeededRandom(7);

        for (int i = 0; i < 10_000; i++)
        {
            int value = random.NextInt(maxExclusive);
            Assert.InRange(value, 0, maxExclusive - 1);
        }
    }

    [Fact]
    public void NextInt_hits_every_value_about_equally_often()
    {
        var random = new SeededRandom(99);
        int[] counts = new int[6];
        const int Rolls = 60_000;

        for (int i = 0; i < Rolls; i++)
        {
            counts[random.NextInt(6)]++;
        }

        // Expected 10,000 each; 5% tolerance is far outside normal variation.
        Assert.All(counts, count => Assert.InRange(count, 9_500, 10_500));
    }

    [Theory]
    [InlineData(-5, 5)]
    [InlineData(10, 11)]
    [InlineData(int.MinValue, int.MaxValue)]
    public void NextInt_with_a_range_stays_inside_it(int minInclusive, int maxExclusive)
    {
        var random = new SeededRandom(3);

        for (int i = 0; i < 10_000; i++)
        {
            int value = random.NextInt(minInclusive, maxExclusive);
            Assert.InRange(value, minInclusive, maxExclusive - 1);
        }
    }

    [Fact]
    public void NextInt_rejects_an_empty_range()
    {
        var random = new SeededRandom(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(5, 5));
    }

    [Fact]
    public void NextDouble_is_between_zero_and_one()
    {
        var random = new SeededRandom(5);

        for (int i = 0; i < 10_000; i++)
        {
            double value = random.NextDouble();
            Assert.True(value is >= 0.0 and < 1.0, $"{value} is outside [0, 1)");
        }
    }

    [Fact]
    public void Chance_of_zero_never_happens_and_one_always_does()
    {
        var random = new SeededRandom(5);

        for (int i = 0; i < 1000; i++)
        {
            Assert.False(random.Chance(0.0));
            Assert.True(random.Chance(1.0));
        }
    }

    [Fact]
    public void Fork_does_not_depend_on_numbers_drawn_before()
    {
        var fresh = new SeededRandom(8);
        var used = new SeededRandom(8);
        for (int i = 0; i < 50; i++)
        {
            used.NextUInt64();
        }

        Assert.Equal(fresh.Fork("terrain").NextUInt64(), used.Fork("terrain").NextUInt64());
        Assert.Equal(fresh.Fork(17).NextUInt64(), used.Fork(17).NextUInt64());
    }

    [Fact]
    public void Forks_with_different_names_are_independent()
    {
        var random = new SeededRandom(8);

        Assert.NotEqual(random.Fork("terrain").NextUInt64(), random.Fork("climate").NextUInt64());
        Assert.NotEqual(random.Fork(1).NextUInt64(), random.Fork(2).NextUInt64());
        Assert.NotEqual(random.NextUInt64(), random.Fork("terrain").NextUInt64());
    }
}
