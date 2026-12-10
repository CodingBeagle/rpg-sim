using RpgSim.Simulation.Noise;

namespace RpgSim.Simulation.Tests.Noise;

public sealed class ValueNoiseTests
{
    [Fact]
    public void Same_seed_gives_the_same_field()
    {
        var first = new ValueNoise(11);
        var second = new ValueNoise(11);

        for (int i = 0; i < 100; i++)
        {
            double x = i * 0.37;
            double y = i * -0.61;
            Assert.Equal(first.Sample(x, y), second.Sample(x, y));
            Assert.Equal(first.Fractal(x, y, 5), second.Fractal(x, y, 5));
        }
    }

    [Fact]
    public void Different_seeds_give_different_fields()
    {
        Assert.NotEqual(new ValueNoise(1).Sample(0.5, 0.5), new ValueNoise(2).Sample(0.5, 0.5));
    }

    [Fact]
    public void Field_never_changes_between_versions()
    {
        // Terrain is built from these values. Only change them on purpose:
        // every existing seed would produce a different world.
        var noise = new ValueNoise(2026);

        Assert.Equal(0.4880247927227669, noise.Sample(1.25, 3.5));
        Assert.Equal(0.5795270933960671, noise.Fractal(1.25, 3.5, 4));
    }

    [Fact]
    public void Values_are_between_zero_and_one()
    {
        var noise = new ValueNoise(3);

        for (int i = 0; i < 2000; i++)
        {
            double x = (i % 50) * 0.173 - 4.0;
            double y = (i / 50) * 0.219 - 4.0;
            Assert.InRange(noise.Sample(x, y), 0.0, 1.0);
            Assert.InRange(noise.Fractal(x, y, 6), 0.0, 1.0);
        }
    }

    [Fact]
    public void Field_is_smooth_between_nearby_points()
    {
        var noise = new ValueNoise(4);
        const double Step = 0.001;

        for (int i = 0; i < 1000; i++)
        {
            double x = i * 0.0137;
            double y = i * 0.0291;
            double difference = Math.Abs(noise.Sample(x, y) - noise.Sample(x + Step, y + Step));

            // The steepest possible slope is under 2 per unit per axis, so a
            // tiny step can only change the value a tiny amount.
            Assert.True(difference < 0.01, $"Jump of {difference} at ({x}, {y})");
        }
    }

    [Fact]
    public void Field_varies_across_space()
    {
        var noise = new ValueNoise(6);
        var values = new HashSet<double>();

        for (int i = 0; i < 100; i++)
        {
            values.Add(Math.Round(noise.Sample(i * 1.5, i * 0.5), 2));
        }

        Assert.True(values.Count > 30, $"Only {values.Count} distinct values");
    }

    [Fact]
    public void Fractal_needs_at_least_one_octave()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ValueNoise(1).Fractal(0, 0, 0));
    }
}
