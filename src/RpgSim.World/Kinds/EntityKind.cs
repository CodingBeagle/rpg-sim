using RpgSim.World.Regions;

namespace RpgSim.World.Kinds;

/// <summary>
/// A predefined kind of creature or people, such as humans, orcs or dragons.
/// Kinds are data, loaded from definition files; every individual in the
/// simulation belongs to one kind and gets its own personality rolled within
/// the kind's ranges.
/// </summary>
public sealed class EntityKind
{
    // Indexed by (int)Trait. An array, not a dictionary, so iteration order is fixed.
    private readonly TraitRange[] _traitRanges;

    public EntityKind(
        string id,
        string name,
        string pluralName,
        KindCategory category,
        YearRange lifespanYears,
        int adultAgeYears,
        int strength,
        IReadOnlyList<TraitRange> traitRanges,
        IReadOnlyList<Goal> goals,
        IReadOnlyList<Biome> habitats,
        NameParts? settlementNames = null,
        FigureNameParts? figureNames = null,
        IReadOnlyList<string>? actions = null,
        KindTravel? travel = null,
        KindSpawning? spawning = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(pluralName);
        ArgumentNullException.ThrowIfNull(traitRanges);
        ArgumentNullException.ThrowIfNull(goals);
        ArgumentNullException.ThrowIfNull(habitats);
        if (traitRanges.Count != Enum.GetValues<Trait>().Length)
        {
            throw new ArgumentException("There must be exactly one range per trait, in Trait order.", nameof(traitRanges));
        }

        Id = id;
        Name = name;
        PluralName = pluralName;
        Category = category;
        LifespanYears = lifespanYears;
        AdultAgeYears = adultAgeYears;
        Strength = strength;
        _traitRanges = [.. traitRanges];
        Goals = [.. goals];
        Habitats = [.. habitats];
        SettlementNames = settlementNames;
        FigureNames = figureNames;
        Actions = actions is null ? [] : [.. actions];
        Travel = travel ?? KindTravel.Default;
        if (Travel.RegionsPerMonth <= 0)
        {
            throw new ArgumentException("Members must cover at least one region a month.", nameof(travel));
        }

        if (Travel.RestMonths < 0)
        {
            throw new ArgumentException("The rest after a trip cannot be negative.", nameof(travel));
        }

        Spawning = spawning;
        if (spawning is { } spawn && (spawn.EveryYears <= 0 || spawn.Chance is < 0.0 or > 1.0))
        {
            throw new ArgumentException("Spawning needs a positive number of years and a chance from 0 to 1.", nameof(spawning));
        }
    }

    /// <summary>Stable identifier used in data and saves, such as <c>"dragon"</c>.</summary>
    public string Id { get; }

    /// <summary>Display name of one member, such as "Dragon".</summary>
    public string Name { get; }

    /// <summary>Display name of several members, such as "Dragons".</summary>
    public string PluralName { get; }

    public KindCategory Category { get; }

    /// <summary>The age at which members die of old age, rolled per individual.</summary>
    public YearRange LifespanYears { get; }

    /// <summary>The age at which a member counts as an adult and can act on its own.</summary>
    public int AdultAgeYears { get; }

    /// <summary>
    /// Fighting power of one adult member, on a scale where an adult human
    /// is 10. Combat compares sums of strength, so a dragon of 600 is a match
    /// for about sixty armed humans.
    /// </summary>
    public int Strength { get; }

    /// <summary>The goals members of this kind can have.</summary>
    public IReadOnlyList<Goal> Goals { get; }

    /// <summary>
    /// Biomes where this kind likes to live: where peoples found settlements
    /// and where monsters make lairs.
    /// </summary>
    public IReadOnlyList<Biome> Habitats { get; }

    /// <summary>Parts for naming this kind's settlements. Every people has them; monsters do not.</summary>
    public NameParts? SettlementNames { get; }

    /// <summary>Parts for naming individual members. Kinds loaded from files always have them.</summary>
    public FigureNameParts? FigureNames { get; }

    /// <summary>
    /// The ids of the actions members of this kind can choose between each
    /// month, such as <c>"rest"</c>. The simulation defines what each does.
    /// </summary>
    public IReadOnlyList<string> Actions { get; }

    /// <summary>How fast members travel, and whether they fly.</summary>
    public KindTravel Travel { get; }

    /// <summary>
    /// How grown members appear out of nowhere, for kinds that do not breed
    /// such as dragons; null for peoples, who are born.
    /// </summary>
    public KindSpawning? Spawning { get; }

    /// <summary>The values <paramref name="trait"/> can roll for members of this kind.</summary>
    public TraitRange RangeOf(Trait trait) => _traitRanges[(int)trait];

    public override string ToString() => Id;
}
