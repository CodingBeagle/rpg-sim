using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Rendering;
using RpgSim.Rendering.Legends;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World;
using RpgSim.World.History;
using RpgSim.World.Legends;
using RpgSim.World.Regions;

namespace RpgSim.DesktopGL;

/// <summary>
/// The MonoGame host. It generates a world and runs its history, then shows
/// the world map, the legends of its history, or the hand-made demo tile map.
/// </summary>
/// <remarks>
/// Keys on the maps: arrow keys or WASD to pan, + and - to zoom, Tab to
/// switch between the world map and the demo map, L to open the legends, N to
/// generate a new world with the next seed, Escape to quit. In the legends,
/// Escape returns to the map (see <see cref="LegendsScreen"/> for the rest).
/// </remarks>
public sealed class RpgSimGame : Game
{
    private const int TileSize = 16;
    private const float PanSpeed = 400f; // screen pixels per second
    private const int MinZoom = 1;
    private const int MaxZoom = 6;

    private readonly Camera2D _camera = new() { Zoom = 1 };
    private KeyboardState _previousKeyboard;
    private ulong _seed;
    private View _view = View.WorldMap;
    private MouseState _previousMouse;
    private readonly KindCatalog _kinds = KindLoader.LoadBundled();

    // Set in LoadContent, which MonoGame calls before the first Update or Draw.
    private SpriteBatch _spriteBatch = null!;
    private TileMapRenderer _tileMapRenderer = null!;
    private RegionMapRenderer _regionMapRenderer = null!;
    private TileMap _demoMap = null!;
    private WorldState _history = null!;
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
    }

    private RegionMap WorldMap => _history.Map;

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        var terrain = Content.Load<Texture2D>("Textures/terrain");
        _tileMapRenderer = new TileMapRenderer(new Tileset(terrain, TileSize));
        _regionMapRenderer = new RegionMapRenderer(GraphicsDevice);
        _legendsScreen = new LegendsScreen(
            GraphicsDevice,
            new LegendsFonts(
                Content.Load<SpriteFont>("Fonts/Body"),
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

        if (WasPressed(keyboard, Keys.Escape))
        {
            Exit();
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
            _regionMapRenderer.Draw(_spriteBatch, WorldMap, _camera);
        }
        else
        {
            _tileMapRenderer.Draw(_spriteBatch, _demoMap, _camera);
        }

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _legendsScreen.Dispose();
        _regionMapRenderer.Dispose();
        _spriteBatch.Dispose();
        base.UnloadContent();
    }

    // Generates the world and runs its whole history (well under a second
    // for the prototype). The legends are built the first time they are opened.
    private void GenerateWorld()
    {
        _history = HistorySimulation.Run(_seed, WorldGenSettings.Prototype, HistorySettings.Prototype, _kinds);
        _legends = null;
    }

    /// <summary>Switches to <paramref name="view"/>, centres the camera on it and updates the title.</summary>
    private void ShowView(View view)
    {
        var previous = _view;
        _view = view;
        if (view == View.Legends)
        {
            _legends ??= WorldLegends.Build(_history);
            _legendsScreen.Show(_legends);
            Window.Title = $"RPG Sim - legends, seed {_seed} (Esc: back to the map)";
        }
        else if (view == View.WorldMap)
        {
            // Coming back from the legends keeps the camera where it was.
            if (previous != View.Legends)
            {
                _camera.Zoom = 1;
                _camera.Position = new Vector2(WorldMap.Width, WorldMap.Height) * RegionMapRenderer.RegionSize / 2f;
            }

            Window.Title = $"RPG Sim - world map, seed {_seed} (L: legends, N: new world, Tab: demo map)";
        }
        else
        {
            _camera.Zoom = 2;
            _camera.Position = new Vector2(_demoMap.Width, _demoMap.Height) * TileSize / 2f;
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
            _camera.Position += Vector2.Normalize(direction) * PanSpeed * seconds / _camera.Zoom;
        }
    }

    private void ZoomCamera(KeyboardState keyboard)
    {
        // Whole-number zoom steps keep every texture pixel the same size on screen.
        if (WasPressed(keyboard, Keys.OemPlus) || WasPressed(keyboard, Keys.Add))
        {
            _camera.Zoom = Math.Min(MaxZoom, _camera.Zoom + 1);
        }

        if (WasPressed(keyboard, Keys.OemMinus) || WasPressed(keyboard, Keys.Subtract))
        {
            _camera.Zoom = Math.Max(MinZoom, _camera.Zoom - 1);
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
