using RpgSim.Simulation.Kinds;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.Kinds;

public sealed class KindLoaderTests
{
    private const string ValidKind = """
        {
          "id": "wolf",
          "name": "Wolf",
          "pluralName": "Wolves",
          "category": "monster",
          "lifespanYears": { "min": 8, "max": 14 },
          "adultAgeYears": 2,
          "strength": 6,
          "traits": {
            "aggression": { "min": 30, "max": 80 },
            "greed": { "min": 0, "max": 10 },
            "courage": { "min": 20, "max": 70 },
            "ambition": { "min": 0, "max": 20 },
            "sociability": { "min": 60, "max": 100 },
            "loyalty": { "min": 50, "max": 100 }
          },
          "goals": ["survive", "protectHome"],
          "habitats": ["forest", "taiga"],
          "actions": ["rest"],
          "travel": { "regionsPerMonth": 3, "flies": false, "restMonths": 6 },
          "spawning": { "everyYears": 10, "chance": 0.5 },
          "figureNames": { "starts": ["Gr"], "maleEnds": ["ar"], "femaleEnds": ["ey"] }
        }
        """;

    [Fact]
    public void Valid_definition_becomes_a_kind_with_every_field()
    {
        var kind = KindLoader.Parse(ValidKind, "wolf.json");

        Assert.Equal("wolf", kind.Id);
        Assert.Equal("Wolf", kind.Name);
        Assert.Equal("Wolves", kind.PluralName);
        Assert.Equal(KindCategory.Monster, kind.Category);
        Assert.Equal(new YearRange(8, 14), kind.LifespanYears);
        Assert.Equal(2, kind.AdultAgeYears);
        Assert.Equal(6, kind.Strength);
        Assert.Equal(new TraitRange(30, 80), kind.RangeOf(Trait.Aggression));
        Assert.Equal(new TraitRange(50, 100), kind.RangeOf(Trait.Loyalty));
        Assert.Equal([Goal.Survive, Goal.ProtectHome], kind.Goals);
        Assert.Equal([Biome.Forest, Biome.Taiga], kind.Habitats);
        Assert.Equal(new KindTravel(3, Flies: false, RestMonths: 6), kind.Travel);
        Assert.Equal(new KindSpawning(10, 0.5), kind.Spawning);
    }

    [Theory]
    [InlineData("\"id\": \"wolf\",", "", "id is missing")]
    [InlineData("\"id\": \"wolf\"", "\"id\": \"Big Wolf\"", "may only use lowercase letters")]
    [InlineData("\"category\": \"monster\"", "\"category\": \"beast\"", "wolf.json")]
    [InlineData("\"min\": 8, \"max\": 14", "\"min\": 14, \"max\": 8", "lifespanYears must have")]
    [InlineData("\"adultAgeYears\": 2", "\"adultAgeYears\": 8", "adultAgeYears (8) must be")]
    [InlineData("\"adultAgeYears\": 2", "\"adultAgeYears\": 5", "adultAgeYears (5) must be at most")]
    [InlineData("\"strength\": 6", "\"strength\": 0", "strength must be above 0")]
    [InlineData("\"regionsPerMonth\": 3", "\"regionsPerMonth\": 0", "travel.regionsPerMonth must be above 0")]
    [InlineData("\"restMonths\": 6", "\"restMonths\": -1", "travel.restMonths must be 0 or more")]
    [InlineData("\"spawning\": { \"everyYears\": 10, \"chance\": 0.5 },", "", "spawning (every monster needs it) is missing")]
    [InlineData("\"chance\": 0.5", "\"chance\": 1.5", "spawning.chance must be from 0 to 1")]
    [InlineData("\"greed\": { \"min\": 0, \"max\": 10 },", "", "traits is missing 'greed'")]
    [InlineData("\"min\": 60, \"max\": 100", "\"min\": 60, \"max\": 101", "traits.sociability must have")]
    [InlineData("[\"survive\", \"protectHome\"]", "[]", "goals must list at least one value")]
    [InlineData("[\"forest\", \"taiga\"]", "[\"forest\", \"forest\"]", "habitats lists the same value twice")]
    [InlineData("\"strength\": 6,", "\"strength\": 6, \"strenght\": 7,", "wolf.json")]
    [InlineData("\"maleEnds\": [\"ar\"]", "\"maleEnds\": []", "figureNames.maleEnds")]
    [InlineData("[\"rest\"]", "[\"rest\", \"fly\"]", "'fly', which is not an action")]
    public void Broken_definition_fails_with_a_message_naming_the_file_and_problem(
        string replace, string with, string expectedMessagePart)
    {
        Assert.Contains(replace, ValidKind, StringComparison.Ordinal);
        string broken = ValidKind.Replace(replace, with, StringComparison.Ordinal);

        var error = Assert.Throws<KindDefinitionException>(() => KindLoader.Parse(broken, "wolf.json"));

        Assert.StartsWith("wolf.json:", error.Message, StringComparison.Ordinal);
        Assert.Contains(expectedMessagePart, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_people_needs_settlement_names()
    {
        string people = ValidKind
            .Replace("\"monster\"", "\"people\"", StringComparison.Ordinal)
            .Replace("\"spawning\": { \"everyYears\": 10, \"chance\": 0.5 },", string.Empty, StringComparison.Ordinal);

        var error = Assert.Throws<KindDefinitionException>(() => KindLoader.Parse(people, "wolf.json"));
        Assert.Contains("settlementNames", error.Message, StringComparison.Ordinal);

        string named = people.Replace(
            "\"habitats\"", "\"settlementNames\": { \"starts\": [\"Den\"], \"ends\": [\"hold\"] },\n  \"habitats\"",
            StringComparison.Ordinal);
        Assert.Equal(["Den"], KindLoader.Parse(named, "wolf.json").SettlementNames!.Starts);
    }

    [Fact]
    public void A_people_cannot_have_spawning_rules()
    {
        string people = ValidKind.Replace("\"monster\"", "\"people\"", StringComparison.Ordinal)
            .Replace("\"habitats\"", "\"settlementNames\": { \"starts\": [\"Den\"], \"ends\": [\"hold\"] },\n  \"habitats\"", StringComparison.Ordinal);

        var error = Assert.Throws<KindDefinitionException>(() => KindLoader.Parse(people, "wolf.json"));
        Assert.Contains("spawning is only for monsters", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_json_fails_with_the_file_name()
    {
        var error = Assert.Throws<KindDefinitionException>(() => KindLoader.Parse("{ \"id\": ", "bad.json"));

        Assert.StartsWith("bad.json:", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_folder_fails_clearly()
    {
        string folder = Path.Combine(Path.GetTempPath(), "rpgsim-no-such-folder-" + Guid.NewGuid());

        var error = Assert.Throws<KindDefinitionException>(() => KindLoader.LoadFolder(folder));

        Assert.Contains("does not exist", error.Message, StringComparison.Ordinal);
    }
}
