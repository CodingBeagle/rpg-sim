# RpgSim.Rendering

The renderer: turns world data into pixels with MonoGame (tile maps, sprites,
camera). It reads the world model and never changes it.

- **Depends on:** MonoGame, `RpgSim.World`.
- **Must not reference:** `RpgSim.DesktopGL`. The renderer gets its
  `GraphicsDevice` and content from the host; it does not own the window or
  the game loop.
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).

Empty for now. The tile map renderer arrives in the next milestone 1 change.
