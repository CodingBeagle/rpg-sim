# RpgSim.Game

The game layer: the rules of play. Plain C#, no MonoGame, so every rule runs
headless and can be tested. The platform (`RpgSim.DesktopGL`) turns keys into
calls here and asks the renderer to draw the result.

- **Depends on:** `RpgSim.Simulation` (the terrain of local maps) and
  `RpgSim.World`.
- **Allowed to use MonoGame:** no.

## Contents

- `Adventure`: one character walking the world. It holds the character's
  tile and the clock. Play is turn-based: each step passes
  `Adventure.MinutesPerStep` (1 minute), in any of eight `Direction`s; a
  blocked step takes no time. History stays frozen while the clock runs.
- `Passability`: what can be walked on. Trees, rock and deep water block.
- `Daylight`: the `DayPhase` of a time (dawn 05–07, morning 07–11, noon
  11–13, afternoon 13–17, evening 17–21, night 21–05) and how dark it is.
- `LocalMapCache`: the 3 × 3 local maps around the character, generated as
  the character moves, so neighbouring maps join with no visible switch.

The ground facts of play these follow are in
[docs/design/play.md](../../docs/design/play.md).
