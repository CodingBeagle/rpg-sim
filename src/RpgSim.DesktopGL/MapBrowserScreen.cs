using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RpgSim.Rendering;
using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World;
using RpgSim.World.History;
using RpgSim.World.Local;
using RpgSim.World.Regions;

namespace RpgSim.DesktopGL;

/// <summary>
/// Browses the world at its three scales: the overworld, the 8 × 8 sub-region
/// map of one region, and the local map of one sub-region. Hovering a cell or
/// tile shows what it holds; clicking zooms in; <see cref="Back"/> zooms out.
/// </summary>
/// <remarks>
/// Each level keeps its own camera, so going back out returns to where you
/// were. Sites show in the overworld hover boxes only while
/// <see cref="ShowSites"/> is on (the debug view).
/// </remarks>
internal sealed class MapBrowserScreen : IDisposable
{
    // World units per sub-region on the sub-region map: 8 of them make the
    // region 640 units across, the same size as the whole overworld.
    private const int SubRegionCellSize = 80;

    // The sub-region map samples every 4th tile: 16 × 16 samples per
    // sub-region, each drawn 5 units across.
    private const int OverviewSampleStep = 4;

    private const int LocalTileSize = 16;

    private static readonly Color _gridColor = new(0, 0, 0, 90);
    private static readonly Color _highlightColor = new(255, 236, 140);

    private readonly RegionMapRenderer _regionMapRenderer;
    private readonly TileMapRenderer _tileMapRenderer;
    private readonly TerrainOverview _overview;
    private readonly MapOverlay _overlay;
    private readonly Camera2D _overworldCamera = new() { Zoom = 1 };
    private readonly Camera2D _regionCamera = new() { Zoom = 1 };
    private readonly Camera2D _localCamera = new() { Zoom = 2 };
    private readonly SubRegionSurvey[,] _surveys = new SubRegionSurvey[WorldScale.SubRegionsPerRegion, WorldScale.SubRegionsPerRegion];

    private WorldState? _world;
    private TerrainField? _field;
    private RegionPosition _region;
    private SubRegionPosition _subRegion;
    private TileMap? _localMap;

    public MapBrowserScreen(GraphicsDevice graphicsDevice, TileMapRenderer tileMapRenderer, MapOverlay overlay)
    {
        _regionMapRenderer = new RegionMapRenderer(graphicsDevice);
        _tileMapRenderer = tileMapRenderer;
        _overview = new TerrainOverview(graphicsDevice);
        _overlay = overlay;
    }

    public enum Level
    {
        Overworld,
        Region,
        Local,
    }

    /// <summary>The level being shown.</summary>
    public Level Current { get; private set; } = Level.Overworld;

    /// <summary>Whether hover boxes name the towns, ruins and lairs (the debug view).</summary>
    public bool ShowSites { get; set; }

    /// <summary>The camera of the level being shown; the game pans and zooms it.</summary>
    public Camera2D Camera => Current switch
    {
        Level.Overworld => _overworldCamera,
        Level.Region => _regionCamera,
        _ => _localCamera,
    };

    /// <summary>A window title naming where the browser is.</summary>
    public string Title => Current switch
    {
        Level.Overworld => "world map (click a region to zoom in)",
        Level.Region => $"region {_region} (click a sub-region to zoom in, Esc: world map)",
        _ => $"local map of sub-region {_subRegion} in region {_region} (click a tile to start walking there, Esc: region)",
    };

    /// <summary>Shows a newly generated world, starting on its overworld.</summary>
    public void Show(WorldState world, TerrainField field)
    {
        _world = world;
        _field = field;
        Current = Level.Overworld;
        _overworldCamera.Zoom = 1;
        _overworldCamera.Position = new Vector2(world.Map.Width, world.Map.Height) * RegionMapRenderer.RegionSize / 2f;
    }

    /// <summary>
    /// Zooms into whatever is under the mouse, if anything. On a local map,
    /// returns the world tile that was clicked, where play can start.
    /// </summary>
    public TilePosition? Click(Point mouse, Viewport viewport)
    {
        if (_world is null || _field is null)
        {
            return null;
        }

        var cell = CellUnder(mouse, viewport);
        if (cell is not { } at)
        {
            return null;
        }

        if (Current == Level.Overworld)
        {
            EnterRegion(new RegionPosition(at.X, at.Y));
        }
        else if (Current == Level.Region)
        {
            EnterSubRegion(SubRegionPosition.Within(_region, at.X, at.Y));
        }
        else
        {
            var first = _subRegion.FirstTile;
            return new TilePosition(first.X + at.X, first.Y + at.Y);
        }

        return null;
    }

    /// <summary>Zooms out one level. Returns false on the overworld, where there is nothing above.</summary>
    public bool Back()
    {
        switch (Current)
        {
            case Level.Local:
                Current = Level.Region;
                return true;
            case Level.Region:
                Current = Level.Overworld;
                return true;
            default:
                return false;
        }
    }

