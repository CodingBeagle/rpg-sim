using RpgSim.Simulation.WorldGeneration;
using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World;
using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Tests.WorldGeneration.Local;

public sealed class TerrainFieldTests
{
    private static readonly WorldGenSettings _settings = WorldGenSettings.Prototype;
    private static readonly RegionMap _regions = RegionMapGenerator.Generate(1, _settings);
    private static readonly TerrainField _field = new(1, _regions, _settings);

    [Fact]
    public void The_same_seed_gives_the_same_local_map()
    {
        var subRegion = SubRegionPosition.Within(LandRegion(Biome.Forest), 3, 3);

        var first = LocalMapGenerator.Generate(new TerrainField(1, _regions, _settings), subRegion);
        var second = LocalMapGenerator.Generate(new TerrainField(1, _regions, _settings), subRegion);

        Assert.Equal(TileMapText.Format(first), TileMapText.Format(second));
    }

    [Fact]
    public void A_different_seed_gives_a_different_local_map()
    {
        var subRegion = SubRegionPosition.Within(LandRegion(Biome.Forest), 3, 3);

        var first = LocalMapGenerator.Generate(_field, subRegion);
        var second = LocalMapGenerator.Generate(new TerrainField(2, _regions, _settings), subRegion);

        Assert.NotEqual(TileMapText.Format(first), TileMapText.Format(second));
    }

    [Fact]
    public void Neighbouring_local_maps_are_windows_onto_the_same_world_tiles()
    {
        var left = SubRegionPosition.Within(LandRegion(Biome.Grassland), 7, 2);
        var right = new SubRegionPosition(left.X + 1, left.Y);

        var leftMap = LocalMapGenerator.Generate(_field, left);
        var rightMap = LocalMapGenerator.Generate(_field, right);

        for (int y = 0; y < WorldScale.TilesPerSubRegion; y++)
        {
            Assert.Equal(_field.At(new TilePosition(left.FirstTile.X + 63, left.FirstTile.Y + y)).Terrain, leftMap[63, y]);
            Assert.Equal(_field.At(new TilePosition(right.FirstTile.X, right.FirstTile.Y + y)).Terrain, rightMap[0, y]);
        }
    }

    [Fact]
    public void The_middle_of_most_land_regions_has_the_region_s_own_biome()
    {
        int land = 0;
        int matching = 0;
        for (int y = 0; y < _regions.Height; y++)
        {
            for (int x = 0; x < _regions.Width; x++)
            {
                if (!_regions[x, y].IsLand)
                {
                    continue;
                }

                land++;
                int half = WorldScale.TilesPerRegion / 2;
                var centre = new TilePosition((x * WorldScale.TilesPerRegion) + half, (y * WorldScale.TilesPerRegion) + half);
                if (_field.At(centre).Biome == _regions[x, y].Biome)
                {
                    matching++;
                }
            }
        }

        // Detail noise can tip a region near a biome threshold, but only now and then.
        Assert.True(matching >= land * 0.8, $"{matching} of {land} land regions match at their centre");
    }

    [Fact]
    public void A_land_region_surrounded_by_land_has_no_water_however_low_it_lies()
    {
        // The lowest such region is the one most at risk of flooding.
        var lowest = InlandRegions().MinBy(position => _regions[position.X, position.Y].ElevationMeters);
        var first = SubRegionPosition.Within(lowest, 0, 0).FirstTile;

        for (int y = 0; y < WorldScale.TilesPerRegion; y += 8)
        {
            for (int x = 0; x < WorldScale.TilesPerRegion; x += 8)
            {
                var ground = _field.At(new TilePosition(first.X + x, first.Y + y));
                Assert.NotEqual(Biome.Ocean, ground.Biome);
            }
        }
    }

    [Fact]
    public void The_edge_of_the_world_is_deep_water()
    {
        Assert.Equal(Terrain.DeepWater, _field.At(new TilePosition(0, 0)).Terrain);
        Assert.Equal(Terrain.DeepWater, _field.At(new TilePosition(_field.WidthInTiles - 1, _field.HeightInTiles / 2)).Terrain);
        Assert.Equal(Terrain.DeepWater, _field.At(new TilePosition(-10, -10)).Terrain);
    }

    [Fact]
    public void Each_land_biome_grows_mostly_its_own_kind_of_ground()
    {
        Assert.Contains(Terrain.Trees, MainTerrains(Biome.Forest));
        Assert.Contains(Terrain.Trees, MainTerrains(Biome.Jungle));
        Assert.Contains(Terrain.Sand, MainTerrains(Biome.Desert));
        Assert.Contains(Terrain.Grass, MainTerrains(Biome.Grassland));
    }

    [Fact]
    public void A_survey_s_shares_add_up_to_the_whole_sub_region()
    {
        var survey = SubRegionSurveyor.Survey(_field, SubRegionPosition.Within(LandRegion(Biome.Forest), 4, 4));

        Assert.Equal(1.0, survey.BiomeShares.Sum(share => share.Value), precision: 9);
        Assert.Equal(1.0, survey.TerrainShares.Sum(share => share.Value), precision: 9);
        Assert.True(survey.BiomeShares[0].Value >= survey.BiomeShares[^1].Value);
        Assert.Equal(survey.BiomeShares[0].Key, survey.MainBiome);
    }

    [Fact]
    public void A_local_map_of_seed_1_never_changes_unintentionally()
    {
        // A readable 64 x 64 map (see TileMapText for the characters). If you
        // changed local terrain on purpose, regenerate the file and review the diff.
        string snapshotPath = Path.Combine(AppContext.BaseDirectory, "WorldGeneration", "Snapshots", "seed-1-local-map.txt");
        string expected = File.ReadAllText(snapshotPath).ReplaceLineEndings("\n");

        string actual = TileMapText.Format(LocalMapGenerator.Generate(_field, SnapshotSubRegion()));

        Assert.Equal(expected, actual);
    }

    /// <summary>The sub-region the local map snapshot shows: the corner of the first inland forest region.</summary>
    internal static SubRegionPosition SnapshotSubRegion() => SubRegionPosition.Within(LandRegion(Biome.Forest), 0, 0);

    // The first region of the biome in reading order whose 3 x 3 neighbourhood
    // is all land, so its sub-regions are well inside the coast.
    private static RegionPosition LandRegion(Biome biome)
    {
        for (int y = 1; y < _regions.Height - 1; y++)
        {
            for (int x = 1; x < _regions.Width - 1; x++)
            {
                if (_regions[x, y].Biome == biome && Neighbourhood(x, y).All(region => region.IsLand))
                {
                    return new RegionPosition(x, y);
                }
            }
        }

        throw new InvalidOperationException($"Seed 1 has no inland {biome} region.");
    }

    private static IEnumerable<RegionPosition> InlandRegions()
    {
        for (int y = 1; y < _regions.Height - 1; y++)
        {
            for (int x = 1; x < _regions.Width - 1; x++)
            {
                if (Neighbourhood(x, y).All(region => region.IsLand))
                {
                    yield return new RegionPosition(x, y);
                }
            }
        }
    }

    private static IEnumerable<Region> Neighbourhood(int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                yield return _regions[x + dx, y + dy];
            }
        }
    }

    private static IEnumerable<Terrain> MainTerrains(Biome biome)
    {
        var survey = SubRegionSurveyor.Survey(_field, SubRegionPosition.Within(LandRegion(biome), 4, 4));
        return survey.TerrainShares.Take(2).Select(share => share.Key);
    }
}
