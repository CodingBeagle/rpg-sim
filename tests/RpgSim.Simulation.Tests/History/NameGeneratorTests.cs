using RpgSim.Simulation.History;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Tests.History;

public sealed class NameGeneratorTests
{
    [Fact]
    public void Plain_ends_join_in_lower_case_and_dashed_ends_as_written()
    {
        var random = new SeededRandom(1);

        Assert.Equal("Ashford", NameGenerator.Generate(new NameParts(["Ash"], ["Ford"]), random, new HashSet<string>()));
        Assert.Equal("Gor-Tash", NameGenerator.Generate(new NameParts(["Gor"], ["-Tash"]), random, new HashSet<string>()));
    }

    [Fact]
    public void Taken_names_are_avoided_by_numbering()
    {
        var parts = new NameParts(["Ash"], ["ford"]);
        var taken = new HashSet<string> { "Ashford", "Ashford 2" };

        Assert.Equal("Ashford 3", NameGenerator.Generate(parts, new SeededRandom(1), taken));
    }
}
