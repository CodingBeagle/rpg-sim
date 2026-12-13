using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RpgSim.Rendering.Legends;
using RpgSim.World.Legends;

namespace RpgSim.DesktopGL;

/// <summary>
/// The legends viewer as a screen of the app: turns keyboard, mouse and
/// typed text into moves of the <see cref="LegendsBrowser"/>, and draws it
/// with a <see cref="LegendsView"/>.
/// </summary>
/// <remarks>
/// The list's groups start collapsed; clicking a group's heading, or Enter
/// on it, opens or collapses it. Typing filters the list and shows every
/// group open. Up and Down move through the list and Enter opens the
/// highlighted entry. Clicking a name opens it. Backspace deletes
/// search text, or goes back when there is none, as do Alt+Left and the
/// mouse's back button. Page Up, Page Down and the wheel scroll; Home opens
/// the world overview. Tab, or clicking a tab, switches between the list of
/// entries and the list of tales, legends and myths.
/// </remarks>
internal sealed class LegendsScreen : IDisposable
{
    private const double RepeatDelaySeconds = 0.4;
    private const double RepeatIntervalSeconds = 0.05;
    private const int WheelStepPixels = 60;

    private readonly LegendsView _view;
    private readonly Queue<char> _typed = new();
    private LegendsBrowser? _browser;
    private Keys? _heldKey;
    private double _heldSeconds;
    private double _nextRepeatSeconds;

    public LegendsScreen(GraphicsDevice graphicsDevice, LegendsFonts fonts)
    {
        _view = new LegendsView(graphicsDevice, fonts);
    }

    /// <summary>Shows <paramref name="legends"/>, starting at the world overview.</summary>
    public void Show(WorldLegends legends)
    {
        _browser = new LegendsBrowser(legends);
        _view.SetLegends(legends);
        _typed.Clear();
    }

    /// <summary>Remembers a character typed on the keyboard, to apply in the next update.</summary>
    public void Type(char character) => _typed.Enqueue(character);

    /// <summary>Forgets typed characters, such as the key that opened the screen.</summary>
    public void ForgetTyping() => _typed.Clear();

    public void Update(
        GameTime gameTime, KeyboardState keyboard, KeyboardState previousKeyboard, MouseState mouse, MouseState previousMouse)
    {
        if (_browser is not { } browser)
        {
            return;
        }

        ApplyTyping(browser);

        bool Pressed(Keys key) => keyboard.IsKeyDown(key) && previousKeyboard.IsKeyUp(key);
        bool alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);

        if (Repeated(keyboard, Keys.Down, gameTime))
        {
            _view.MoveSelection(browser, 1);
        }

        if (Repeated(keyboard, Keys.Up, gameTime))
        {
            _view.MoveSelection(browser, -1);
        }

        if (Pressed(Keys.Enter) && browser.Rows.ElementAtOrDefault(_view.SelectedIndex) is { } selected)
        {
            if (selected.Entry is { } entry)
            {
                browser.Open(entry.Ref);
            }
            else
            {
                browser.ToggleGroup(selected.Category);
            }
        }

        if ((alt && Pressed(Keys.Left)) || (mouse.XButton1 == ButtonState.Pressed && previousMouse.XButton1 == ButtonState.Released))
        {
            browser.Back();
        }

        if (Pressed(Keys.Tab))
        {
            browser.ShowTab(browser.Tab == LegendsTab.Entries ? LegendsTab.Tales : LegendsTab.Entries);
            _view.ResetList();
        }

        if (Pressed(Keys.Home))
        {
            browser.Open(LegendRef.World);
        }

        if (Pressed(Keys.PageDown))
        {
            _view.ScrollPage(_view.PageViewHeight * 9 / 10);
        }

        if (Pressed(Keys.PageUp))
        {
            _view.ScrollPage(-_view.PageViewHeight * 9 / 10);
        }

        int wheel = mouse.ScrollWheelValue - previousMouse.ScrollWheelValue;
        if (wheel != 0)
        {
            // One notch of the wheel is 120.
            _view.Scroll(mouse.Position, -wheel * WheelStepPixels / 120);
        }

        if (mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released)
        {
            var click = _view.ClickAt(browser, mouse.Position);
            if (click.Back)
            {
                browser.Back();
            }
            else if (click.Tab is { } tab)
            {
                browser.ShowTab(tab);
                _view.ResetList();
            }
            else if (click.Toggle is { } group)
            {
                browser.ToggleGroup(group);
            }
            else if (click.Open is { } target)
            {
                browser.Open(target);
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, Point mouse, string caption)
    {
        if (_browser is { } browser)
        {
            _view.Draw(spriteBatch, browser, mouse, caption);
        }
    }

    public void Dispose() => _view.Dispose();

    private void ApplyTyping(LegendsBrowser browser)
    {
        while (_typed.TryDequeue(out char character))
        {
            if (character == '\b')
            {
                if (browser.Query.Length > 0)
                {
                    browser.Query = browser.Query[..^1];
                    _view.ResetList();
                }
                else
                {
                    browser.Back();
                }
            }
            else if (char.IsLetterOrDigit(character) || character is ' ' or '-' or '\'')
            {
                browser.Query += character;
                _view.ResetList();
            }
        }
    }

    // True when the key goes down, then again and again while it is held.
    private bool Repeated(KeyboardState keyboard, Keys key, GameTime gameTime)
    {
        if (!keyboard.IsKeyDown(key))
        {
            if (_heldKey == key)
            {
                _heldKey = null;
            }

            return false;
        }

        if (_heldKey != key)
        {
            _heldKey = key;
            _heldSeconds = 0;
            _nextRepeatSeconds = RepeatDelaySeconds;
            return true;
        }

        _heldSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (_heldSeconds < _nextRepeatSeconds)
        {
            return false;
        }

        _nextRepeatSeconds += RepeatIntervalSeconds;
        return true;
    }
}
