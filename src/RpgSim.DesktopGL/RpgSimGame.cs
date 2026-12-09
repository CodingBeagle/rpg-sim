using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace RpgSim.DesktopGL;

/// <summary>
/// The MonoGame host. For now it only opens a window and clears it.
/// </summary>
public sealed class RpgSimGame : Game
{
    public RpgSimGame()
    {
        // Creates the graphics device. It registers itself with the game's
        // services, so there is no need to keep a reference to it.
        _ = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "RPG Sim";
    }

    protected override void Update(GameTime gameTime)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        base.Draw(gameTime);
    }
}
