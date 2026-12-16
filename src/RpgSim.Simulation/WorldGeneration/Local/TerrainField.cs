using RpgSim.Simulation.Noise;
using RpgSim.Simulation.Randomness;
using RpgSim.World;
using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.WorldGeneration.Local;

/// <summary>
/// The ground of every tile in the world, worked out on demand from the
/// region map and the seed. Nothing is stored: the same tile always gives the
/// same answer, which is what makes neighbouring local maps join seamlessly.
/// </summary>
/// <remarks>
/// <para>
/// A region's elevation, temperature and rainfall are taken to hold at its
/// centre and are blended smoothly towards its neighbours' between centres.
/// Noise sampled in world tile coordinates adds detail on top. Each tile's
/// biome is then classified with the same rules as a region's, so the middle of
/// a region matches the region, while its borders can blend into the biomes
/// next to it.
/// </para>
/// <para>
/// Land and sea follow the regions, not the blended height: each region counts
/// as +1 (land) or −1 (sea), blended the same way, and a coastline noise moves
/// the shore. So the coast runs between land and sea regions, and a land
/// region is never flooded just because it lies low.
/// </para>
/// <para>
/// The terrain of a tile is picked from its biome with a vegetation noise
/// (patches of trees, rock or snow) and a per-tile scatter roll (single bushes
/// and trees). Local maps are flat for now; elevation only decides biomes
/// such as mountains and the snow line.
/// </para>
/// </remarks>
public sealed class TerrainField
{
    // Detail noise: features about one local map across, about ±250 m high,
    // enough to give coastlines and mountain edges a natural, irregular shape.
    private const double ElevationDetailSizeInTiles = 64.0;
    private const double ElevationDetailMeters = 500.0;
    private const int ElevationDetailOctaves = 4;

    // Vegetation patches are a few tiles to a few dozen tiles across.
    private const double VegetationSizeInTiles = 12.0;
    private const int VegetationOctaves = 3;

    // The coastline noise: how far it can push the shore (in units of the
    // land/sea blend, where land regions are +1 and sea regions −1) and the
    // size of its features.
    private const double CoastNoiseStrength = 0.9;
    private const double CoastNoiseSizeInTiles = 48.0;
    private const int CoastNoiseOctaves = 4;

    // Water this close to the shore (in land/sea blend units) is shallow
    // enough to wade through; land this close is beach, unless frozen.
    private const double ShallowWaterBand = 0.25;
    private const double BeachBand = 0.08;

    // Land tiles are at least this high, so they are never classified as sea.
    private const double LowestLandMeters = 1.0;

    private readonly RegionMap _regions;
    private readonly WorldGenSettings _settings;
    private readonly ValueNoise _elevationDetail;
    private readonly ValueNoise _vegetation;
    private readonly ValueNoise _coast;
    private readonly ulong _scatterSeed;

    /// <param name="seed">The world's seed, the same one its region map was generated from.</param>
    /// <param name="regions">The world's region map.</param>
    /// <param name="settings">The settings the region map was generated with.</param>
    public TerrainField(ulong seed, RegionMap regions, WorldGenSettings settings)
    {
        ArgumentNullException.ThrowIfNull(regions);
        ArgumentNullException.ThrowIfNull(settings);

        _regions = regions;
        _settings = settings;

        var random = new SeededRandom(seed).Fork("local-terrain");
        _elevationDetail = new ValueNoise(random.Fork("elevation-detail").NextUInt64());
        _vegetation = new ValueNoise(random.Fork("vegetation").NextUInt64());
        _coast = new ValueNoise(random.Fork("coast").NextUInt64());
        _scatterSeed = random.Fork("scatter").NextUInt64();
    }

    /// <summary>The region map this field refines.</summary>
    public RegionMap Regions => _regions;

    /// <summary>Width of the world, in tiles.</summary>
    public int WidthInTiles => _regions.Width * WorldScale.TilesPerRegion;

    /// <summary>Height of the world, in tiles.</summary>
    public int HeightInTiles => _regions.Height * WorldScale.TilesPerRegion;

    /// <summary>What the tile at <paramref name="tile"/> is. Tiles outside the world are deep sea.</summary>
    public TileGround At(TilePosition tile)
    {
        // Continuous region coordinates, where region (x, y) has its centre at (x, y).
        double regionX = ((tile.X + 0.5) / WorldScale.TilesPerRegion) - 0.5;
        double regionY = ((tile.Y + 0.5) / WorldScale.TilesPerRegion) - 0.5;

        var (elevation, temperature, rainfall, landness) = Blend(regionX, regionY);

        // Above 0 the tile is land, below it sea; the further from 0, the
        // further from the shore.
        double shore = landness + ((_coast.Fractal(
            tile.X / CoastNoiseSizeInTiles, tile.Y / CoastNoiseSizeInTiles, CoastNoiseOctaves) - 0.5) * 2.0 * CoastNoiseStrength);

        double detail = (_elevationDetail.Fractal(
            tile.X / ElevationDetailSizeInTiles, tile.Y / ElevationDetailSizeInTiles, ElevationDetailOctaves) - 0.5)
            * ElevationDetailMeters;
        double detailedElevation = shore >= 0.0
            ? Math.Max(elevation + detail, LowestLandMeters)
            : Math.Min(elevation + detail, -LowestLandMeters);

        // Higher ground is colder, by the same lapse rate the climate stage uses.
        temperature -= (Math.Max(detailedElevation, 0.0) - Math.Max(elevation, 0.0)) * ClimateStage.LapseRateCelsiusPerMeter;

        var biome = BiomeClassifier.Classify(detailedElevation, temperature, rainfall, _settings.MountainMeters);
        var terrain = TerrainFor(tile, biome, shore, temperature);
        return new TileGround(detailedElevation, temperature, rainfall, biome, terrain);
    }

