using RpgSim.Simulation.Randomness;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.History;

/// <summary>Makes names from a people's <see cref="NameParts"/>, avoiding names already in use.</summary>
public static class NameGenerator
{
    private const int Attempts = 20;

    /// <summary>
    /// A name not in <paramref name="taken"/>. After a few clashes it adds a
    /// number ("Ashford 2") rather than loop forever.
    /// </summary>
    public static string Generate(NameParts parts, SeededRandom random, IReadOnlySet<string> taken)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(taken);

        string name = string.Empty;
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            name = Compose(parts, random);
            if (!taken.Contains(name))
            {
                return name;
            }
        }

        for (int number = 2; ; number++)
        {
            string numbered = $"{name} {number}";
            if (!taken.Contains(numbered))
            {
                return numbered;
            }
        }
    }

    private static string Compose(NameParts parts, SeededRandom random)
    {
        string start = parts.Starts[random.NextInt(parts.Starts.Count)];
        string end = parts.Ends[random.NextInt(parts.Ends.Count)];

        // Ends starting with '-' are joined as written ("Gor-Tash");
        // others are joined in lower case ("Ash" + "Ford" -> "Ashford").
        return end.StartsWith('-') ? start + end : start + end.ToLowerInvariant();
    }
}
