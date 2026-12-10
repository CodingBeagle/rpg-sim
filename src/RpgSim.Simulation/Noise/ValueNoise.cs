using RpgSim.Simulation.Randomness;

namespace RpgSim.Simulation.Noise;

/// <summary>
/// Smooth 2D noise for terrain and climate: a random value at every integer
/// point, blended smoothly in between. <see cref="Fractal"/> layers several
/// scales of it for natural-looking detail.
/// </summary>
/// <remarks>
/// Uses only addition, multiplication and comparison on doubles, which give
/// bit-identical results on every platform .NET supports. Avoid adding
/// <see cref="Math.Sin(double)"/> and similar functions here: they can differ
/// in the last bit between platforms and would break reproducibility.
/// </remarks>
public sealed class ValueNoise
{
    private const double UnitDoubleScale = 1.0 / (1UL << 53);

    private readonly ulong _seed;

    /// <summary>Creates a noise field. The same seed always gives the same field.</summary>
    public ValueNoise(ulong seed) => _seed = seed;

    /// <summary>
    /// The noise value at (<paramref name="x"/>, <paramref name="y"/>), in [0, 1).
    /// Features are about one unit across: scale the coordinates down for
    /// larger features.
    /// </summary>
    public double Sample(double x, double y) => Sample(_seed, x, y);

    /// <summary>
    /// Fractal (layered) noise at (<paramref name="x"/>, <paramref name="y"/>), in [0, 1).
    /// Each octave doubles the detail and halves the strength of the one
    /// before it, so large shapes dominate and small ones add roughness.
    /// </summary>
    /// <param name="x">Horizontal position; one unit is the size of the largest features.</param>
    /// <param name="y">Vertical position, in the same units.</param>
    /// <param name="octaves">How many layers to add, at least 1.</param>
    public double Fractal(double x, double y, int octaves)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(octaves);

        double total = 0.0;
        double amplitude = 1.0;
        double amplitudeSum = 0.0;
        double frequency = 1.0;

        for (int octave = 0; octave < octaves; octave++)
        {
            // Each octave gets its own field, so their grid points never line
            // up and form visible seams.
            ulong octaveSeed = StableHash.Combine(_seed, (ulong)octave);
            total += Sample(octaveSeed, x * frequency, y * frequency) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= 0.5;
            frequency *= 2.0;
        }

        return total / amplitudeSum;
    }

    private static double Sample(ulong seed, double x, double y)
    {
        double floorX = Math.Floor(x);
        double floorY = Math.Floor(y);
        long cellX = (long)floorX;
        long cellY = (long)floorY;

        double blendX = SmoothStep(x - floorX);
        double blendY = SmoothStep(y - floorY);

        double topLeft = LatticeValue(seed, cellX, cellY);
        double topRight = LatticeValue(seed, cellX + 1, cellY);
        double bottomLeft = LatticeValue(seed, cellX, cellY + 1);
        double bottomRight = LatticeValue(seed, cellX + 1, cellY + 1);

        double top = Lerp(topLeft, topRight, blendX);
        double bottom = Lerp(bottomLeft, bottomRight, blendX);
        return Lerp(top, bottom, blendY);
    }

    private static double LatticeValue(ulong seed, long x, long y) =>
        (StableHash.Combine(seed, (ulong)x, (ulong)y) >> 11) * UnitDoubleScale;

    // Quintic fade (6t^5 - 15t^4 + 10t^3): flat at both ends, so the blend has
    // no visible creases at grid lines.
    private static double SmoothStep(double t) => t * t * t * ((t * ((t * 6.0) - 15.0)) + 10.0);

    private static double Lerp(double from, double to, double t) => from + ((to - from) * t);
}