    // Bilinear blend of the four region centres around the point, with a
    // smooth fade so no straight seams show along the lines between centres.
    private (double Elevation, double Temperature, double Rainfall, double Landness) Blend(double regionX, double regionY)
    {
        int left = (int)Math.Floor(regionX);
        int top = (int)Math.Floor(regionY);
        double fadeX = SmoothStep(regionX - left);
        double fadeY = SmoothStep(regionY - top);

        var topLeft = RegionOrSea(left, top);
        var topRight = RegionOrSea(left + 1, top);
        var bottomLeft = RegionOrSea(left, top + 1);
        var bottomRight = RegionOrSea(left + 1, top + 1);

        double Mix(Func<Region, double> value) =>
            Lerp(
                Lerp(value(topLeft), value(topRight), fadeX),
                Lerp(value(bottomLeft), value(bottomRight), fadeX),
                fadeY);

        return (
            Mix(r => r.ElevationMeters),
            Mix(r => r.TemperatureCelsius),
            Mix(r => r.RainfallMillimeters),
            Mix(r => r.IsLand ? 1.0 : -1.0));
    }

    // Beyond the edge of the map the nearest edge region continues; the map's
    // border is always sea, so the world ends in open water.
    private Region RegionOrSea(int x, int y) =>
        _regions[Math.Clamp(x, 0, _regions.Width - 1), Math.Clamp(y, 0, _regions.Height - 1)];

    private Terrain TerrainFor(TilePosition tile, Biome biome, double shore, double temperature)
    {
        if (biome == Biome.Ocean)
        {
            return shore >= -ShallowWaterBand ? Terrain.ShallowWater : Terrain.DeepWater;
        }

        double patch = _vegetation.Fractal(tile.X / VegetationSizeInTiles, tile.Y / VegetationSizeInTiles, VegetationOctaves);
        double scatter = (StableHash.Combine(_scatterSeed, (ulong)tile.X, (ulong)tile.Y) >> 11) * (1.0 / (1UL << 53));

        if (shore < BeachBand && temperature >= 0.0 && biome != Biome.Glacier)
        {
            return Terrain.Sand;
        }

        return biome switch
        {
            Biome.Glacier => patch > 0.6 ? Terrain.Snow : Terrain.Ice,
            Biome.Tundra => patch switch
            {
                < 0.4 => Terrain.Snow,
                > 0.7 => Terrain.Rock,
                _ => scatter < 0.03 ? Terrain.Bush : Terrain.Grass,
            },
            Biome.Taiga => patch switch
            {
                > 0.55 => Terrain.Trees,
                < 0.3 => Terrain.Snow,
                _ => scatter < 0.05 ? Terrain.Trees : Terrain.Grass,
            },
            Biome.Grassland => patch switch
            {
                > 0.6 => Terrain.TallGrass,
                _ => scatter switch
                {
                    < 0.01 => Terrain.Trees,
                    < 0.03 => Terrain.Bush,
                    _ => Terrain.Grass,
                },
            },
            Biome.Forest => patch switch
            {
                > 0.55 => Terrain.Trees,
                > 0.48 => Terrain.Bush,
                _ => scatter < 0.08 ? Terrain.Trees : Terrain.Grass,
            },
            Biome.Desert => patch switch
            {
                > 0.72 => Terrain.Rock,
                < 0.25 => Terrain.Dirt,
                _ => scatter < 0.01 ? Terrain.Bush : Terrain.Sand,
            },
            Biome.Savanna => patch switch
            {
                > 0.6 => Terrain.TallGrass,
                < 0.25 => Terrain.Dirt,
                _ => scatter switch
                {
                    < 0.01 => Terrain.Trees,
                    < 0.04 => Terrain.Bush,
                    _ => Terrain.Grass,
                },
            },
            Biome.Jungle => patch switch
            {
                > 0.48 => Terrain.Trees,
                > 0.40 => Terrain.Bush,
                _ => Terrain.TallGrass,
            },
            Biome.Mountain => patch switch
            {
                > 0.45 => Terrain.Rock,
                _ when temperature < 0.0 => Terrain.Snow,
                > 0.3 => Terrain.Dirt,
                _ => Terrain.Grass,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(biome), biome, "No terrain rule for this biome."),
        };
    }

    private static double SmoothStep(double t) => t * t * (3.0 - (2.0 * t));

    private static double Lerp(double from, double to, double t) => from + ((to - from) * t);
}
