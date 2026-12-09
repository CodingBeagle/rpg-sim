# RpgSim.World

The world model: plain data that describes the world, such as the tile map,
terrain, places and entities. World generation and the simulation write it;
the renderer and the game layer read it.

- **Depends on:** nothing but the .NET base library.
- **Must not reference:** MonoGame, `RpgSim.Rendering`, `RpgSim.DesktopGL`.
  The build fails if it does (see `Directory.Build.targets`).
- **Tests:** add `tests/RpgSim.World.Tests` when the first code lands.

Empty for now. The tile map arrives in the next milestone 1 change.
