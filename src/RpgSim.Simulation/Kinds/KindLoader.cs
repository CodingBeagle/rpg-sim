using System.Text.Json;
using System.Text.Json.Serialization;
using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.History;
using RpgSim.World.History;
using RpgSim.World.Kinds;

namespace RpgSim.Simulation.Kinds;

/// <summary>
/// Reads <see cref="EntityKind"/> definitions from JSON files, one kind per
/// file, and checks every rule so that a broken file fails loudly at start-up
/// with a message that names the file and the problem. The file format is
/// described in <c>Data/Kinds/README.md</c>.
/// </summary>
public static class KindLoader
{
    /// <summary>Where the kind files bundled with the game are, relative to the application folder.</summary>
    public const string BundledKindsFolder = "Data/Kinds";

    private const int TraitMin = 0;
    private const int TraitMax = 100;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },

        // Source-generated metadata instead of reflection, so loading also
        // works in trimmed or ahead-of-time compiled builds.
        TypeInfoResolver = KindFileJsonContext.Default,
    };

    /// <summary>Loads the kinds bundled with the game, from <see cref="BundledKindsFolder"/>.</summary>
    /// <exception cref="KindDefinitionException">A file is malformed or breaks a rule.</exception>
    public static KindCatalog LoadBundled() =>
        LoadFolder(Path.Combine(AppContext.BaseDirectory, BundledKindsFolder));

    /// <summary>Loads every <c>*.json</c> file in <paramref name="folder"/> as a kind.</summary>
    /// <exception cref="KindDefinitionException">A file is malformed or breaks a rule.</exception>
    public static KindCatalog LoadFolder(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (!Directory.Exists(folder))
        {
            throw new KindDefinitionException($"The kind folder '{folder}' does not exist.");
        }

        var kinds = Directory.EnumerateFiles(folder, "*.json")
            .Select(path => Parse(File.ReadAllText(path), Path.GetFileName(path)));
        return new KindCatalog(kinds);
    }

    /// <summary>Parses one kind from JSON text.</summary>
    /// <param name="json">The definition.</param>
    /// <param name="sourceName">Where the text came from, such as a file name, for error messages.</param>
    /// <exception cref="KindDefinitionException">The text is malformed or breaks a rule.</exception>
    public static EntityKind Parse(string json, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(sourceName);

        KindFile file;
        try
        {
            file = JsonSerializer.Deserialize<KindFile>(json, _jsonOptions)
                ?? throw new KindDefinitionException($"{sourceName}: the file is empty.");
        }
        catch (JsonException exception)
        {
            throw new KindDefinitionException($"{sourceName}: {exception.Message}", exception);
        }

        return new Validator(sourceName).ToKind(file);
    }

    /// <summary>Checks a parsed file field by field and turns it into an <see cref="EntityKind"/>.</summary>
    private sealed class Validator(string sourceName)
    {
        public EntityKind ToKind(KindFile file)
        {
            string id = Required(file.Id, "id");
            if (id.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')))
            {
                Fail($"id '{id}' may only use lowercase letters, digits and '-'.");
            }

            var lifespan = Required(file.LifespanYears, "lifespanYears");
            if (lifespan.Min <= 0 || lifespan.Min > lifespan.Max)
            {
                Fail($"lifespanYears must have 0 < min <= max, but is {lifespan.Min} to {lifespan.Max}.");
            }

            int adultAge = Required(file.AdultAgeYears, "adultAgeYears");
            if (adultAge < 0 || adultAge >= lifespan.Min)
            {
                Fail($"adultAgeYears ({adultAge}) must be at least 0 and below the shortest lifespan ({lifespan.Min}).");
            }

            // Figures rise from their people between adult age and this age,
            // so a later adult age would leave no age to rise at.
            if (adultAge * GameDate.MonthsPerYear > FigureCreation.OldestEmergingAgeMonths(lifespan.Min))
            {
                Fail($"adultAgeYears ({adultAge}) must be at most {FigureCreation.OldestEmergingAgeMonths(lifespan.Min) / GameDate.MonthsPerYear}, the oldest a figure can be when it rises from its people ({(int)(FigureCreation.OldestEmergingShareOfLifespan * 100)}% of the shortest lifespan, {lifespan.Min}).");
            }

            var category = Required(file.Category, "category");
            NameParts? settlementNames = null;
            if (category == KindCategory.People)
            {
                var names = Required(file.SettlementNames, "settlementNames (every people needs them)");
                settlementNames = new NameParts(
                    NonEmptyDistinct(names.Starts, "settlementNames.starts"),
                    NonEmptyDistinct(names.Ends, "settlementNames.ends"));
            }

            var figureNamesFile = Required(file.FigureNames, "figureNames");
            var figureNames = new FigureNameParts(
                NonEmptyDistinct(figureNamesFile.Starts, "figureNames.starts"),
                NonEmptyDistinct(figureNamesFile.MaleEnds, "figureNames.maleEnds"),
                NonEmptyDistinct(figureNamesFile.FemaleEnds, "figureNames.femaleEnds"));

            var actions = NonEmptyDistinct(file.Actions, "actions");
            foreach (string action in actions.Where(a => ActionCatalog.Find(a) is null))
            {
                Fail($"actions lists '{action}', which is not an action. Known actions: {string.Join(", ", ActionCatalog.All.Select(a => a.Id))}.");
            }

            var travelFile = Required(file.Travel, "travel");
            int regionsPerMonth = Required(travelFile.RegionsPerMonth, "travel.regionsPerMonth");
            if (regionsPerMonth <= 0)
            {
                Fail($"travel.regionsPerMonth must be above 0, but is {regionsPerMonth}.");
            }

            int restMonths = Required(travelFile.RestMonths, "travel.restMonths");
            if (restMonths < 0)
            {
                Fail($"travel.restMonths must be 0 or more, but is {restMonths}.");
            }

            var travel = new KindTravel(regionsPerMonth, Required(travelFile.Flies, "travel.flies"), restMonths);

            // Peoples are born; monsters do not breed, so they need a rule for appearing.
            KindSpawning? spawning = null;
            if (category == KindCategory.People && file.Spawning is not null)
            {
                Fail("spawning is only for monsters; peoples are born.");
            }

            if (category == KindCategory.Monster)
            {
                var spawningFile = Required(file.Spawning, "spawning (every monster needs it)");
                int everyYears = Required(spawningFile.EveryYears, "spawning.everyYears");
                double chance = Required(spawningFile.Chance, "spawning.chance");
                if (everyYears <= 0)
                {
                    Fail($"spawning.everyYears must be above 0, but is {everyYears}.");
                }

                if (chance is < 0.0 or > 1.0)
                {
                    Fail($"spawning.chance must be from 0 to 1, but is {chance}.");
                }

                spawning = new KindSpawning(everyYears, chance);
            }

            int strength = Required(file.Strength, "strength");
            if (strength <= 0)
            {
                Fail($"strength must be above 0, but is {strength}.");
            }

            return new EntityKind(
                id,
                Required(file.Name, "name"),
                Required(file.PluralName, "pluralName"),
                category,
                new YearRange(lifespan.Min, lifespan.Max),
                adultAge,
                strength,
                TraitRanges(Required(file.Traits, "traits")),
                NonEmptyDistinct(file.Goals, "goals"),
                NonEmptyDistinct(file.Habitats, "habitats"),
                settlementNames,
                figureNames,
                actions,
                travel,
                spawning);
        }

        private TraitRange[] TraitRanges(Dictionary<Trait, RangeFile> traits)
        {
            var ranges = new TraitRange[Enum.GetValues<Trait>().Length];
            foreach (var trait in Enum.GetValues<Trait>())
            {
                string name = JsonNamingPolicy.CamelCase.ConvertName(trait.ToString());
                if (!traits.TryGetValue(trait, out var range))
                {
                    Fail($"traits is missing '{name}'. Every trait needs a range.");
                }

                if (range.Min < TraitMin || range.Max > TraitMax || range.Min > range.Max)
                {
                    Fail($"traits.{name} must have {TraitMin} <= min <= max <= {TraitMax}, but is {range.Min} to {range.Max}.");
                }

                ranges[(int)trait] = new TraitRange(range.Min, range.Max);
            }

            return ranges;
        }

        private T[] NonEmptyDistinct<T>(T[]? values, string field)
        {
            if (values is null || values.Length == 0)
            {
                Fail($"{field} must list at least one value.");
            }

            if (values.Distinct().Count() != values.Length)
            {
                Fail($"{field} lists the same value twice.");
            }

            return values;
        }

        private string Required(string? value, string field) =>
            string.IsNullOrWhiteSpace(value) ? Fail<string>($"{field} is missing.") : value;

        private T Required<T>(T? value, string field)
            where T : struct =>
            value ?? Fail<T>($"{field} is missing.");

        private T Required<T>(T? value, string field)
            where T : class =>
            value ?? Fail<T>($"{field} is missing.");

        [System.Diagnostics.CodeAnalysis.DoesNotReturn]
        private void Fail(string problem) => throw new KindDefinitionException($"{sourceName}: {problem}");

        [System.Diagnostics.CodeAnalysis.DoesNotReturn]
        private T Fail<T>(string problem) => throw new KindDefinitionException($"{sourceName}: {problem}");
    }
}