    public void Draw(SpriteBatch spriteBatch, Point mouse)
    {
        if (_world is null || _field is null)
        {
            return;
        }

        Viewport viewport = spriteBatch.GraphicsDevice.Viewport;
        switch (Current)
        {
            case Level.Overworld:
                _regionMapRenderer.Draw(spriteBatch, _world.Map, Camera);
                break;
            case Level.Region:
                int size = WorldScale.SubRegionsPerRegion * SubRegionCellSize;
                _overview.Draw(spriteBatch, new Rectangle(0, 0, size, size), Camera);
                _overlay.DrawGrid(spriteBatch, Camera, WorldScale.SubRegionsPerRegion, WorldScale.SubRegionsPerRegion, SubRegionCellSize, _gridColor);
                break;
            case Level.Local when _localMap is not null:
                _tileMapRenderer.Draw(spriteBatch, _localMap, Camera);
                break;
        }

        if (CellUnder(mouse, viewport) is { } cell)
        {
            int cellSize = CellSize;
            _overlay.DrawOutline(spriteBatch, Camera, new Rectangle(cell.X * cellSize, cell.Y * cellSize, cellSize, cellSize), _highlightColor);
            _overlay.DrawHoverBox(spriteBatch, HoverLines(cell), mouse);
        }
    }

    public void Dispose()
    {
        _regionMapRenderer.Dispose();
        _overview.Dispose();
    }

    private int CellSize => Current switch
    {
        Level.Overworld => RegionMapRenderer.RegionSize,
        Level.Region => SubRegionCellSize,
        _ => LocalTileSize,
    };

    private (int Columns, int Rows) GridSize => Current switch
    {
        Level.Overworld => (_world!.Map.Width, _world.Map.Height),
        Level.Region => (WorldScale.SubRegionsPerRegion, WorldScale.SubRegionsPerRegion),
        _ => (WorldScale.TilesPerSubRegion, WorldScale.TilesPerSubRegion),
    };

    // The grid cell under the mouse at the current level, or null off the map.
    private Point? CellUnder(Point mouse, Viewport viewport)
    {
        if (_world is null || !viewport.Bounds.Contains(mouse))
        {
            return null;
        }

        Vector2 world = Camera.ScreenToWorld(mouse.ToVector2(), viewport);
        int x = (int)MathF.Floor(world.X / CellSize);
        int y = (int)MathF.Floor(world.Y / CellSize);
        var (columns, rows) = GridSize;
        return x >= 0 && x < columns && y >= 0 && y < rows ? new Point(x, y) : null;
    }

    private IReadOnlyList<string> HoverLines(Point cell)
    {
        switch (Current)
        {
            case Level.Overworld:
                return MapHoverText.ForRegion(_world!, new RegionPosition(cell.X, cell.Y), ShowSites);
            case Level.Region:
                return MapHoverText.ForSubRegion(_surveys[cell.X, cell.Y]);
            default:
                var first = _subRegion.FirstTile;
                var tile = new TilePosition(first.X + cell.X, first.Y + cell.Y);
                var ground = _field!.At(tile);
                return MapHoverText.ForTile(tile, ground.Terrain, ground.Biome, ground.TemperatureCelsius, ground.ElevationMeters);
        }
    }

    private void EnterRegion(RegionPosition region)
    {
        _region = region;

        int samplesPerSide = WorldScale.TilesPerRegion / OverviewSampleStep;
        var samples = new Terrain[samplesPerSide, samplesPerSide];
        var firstTile = SubRegionPosition.Within(region, 0, 0).FirstTile;
        for (int y = 0; y < samplesPerSide; y++)
        {
            for (int x = 0; x < samplesPerSide; x++)
            {
                // The middle tile of each 4 × 4 block stands for the block.
                var tile = new TilePosition(
                    firstTile.X + (x * OverviewSampleStep) + (OverviewSampleStep / 2),
                    firstTile.Y + (y * OverviewSampleStep) + (OverviewSampleStep / 2));
                samples[x, y] = _field!.At(tile).Terrain;
            }
        }

        _overview.SetTerrain(samples);

        for (int y = 0; y < WorldScale.SubRegionsPerRegion; y++)
        {
            for (int x = 0; x < WorldScale.SubRegionsPerRegion; x++)
            {
                _surveys[x, y] = SubRegionSurveyor.Survey(_field!, SubRegionPosition.Within(region, x, y));
            }
        }

        int size = WorldScale.SubRegionsPerRegion * SubRegionCellSize;
        _regionCamera.Zoom = 1;
        _regionCamera.Position = new Vector2(size / 2f);
        Current = Level.Region;
    }

    private void EnterSubRegion(SubRegionPosition subRegion)
    {
        _subRegion = subRegion;
        _localMap = LocalMapGenerator.Generate(_field!, subRegion);
        _localCamera.Zoom = 2;
        _localCamera.Position = new Vector2(WorldScale.TilesPerSubRegion * LocalTileSize / 2f);
        Current = Level.Local;
    }
}
