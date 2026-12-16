using System.Globalization;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Local;

/// <summary>
/// The lines of the hover boxes on the overworld, the sub-region map and the
/// local map: what a cell or tile holds, in plain words.
/// </summary>
/// <remarks>
/// Geography is always shown. Sites (towns, ruins and lairs) are shown only
/// when <c>showSites</c> is set, which the debug view does; later the normal
/// view will show what the character knows.
/// </remarks>
public static class MapHoverText
{
    // A sub-region box lists biomes and terrain making up at least this share of it.
    private const double SmallestShareShown = 0.05;

    /// <summary>The hover box of an overworld region.</summary>
    public static IReadOnlyList<string> ForRegion(WorldState world, RegionPosition position, bool showSites)
    {
        ArgumentNullException.ThrowIfNull(world);

        var region = world.Map[position.X, position.Y];
        var lines = new List<string>
        {
            Invariant($"Region {position}"),
            BiomeName(region.Biome),
            Climate(region.TemperatureCelsius, region.ElevationMeters),
        };

        if (showSites && world.SiteAt(position) is { } site)
        {
            lines.Add(SiteLine(world, site));
        }

        return lines;
    }

    /// <summary>The hover box of a sub-region on a region's sub-region map.</summary>
    public static IReadOnlyList<string> ForSubRegion(SubRegionSurvey survey)
    {
        ArgumentNullException.ThrowIfNull(survey);

        return
        [
            Invariant($"Sub-region {survey.Position} in region {survey.Position.Region}"),
            string.Join(", ", survey.BiomeShares
                .Where(share => share.Value >= SmallestShareShown)
                .Select(share => Invariant($"{BiomeName(share.Key)} {Percent(share.Value)}"))),
            string.Join(", ", survey.TerrainShares
                .Where(share => share.Value >= SmallestShareShown)
                .Select(share => Invariant($"{TerrainName(share.Key)} {Percent(share.Value)}"))),
            Climate(survey.AverageTemperatureCelsius, survey.AverageElevationMeters),
        ];
    }

    /// <summary>The hover box of one tile on a local map.</summary>
    public static IReadOnlyList<string> ForTile(
        TilePosition tile, Terrain terrain, Biome biome, double temperatureCelsius, double elevationMeters) =>
    [
        Invariant($"Tile {tile} in sub-region {tile.SubRegion}"),
        Capitalize(TerrainName(terrain)),
        BiomeName(biome),
        Climate(temperatureCelsius, elevationMeters),
    ];

    /// <summary>A biome's name, such as "Grassland".</summary>
    public static string BiomeName(Biome biome) => biome.ToString();

    /// <summary>A terrain's name in lower case, such as "tall grass".</summary>
    public static string TerrainName(Terrain terrain) => terrain switch
    {
        Terrain.TallGrass => "tall grass",
        Terrain.ShallowWater => "shallow water",
        Terrain.DeepWater => "deep water",
        _ => terrain.ToString().ToLowerInvariant(),
    };

    private static string SiteLine(WorldState world, Site site) => site switch
    {
        Settlement { IsAbandoned: true } town => $"Ruins of {town.Name} ({town.People.Name.ToLowerInvariant()})",
        Settlement town => Invariant($"{town.Name}, a {town.People.Name.ToLowerInvariant()} town of {town.Population}"),
        Lair { IsLeft: true } lair => $"{lair.Name}, an abandoned lair",
        Lair lair => $"{lair.Name}, lair of {world.FigureById(lair.Owner).Name}",
        _ => site.Name,
    };

    // Rounded, because a yearly average to the tenth of a degree would claim
    // more than the world model knows.
    private static string Climate(double temperatureCelsius, double elevationMeters) =>
        elevationMeters < 0.0
            ? Invariant($"About {Math.Round(temperatureCelsius):0} °C, {Math.Round(-elevationMeters):0} m deep")
            : Invariant($"About {Math.Round(temperatureCelsius):0} °C, {Math.Round(elevationMeters):0} m high");

    private static string Percent(double share) => Invariant($"{Math.Round(share * 100):0}%");

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
