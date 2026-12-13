# RpgSim.DesktopGL

The platform layer and the executable. It owns the MonoGame `Game`: the
window, the game loop, input and the content manager, and it wires the other
modules together. Keep game rules out of it; this project should stay thin.

- **Depends on:** MonoGame, `RpgSim.Rendering`, `RpgSim.Simulation`,
  `RpgSim.World`.
  It builds `RpgSim.Content` first, as a build-order-only reference.
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).

The first command-line argument is the world seed (default 1). The game
generates that world, runs its history and starts on the world map; L opens
the legends (`LegendsScreen`, which turns keys, mouse and typing into moves
of a `LegendsBrowser`; Tab there switches between entries and tales), N generates the next seed's world and Tab switches
to the hand-made demo tile map.
