# RpgSim.DesktopGL

The platform layer and the executable. It owns the MonoGame `Game`: the
window, the game loop, input and the content manager, and it wires the other
modules together. Keep game rules out of it; this project should stay thin.

- **Depends on:** MonoGame, `RpgSim.Rendering`, `RpgSim.World`.
  It builds `RpgSim.Content` first, as a build-order-only reference.
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).
