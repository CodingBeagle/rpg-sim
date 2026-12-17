using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Game;
using RpgSim.Rendering;
using RpgSim.World.Local;

namespace RpgSim.DesktopGL;

/// <summary>
/// Play: the character walking the local maps, turn by turn. Turns keys into
/// steps of the <see cref="Adventure"/> and draws the maps around the
/// character, the character, the night and the status line.
/// </summary>
/// <remarks>
/// Arrow keys or WASD step straight; the numpad (7 9 1 3) or Q, E, Z and C
/// step diagonally. Holding a key keeps walking.
/// </remarks>
internal sealed class PlayScreen
{
    private const int TileSize = 16;

    // Holding a key steps once at once, then again after the delay, then at the interval (8 steps a second).
    private const double RepeatDelaySeconds = 0.25;
    private const double RepeatIntervalSeconds = 0.125;

    private static readonly (Keys Key, Direction Direction)[] _keys =
    [
        (Keys.Up, Direction.North), (Keys.W, Direction.North), (Keys.NumPad8, Direction.North),
        (Keys.Down, Direction.South), (Keys.S, Direction.South), (Keys.NumPad2, Direction.South),
        (Keys.Left, Direction.West), (Keys.A, Direction.West), (Keys.NumPad4, Direction.West),
        (Keys.Right, Direction.East), (Keys.D, Direction.East), (Keys.NumPad6, Direction.East),
        (Keys.Q, Direction.NorthWest), (Keys.NumPad7, Direction.NorthWest),
        (Keys.E, Direction.NorthEast), (Keys.NumPad9, Direction.NorthEast),
        (Keys.Z, Direction.SouthWest), (Keys.NumPad1, Direction.SouthWest),
        (Keys.C, Direction.SouthEast), (Keys.NumPad3, Direction.SouthEast),
    ];

    private readonly TileMapRenderer _tileMapRenderer;
    private readonly MapOverlay _overlay;
    private readonly Texture2D _playerSprite;
    private readonly Camera2D _camera = new() { Zoom = 2 };

    private Adventure? _adventure;
    private LocalMapCache? _maps;
    private Keys? _heldKey;
    private double _heldSeconds;
    private double _nextStepSeconds;

    public PlayScreen(TileMapRenderer tileMapRenderer, MapOverlay overlay, Texture2D playerSprite)
    {
        _tileMapRenderer = tileMapRenderer;
        _overlay = overlay;
        _playerSprite = playerSprite;
    }

    /// <summary>The camera, which follows the character; the game zooms it.</summary>
    public Camera2D Camera => _camera;

    /// <summary>Starts play with <paramref name="adventure"/>.</summary>
    public void Start(Adventure adventure)
    {
        _adventure = adventure;
        _maps = new LocalMapCache(adventure.Field);
        _maps.KeepAround(adventure.Position.SubRegion);
        _heldKey = null;
        FollowCharacter();
    }

    public void Update(GameTime gameTime, KeyboardState keyboard)
    {
        if (_adventure is null || _maps is null)
        {
            return;
        }

        var held = _keys.FirstOrDefault(entry => keyboard.IsKeyDown(entry.Key));
        if (!keyboard.IsKeyDown(held.Key))
        {
            _heldKey = null;
            return;
        }

        if (_heldKey != held.Key)
        {
            // A new key steps at once.
            _heldKey = held.Key;
            _heldSeconds = 0;
            _nextStepSeconds = RepeatDelaySeconds;
            Step(held.Direction);
            return;
        }

        _heldSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (_heldSeconds >= _nextStepSeconds)
        {
            _nextStepSeconds += RepeatIntervalSeconds;
            Step(held.Direction);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_adventure is null || _maps is null)
        {
            return;
        }

        foreach (var (subRegion, map) in _maps.Loaded)
        {
            var first = subRegion.FirstTile;
            _tileMapRenderer.Draw(spriteBatch, map, _camera, new Point(first.X * TileSize, first.Y * TileSize));
        }

        var position = _adventure.Position;
        MapOverlay.DrawSprite(spriteBatch, _camera, _playerSprite, new Vector2(position.X * TileSize, position.Y * TileSize));
        _overlay.DrawDarkness(spriteBatch, (float)Daylight.DarknessAt(_adventure.Clock));
        _overlay.DrawStatusBar(spriteBatch, PlayStatusText.For(_adventure));
    }

    private void Step(Direction direction)
    {
        if (_adventure!.TryStep(direction))
        {
            _maps!.KeepAround(_adventure.Position.SubRegion);
            FollowCharacter();
        }
    }

    // Centres the camera on the middle of the character's tile.
    private void FollowCharacter()
    {
        TilePosition position = _adventure!.Position;
        _camera.Position = new Vector2((position.X * TileSize) + (TileSize / 2f), (position.Y * TileSize) + (TileSize / 2f));
    }
}
