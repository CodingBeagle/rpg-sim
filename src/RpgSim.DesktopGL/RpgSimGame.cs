using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Game;
using RpgSim.Rendering;
using RpgSim.Rendering.Legends;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.Simulation.WorldGeneration.Local;
using RpgSim.World;
using RpgSim.World.History;
using RpgSim.World.Legends;

namespace RpgSim.DesktopGL;

/// <summary>
/// The MonoGame host. It generates a world and runs its history, then shows
/// the world in the map browser, the legends of its history, or the hand-made
/// demo tile map.
/// </summary>
/// <remarks>
/// Keys on the maps: arrow keys or WASD to pan, + and - to zoom, Tab to
/// switch between the world map and the demo map, L to open the legends, N to
/// generate a new world with the next seed, F3 to show or hide sites in the
/// hover boxes (debug). In the map browser, click a region or sub-region to
/// zoom in and Escape to zoom out; Escape on the world map quits. Clicking a
/// tile on a local map starts walking there (see <see cref="PlayScreen"/>
/// for the keys); Escape returns to the browser. In the
/// legends, Escape returns to the map (see <see cref="LegendsScreen"/> for
/// the rest).
/// </remarks>
public sealed class RpgSimGame : Microsoft.Xna.Framework.Game
{
    private const int TileSize = 16;
    private const float PanSpeed = 400f; // screen pixels per second
    private const int MinZoom = 1;
    private const int MaxZoom = 6;

    private readonly Camera2D _demoCamera = new() { Zoom = 2 };
    private KeyboardState _previousKeyboard;
    private ulong _seed;
    private View _view = View.WorldMap;
    private MouseState _previousMouse;
    private readonly KindCatalog _kinds = KindLoader.LoadBundled();

    // Set in LoadContent, which MonoGame calls before the first Update or Draw.
    private SpriteBatch _spriteBatch = null!;
    private TileMapRenderer _tileMapRenderer = null!;
    private MapBrowserScreen _mapBrowser = null!;
    private MapOverlay _overlay = null!;
    private PlayScreen _playScreen = null!;
    private TileMap _demoMap = null!;
    private WorldState _history = null!;
    private TerrainField _field = null!;
    private WorldLegends? _legends;
    private LegendsScreen _legendsScreen = null!;

    /// <param name="seed">The seed of the first world to generate.</param>
    public RpgSimGame(ulong seed)
    {
        _seed = seed;

        // Creates the graphics device. It registers itself with the game's
        // services, so there is no need to keep a reference to it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    private enum View
    {
        WorldMap,
        DemoMap,
        Legends,
        Play,
    }

    // The camera the arrow keys and zoom keys move.
    private Camera2D Camera => _view switch
    {
        View.WorldMap => _mapBrowser.Camera,
        View.Play => _playScreen.Camera,
        _ => _demoCamera,
    };

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        var terrain = Content.Load<Texture2D>("Textures/terrain");
        _tileMapRenderer = new TileMapRenderer(new Tileset(terrain, TileSize));
        var bodyFont = Content.Load<SpriteFont>("Fonts/Body");
        _overlay = new MapOverlay(GraphicsDevice, bodyFont);
        _mapBrowser = new MapBrowserScreen(GraphicsDevice, _tileMapRenderer, _overlay);
        _playScreen = new PlayScreen(_tileMapRenderer, _overlay, Content.Load<Texture2D>("Textures/player"));
        _legendsScreen = new LegendsScreen(
            GraphicsDevice,
            new LegendsFonts(
                bodyFont,
                Content.Load<SpriteFont>("Fonts/BodyBold"),
                Content.Load<SpriteFont>("Fonts/Title")));
        Window.TextInput += (_, e) => _legendsScreen.Type(e.Character);

        _demoMap = LoadMap("Maps/demo.txt");
        GenerateWorld();
        ShowView(View.WorldMap);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        if (_view == View.Legends)
        {
            if (WasPressed(keyboard, Keys.Escape))
            {
                ShowView(View.WorldMap);
            }
            else
            {
                _legendsScreen.Update(gameTime, keyboard, _previousKeyboard, mouse, _previousMouse);
            }

            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
            return;
        }

        // Typing only matters in the legends; drop what was typed on the maps.
        _legendsScreen.ForgetTyping();

        if (_view == View.Play)
        {
            if (WasPressed(keyboard, Keys.Escape))
            {
                ShowView(View.WorldMap);
            }
            else
            {
                _playScreen.Update(gameTime, keyboard);
                ZoomCamera(keyboard);
            }

            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            if (_view == View.WorldMap && _mapBrowser.Back())
            {
                ShowView(View.WorldMap);
            }
            else
            {
                Exit();
            }
        }

        if (WasPressed(keyboard, Keys.F3))
        {
            _mapBrowser.ShowSites = !_mapBrowser.ShowSites;
        }

        if (_view == View.WorldMap && IsActive
            && mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released)
        {
            var clickedTile = _mapBrowser.Click(mouse.Position, GraphicsDevice.Viewport);
            if (clickedTile is { } spawn && Adventure.CanStandOn(_field, spawn))
            {
                _playScreen.Start(Adventure.Begin(_field, spawn, Adventure.StartTime(_history.Date)));
                ShowView(View.Play);
            }
            else
            {
                ShowView(View.WorldMap);
            }
        }

        if (WasPressed(keyboard, Keys.L))
        {
            ShowView(View.Legends);
        }

        if (WasPressed(keyboard, Keys.Tab))
        {
            ShowView(_view == View.WorldMap ? View.DemoMap : View.WorldMap);
        }

        if (WasPressed(keyboard, Keys.N))
        {
            _seed++;
            GenerateWorld();
            ShowView(View.WorldMap);
        }

        PanCamera(keyboard, (float)gameTime.ElapsedGameTime.TotalSeconds);
        ZoomCamera(keyboard);

        _previousKeyboard = keyboard;
        _previousMouse = mouse;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        if (_view == View.Legends)
        {
            int years = _history.Date.MonthsSinceStart / GameDate.MonthsPerYear;
            _legendsScreen.Draw(_spriteBatch, Mouse.GetState().Position, $"Seed {_seed}, after {years} years of history");
        }
        else if (_view == View.WorldMap)
        {
            _mapBrowser.Draw(_spriteBatch, Mouse.GetState().Position);
        }
        else if (_view == View.Play)
        {
            _playScreen.Draw(_spriteBatch);
        }
        else
        {
            _tileMapRenderer.Draw(_spriteBatch, _demoMap, _demoCamera);
        }

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _legendsScreen.Dispose();
        _mapBrowser.Dispose();
        _overlay.Dispose();
        _spriteBatch.Dispose();
        base.UnloadContent();
    }

