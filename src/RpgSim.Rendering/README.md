# RpgSim.Rendering

The renderer: turns world data into pixels with MonoGame (tile maps, sprites,
camera). It reads the world model and never changes it.

- **Depends on:** MonoGame, `RpgSim.World`.
- **Must not reference:** `RpgSim.DesktopGL`. The renderer gets its
  `GraphicsDevice` and content from the host; it does not own the window or
  the game loop.
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).

## Contents

- `TileMapRenderer`: draws the visible part of a `TileMap`. It decides which
  tileset tile shows each `Terrain`.
- `Tileset`: a texture cut into equal square tiles.
- `RegionMapRenderer`: draws a `RegionMap` as a world map, one flat square
  of `RegionSize` world pixels per region. A debug view for reading generated
  worlds.
- `BiomeColors`: one colour per biome, darker for deep sea and lighter for
  high land.
- `TerrainOverview` and `TerrainColors`: a small picture of sampled terrain,
  one pixel per sample in one flat colour per terrain, stretched over a larger
  area. Draws a region's sub-region map.
- `MapOverlay`: grid lines, the outline of the cell under the mouse, and the
  hover box that describes it.
- `GridCulling`: which cells of a tile or region grid are on screen, shared by
  both renderers.
- `Legends/LegendsView`: draws the legends viewer (two tabs, entries and
  tales, over a searchable list, and the open entry's description and history with clickable
  names) and says what a click at a point means. `LinkedTextLayout`
  word-wraps text with links; `LegendsFonts` are the fonts it uses.
- `Camera2D`: what part of the world is on screen, and how far zoomed in.
  `ScreenToWorld` turns a mouse position into a world position.
  Positions are in world pixels; one map tile is `Tileset.TileSize` world
  pixels wide.
