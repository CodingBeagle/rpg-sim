# Play: ground facts

The fundamentals of how the game is played: turns, time, death and how the
player moves through the world. They were agreed on 2026-12-16 before any
gameplay code was written, and every gameplay feature builds on them. Each
one has a row in the [decision log](decision-log.md).

## The kind of game

- **A traditional roguelike.** Movement is turn-based on a tile grid: nothing
  happens until the player acts, and every step moves one tile. Monsters and
  people on the map act in turn after the player.
- **Permadeath.** When the character dies, the game is over. There are no
  saves for now; more forgiving modes with saving may come later.

## Time

- **Every action costs time.** As in Caves of Qud, each step on a local map
  passes a fixed amount of time: **1 minute** to start with, tuned as the game
  grows.
- **A 24-hour clock and a regular calendar.** The world counts minutes,
  hours, days, weeks, months and years. The calendar has the real-world
  structure but is regular: **12 months of 4 weeks of 7 days**, so a year has
  336 days and weeks always line up with months. There are no leap years.
- **Day and night.** The time of day follows the sun of the world: morning,
  noon, afternoon, evening and night. Sunrise and sunset are fixed to start
  with; they may move with the seasons later.
- **Resting.** The player can make camp and sleep or rest to let time pass.
- **One calendar for everything.** The history simulation and the game read
  the same date type, which counts down to the minute. The simulation still
  ticks monthly.
- **History is frozen while you play, for now.** The clock runs, but the
  history simulation does not advance. Later, a monthly simulation tick can run
  when the month changes.

## The world at three scales

The world is seen and travelled at three levels of detail. Each level is a
finer procedurally generated version of the one above it.

| Level | What it is | Size |
| --- | --- | --- |
| Overworld | The region map that world generation and history already use | 64 × 64 regions |
| Sub-region map | One region in more detail | 8 × 8 sub-regions per region |
| Local map | One sub-region, tile by tile; where the character walks | 64 × 64 tiles per sub-region |

At one minute a step, a local map takes about an hour to cross, a region
about 8 hours and the whole world about three weeks of walking.

- **Browsing the levels.** On the overworld and on a sub-region map, hovering
  over a cell shows a box with what it holds: its biome or biomes, the
  temperature to expect and, where known, its towns and peoples. Clicking
  zooms into that cell's map. Escape goes back out one level. On a local map
  the player, for now, picks the tile to start on.
- **Seamless local maps.** Neighbouring local maps stitch together, so the
  player crosses the world by walking from one to the next. Every level is
  generated from noise sampled in world coordinates rather than per map, so
  edges match by construction, and a region can blend into its neighbours'
  biomes near its borders. The 3 × 3 local maps around the player stay loaded,
  so no switch between maps is ever visible. Features that cross borders,
  such as rivers and roads, come later.
- **Fast travel.** The player can also travel on the overworld map, with hours
  passing for each step, so that long journeys do not take weeks of
  keypresses.
- **Spoilers.** Hover boxes always show geography. Towns, ruins and lairs
  show only in debug mode for now; later the normal view will show what the
  character knows.

## The first playable slice

Agreed on 2026-12-16 for the first gameplay pull requests, and meant to grow.

- **Sprites at 16 × 16 pixels.** The game is drawn with sprites, not glyphs.
  The art is placeholder until an art style is chosen.
- **Sites at finer scales.** Each town, ruin and lair is placed in a seeded
  sub-region of its region, named in that sub-region's hover box, and drawn on
  its local map as a simple footprint: a cluster of houses, broken walls or a
  cave mouth. Nothing can be entered yet.
- **Local tiles.** Each biome mixes a few ground tiles (grass, tall grass,
  trees, bushes, sand, rock, snow, ice, shallow and deep water). Trees, rock
  and deep water block movement; ocean regions are deep water.
- **Flat local maps.** Local maps have no height for now; mountain regions are
  only rich in rock.
- **Where the code lives.** Sub-region and local map generation is part of
  world generation, in `RpgSim.Simulation`. The player, turns and the clock
  live in a new framework-free game layer, `RpgSim.Game`.

## Walking

Built with the first walking pull request; the details were chosen while
building and are easy to change.

- **Eight directions, one minute each.** Diagonal steps cost the same as
  straight ones. A step into a blocked tile takes no time.
- **Keys.** Arrows, WASD or the numpad; Q, E, Z and C step diagonally. Holding
  a key keeps walking, about 8 steps a second after a short pause.
- **Starting.** Clicking a walkable tile on a local map in the map browser
  starts play there, at 08:00 on the first day after history ends. Escape goes
  back to the browser.
- **Day phases.** Dawn 05–07, morning 07–11, noon 11–13, afternoon 13–17,
  evening 17–21, night 21–05. The screen darkens at night and fades through
  dawn and evening.
- **Screen.** The camera follows the character, the 3 × 3 local maps around it
  are kept loaded, and a status line shows the date, time, day phase, region
  and its biome.

## Long-term direction

These are not built in the first slice, but the first slice must not close
the door on them.

- **Generated towns and ruins.** Towns and ruins get procedurally generated
  layouts that follow from the town itself (its size, people and history),
  and a ruin follows from the layout its town had.
- **Buildings can be entered.** Inside a town, the player can walk into its
  buildings.
- **A z-layer on local maps.** Local maps get depth: they reflect the height
  of their parent region, the player can dig down into the earth, and mines
  and caves can be entered through openings in mountainsides.

## Debug mode

A debug mode opens the overworld and lets the developer teleport the
character to any region or to exact coordinates, and shows every site in the
hover boxes. It is a tool for inspecting the world, not part of play.

## Still open

- How the player enters the world: the new-game flow, choosing a seed,
  creating a character and choosing where to start.
- Who the player character is: created by the player, or born into the world
  with a family.
- Combat and the core loop.
