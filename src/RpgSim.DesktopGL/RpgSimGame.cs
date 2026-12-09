using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Rendering;
using RpgSim.World;

namespace RpgSim.DesktopGL;

/// <summary>
/// The MonoGame host. It loads the demo map and draws it, and lets the player
/// move the camera: arrow keys or WASD to pan, + and - to zoom.
/// </summary>
public sealed class RpgSimGame : Game
{
    private const int TileSize = 16;
    private const float PanSpeed = 400f; // screen pixels per second
    private const int MinZoom = 1;
    private const int MaxZoom = 6;

    private readonly Camera2D _camera = new() { Zoom = 2 };
    private KeyboardState _previousKeyboard;

    // Set in LoadContent, which MonoGame calls before the first Update or Draw.
    private SpriteBatch _spriteBatch = null!;
    private TileMapRenderer _mapRenderer = null!;
    private TileMap _map = null!;

    public RpgSimGame()
    {
        // Creates the graphics device. It registers itself with the game's
        // services, so there is no need to keep a reference to it.
        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "RPG Sim";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        var terrain = Content.Load<Texture2D>("Textures/terrain");
        _mapRenderer = new TileMapRenderer(new Tileset(terrain, TileSize));

        _map = LoadMap("Maps/demo.txt");
        _camera.Position = new Vector2(_map.Width, _map.Height) * TileSize / 2f;
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        PanCamera(keyboard, (float)gameTime.ElapsedGameTime.TotalSeconds);
        ZoomCamera(keyboard);

        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        _mapRenderer.Draw(_spriteBatch, _map, _camera);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _spriteBatch.Dispose();
        base.UnloadContent();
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
