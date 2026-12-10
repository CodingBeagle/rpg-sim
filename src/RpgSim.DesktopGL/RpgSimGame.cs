using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Rendering;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World;
using RpgSim.World.Regions;

namespace RpgSim.DesktopGL;

/// <summary>
/// The MonoGame host. It shows either the generated world map or the
/// hand-made demo tile map, and lets the player move the camera.
/// </summary>
/// <remarks>
/// Keys: arrow keys or WASD to pan, + and - to zoom, Tab to switch between
/// the world map and the demo map, N to generate a new world with the next
/// seed, Escape to quit.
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

    // Set in LoadContent, which MonoGame calls before the first Update or Draw.
    private SpriteBatch _spriteBatch = null!;
    private TileMapRenderer _tileMapRenderer = null!;
    private RegionMapRenderer _regionMapRenderer = null!;
    private TileMap _demoMap = null!;
    private RegionMap _worldMap = null!;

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
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        var terrain = Content.Load<Texture2D>("Textures/terrain");
        _tileMapRenderer = new TileMapRenderer(new Tileset(terrain, TileSize));
        _regionMapRenderer = new RegionMapRenderer(GraphicsDevice);

        _demoMap = LoadMap("Maps/demo.txt");
        GenerateWorld();
        ShowView(View.WorldMap);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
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
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        if (_view == View.WorldMap)
        {
            _regionMapRenderer.Draw(_spriteBatch, _worldMap, _camera);
        }
        else
        {
            _tileMapRenderer.Draw(_spriteBatch, _demoMap, _camera);
        }

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _regionMapRenderer.Dispose();
        _spriteBatch.Dispose();
        base.UnloadContent();
    }

    private void GenerateWorld() => _worldMap = RegionMapGenerator.Generate(_seed, WorldGenSettings.Prototype);

    /// <summary>Switches to <paramref name="view"/>, centres the camera on it and updates the title.</summary>
    private void ShowView(View view)
    {
        _view = view;
        if (view == View.WorldMap)
        {
            _camera.Zoom = 1;
            _camera.Position = new Vector2(_worldMap.Width, _worldMap.Height) * RegionMapRenderer.RegionSize / 2f;
            Window.Title = $"RPG Sim - world map, seed {_seed} (N: new world, Tab: demo map)";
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