    // Generates the world and runs its whole history (well under a second
    // for the prototype). The legends are built the first time they are opened.
    private void GenerateWorld()
    {
        _history = HistorySimulation.Run(_seed, WorldGenSettings.Prototype, HistorySettings.Prototype, _kinds);
        _field = new TerrainField(_seed, _history.Map, WorldGenSettings.Prototype);
        _mapBrowser.Show(_history, _field);
        _legends = null;
    }

    /// <summary>Switches to <paramref name="view"/>, centres the camera on it and updates the title.</summary>
    private void ShowView(View view)
    {
        _view = view;
        if (view == View.Legends)
        {
            _legends ??= WorldLegends.Build(_history);
            _legendsScreen.Show(_legends);
            Window.Title = $"RPG Sim - legends, seed {_seed} (Esc: back to the map)";
        }
        else if (view == View.WorldMap)
        {
            // The browser keeps each level's camera, so coming back finds it where it was.
            Window.Title = $"RPG Sim - seed {_seed}, {_mapBrowser.Title} (L: legends, N: new world, Tab: demo map, F3: sites)";
        }
        else if (view == View.Play)
        {
            Window.Title = $"RPG Sim - seed {_seed}, walking (arrows/WASD, Q E Z C or numpad for diagonals, Esc: back to the map)";
        }
        else
        {
            _demoCamera.Position = new Vector2(_demoMap.Width, _demoMap.Height) * TileSize / 2f;
            Window.Title = "RPG Sim - demo map (Tab: world map)";
        }
    }

    private void PanCamera(KeyboardState keyboard, float seconds)
    {
        var direction = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A))
        {
            direction.X -= 1;
        }

        if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D))
        {
            direction.X += 1;
        }

        if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W))
        {
            direction.Y -= 1;
        }

        if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S))
        {
            direction.Y += 1;
        }

        if (direction != Vector2.Zero)
        {
            // Divide by zoom so panning feels equally fast at every zoom level.
            Camera.Position += Vector2.Normalize(direction) * PanSpeed * seconds / Camera.Zoom;
        }
    }

    private void ZoomCamera(KeyboardState keyboard)
    {
        // Whole-number zoom steps keep every texture pixel the same size on screen.
        if (WasPressed(keyboard, Keys.OemPlus) || WasPressed(keyboard, Keys.Add))
        {
            Camera.Zoom = Math.Min(MaxZoom, Camera.Zoom + 1);
        }

        if (WasPressed(keyboard, Keys.OemMinus) || WasPressed(keyboard, Keys.Subtract))
        {
            Camera.Zoom = Math.Max(MinZoom, Camera.Zoom - 1);
        }
    }

    private bool WasPressed(KeyboardState keyboard, Keys key) =>
        keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

    private static TileMap LoadMap(string path)
    {
        using Stream stream = TitleContainer.OpenStream(Path.Combine("Content", path));
        using var reader = new StreamReader(stream);
        return TileMapText.Parse(reader.ReadToEnd());
    }
}
