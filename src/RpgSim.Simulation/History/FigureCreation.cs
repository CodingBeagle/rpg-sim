using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.History;

/// <summary>
/// Creates figures: adults who rise out of a settlement's population, and
/// children born to two figures. Rolls their sex, name, lifespan and
/// personality, adds them to the world and logs the event.
/// </summary>
public static class FigureCreation
{
    /// <summary>
    /// Figures who rise from the population are at least adults and at most
    /// this share of their kind's shortest lifespan (16 to 33 for humans).
    /// </summary>
    public const double OldestEmergingShareOfLifespan = 0.6;

    /// <summary>A child's traits are its parents' average, moved by up to this much either way.</summary>
    public const int InheritedTraitVariation = 15;

    /// <summary>An ordinary adult of <paramref name="settlement"/> rises to prominence. Returns the figure and its event.</summary>
    public static (Figure Figure, FigureEmerged Event) Emerge(
        WorldState world, Settlement settlement, IReadOnlyList<EventId> causes, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(causes);
        ArgumentNullException.ThrowIfNull(dice);

        var kind = settlement.People;
        int oldestMonths = OldestEmergingAgeMonths(kind.LifespanYears.Min);
        int ageMonths = dice.NextInt(kind.AdultAgeYears * GameDate.MonthsPerYear, oldestMonths + 1);
        var born = GameDate.FromMonths(world.Date.MonthsSinceStart - ageMonths);

        var figure = Create(world, settlement, born, RollPersonality(kind, dice), dice);
        var emerged = world.Events.Add(new FigureEmerged(world.Events.NextId, world.Date, causes, figure.Id, settlement.Id));
        return (figure, emerged);
    }

    /// <summary>
    /// The oldest, in months, a figure can be when it rises from a people
    /// whose shortest lifespan is <paramref name="shortestLifespanYears"/>.
    /// A kind's adult age must not be above it (the kind loader checks).
    /// </summary>
    public static int OldestEmergingAgeMonths(int shortestLifespanYears) =>
        (int)(shortestLifespanYears * OldestEmergingShareOfLifespan * GameDate.MonthsPerYear);

    /// <summary>A child is born to <paramref name="mother"/> and <paramref name="father"/> in their settlement.</summary>
    public static Figure Birth(WorldState world, Settlement settlement, Figure mother, Figure father, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(mother);
        ArgumentNullException.ThrowIfNull(father);
        ArgumentNullException.ThrowIfNull(dice);

        var child = Create(world, settlement, world.Date, InheritPersonality(settlement.People, mother, father, dice), dice);
        Figure.Link(child, RelationshipType.Parent, mother, RelationshipType.Child);
        Figure.Link(child, RelationshipType.Parent, father, RelationshipType.Child);
        world.Events.Add(new FigureBorn(world.Events.NextId, world.Date, [], child.Id, mother.Id, father.Id, settlement.Id));
        return child;
    }

    /// <summary>Each trait rolled evenly within the kind's range.</summary>
    public static Personality RollPersonality(EntityKind kind, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(dice);
        return new Personality([.. Enum.GetValues<Trait>().Select(trait => dice.NextInt(kind.RangeOf(trait).Min, kind.RangeOf(trait).Max + 1))]);
    }

    /// <summary>Each trait is the parents' average plus some variation, kept within the kind's range.</summary>
    public static Personality InheritPersonality(EntityKind kind, Figure mother, Figure father, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(mother);
        ArgumentNullException.ThrowIfNull(father);
        ArgumentNullException.ThrowIfNull(dice);

        return new Personality([.. Enum.GetValues<Trait>().Select(trait =>
        {
            int average = (mother.Personality[trait] + father.Personality[trait]) / 2;
            int value = average + dice.NextInt(-InheritedTraitVariation, InheritedTraitVariation + 1);
            return Math.Clamp(value, kind.RangeOf(trait).Min, kind.RangeOf(trait).Max);
        })]);
    }

    private static Figure Create(WorldState world, Settlement settlement, GameDate born, Personality personality, SeededRandom dice)
    {
        var kind = settlement.People;
        var names = kind.FigureNames
            ?? throw new ArgumentException($"{kind.Name} has no figure names.", nameof(settlement));

        var sex = dice.Chance(0.5) ? Sex.Male : Sex.Female;
        var taken = world.Figures
            .Where(f => f.Birthplace == settlement.Id)
            .Select(f => f.GivenName)
            .ToHashSet(StringComparer.Ordinal);
        string givenName = NameGenerator.Generate(names.For(sex), dice, taken);
        int lifespanMonths = dice.NextInt(
            kind.LifespanYears.Min * GameDate.MonthsPerYear, (kind.LifespanYears.Max + 1) * GameDate.MonthsPerYear);

        var figure = new Figure(world.NextFigureId, givenName, settlement.Id, settlement.Name, kind, born, lifespanMonths, personality, sex)
        {
            Home = settlement.Id,
            Position = settlement.Position,
        };
        world.AddFigure(figure);
        Beliefs.PinHome(world, figure, settlement);
        settlement.AddResident(figure.Id);
        return figure;
    }
}
