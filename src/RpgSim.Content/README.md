# RpgSim.Content

The MonoGame Content Builder: a small console app that compiles source assets
in `Assets/` into `.xnb` files. It is a build tool, not part of the game.
Game projects run it at build time through `BuildContent.targets`.

- To add an asset: put the file under `Assets/` and add a rule for it in
  `Builder/Builder.cs`.
- Current assets: `Textures/terrain.png` (the terrain tileset, 16x16 placeholder tiles in
  `Terrain` order, as `TileMapRenderer` maps them),
  `Fonts/*.spritefont` (Body, BodyBold and Title, built from the Inter font
  files next to them; Inter is under the SIL Open Font License, see
  `Fonts/OFL.txt`) and `Maps/demo.txt` (the demo map, copied as plain text; the characters
  are listed in `RpgSim.World/TileMapText.cs`).
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).
