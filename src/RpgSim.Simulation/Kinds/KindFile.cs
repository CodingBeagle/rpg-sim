using System.Text.Json.Serialization;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Kinds;

// The shape of a kind definition file, as read by KindLoader. Everything is
// nullable so a missing field gets the loader's own clear message instead of
// a serializer error. Not part of the public API.

internal sealed class KindFile
{
    public string? Id { get; set; }

    public string? Name { get; set; }

    public string? PluralName { get; set; }

    public KindCategory? Category { get; set; }

    public RangeFile? LifespanYears { get; set; }

    public int? AdultAgeYears { get; set; }

    public int? Strength { get; set; }

    public Dictionary<Trait, RangeFile>? Traits { get; set; }

    public Goal[]? Goals { get; set; }

    public Biome[]? Habitats { get; set; }

    public NamePartsFile? SettlementNames { get; set; }

    public FigureNamesFile? FigureNames { get; set; }

    public string[]? Actions { get; set; }

    public TravelFile? Travel { get; set; }

    public SpawningFile? Spawning { get; set; }
}

internal sealed record RangeFile(int Min, int Max);

internal sealed record NamePartsFile(string[]? Starts, string[]? Ends);

internal sealed record TravelFile(int? RegionsPerMonth, bool? Flies, int? RestMonths);

internal sealed record SpawningFile(int? EveryYears, double? Chance);

internal sealed record FigureNamesFile(string[]? Starts, string[]? MaleEnds, string[]? FemaleEnds);

[JsonSerializable(typeof(KindFile))]
internal sealed partial class KindFileJsonContext : JsonSerializerContext;
