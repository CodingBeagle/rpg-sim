using RpgSim.World.Kinds;

namespace RpgSim.World.Figures;

/// <summary>
/// A figure's six trait values, each from 0 to 100, rolled at birth within
/// the ranges of its kind. Personality never changes over a figure's life.
/// </summary>
public sealed class Personality
{
    // Indexed by (int)Trait.
    private readonly int[] _values;

    /// <param name="values">One value per trait, in <see cref="Trait"/> order.</param>
    public Personality(IReadOnlyList<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count != Enum.GetValues<Trait>().Length)
        {
            throw new ArgumentException("There must be exactly one value per trait, in Trait order.", nameof(values));
        }

        if (values.Any(value => value is < 0 or > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(values), "Trait values must be between 0 and 100.");
        }

        _values = [.. values];
    }

    /// <summary>The value of <paramref name="trait"/>, from 0 to 100.</summary>
    public int this[Trait trait] => _values[(int)trait];

    public override string ToString() =>
        string.Join(", ", Enum.GetValues<Trait>().Select(trait => $"{trait} {this[trait]}"));
}
