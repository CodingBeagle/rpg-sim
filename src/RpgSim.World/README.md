# RpgSim.World

The world model: plain data that describes the world, such as the tile map,
terrain, places and entities. World generation and the simulation write it;
the renderer and the game layer read it.

- **Depends on:** nothing but the .NET base library.
- **Must not reference:** MonoGame, `RpgSim.Rendering`, `RpgSim.DesktopGL`.
  The build fails if it does (see `Directory.Build.targets`).
- **Tests:** `tests/RpgSim.World.Tests`.

## Contents

- `TileMap`: a grid of tiles, each holding a `Terrain`. (0, 0) is the
  top-left tile.
- `Terrain`: what the ground of a tile is (grass, trees, sand, rock, snow,
  shallow and deep water and so on).
  It says nothing about how a tile looks; that is the renderer's job.
- `TileMapText`: reads and writes tile maps as text, one character per
  tile. Used for the demo map and in tests.
- `Local/WorldScale`, `Local/TilePosition`, `Local/SubRegionPosition`: the
  three scales of the world. Each region holds 8 × 8 sub-regions and each
  sub-region is one 64 × 64-tile local map. Positions count from the world's
  top-left corner, so local maps are windows onto one tile grid.
- `Local/SubRegionSurvey`: what a sub-region holds (biome and terrain shares,
  temperature, height), for hover boxes.
- `Regions/RegionMap`: the coarse world map that history is simulated on. Each
  `Region` stands for a few square kilometres and holds its elevation,
  temperature, rainfall and `Biome`. (0, 0) is the north-west corner.
- `Kinds/EntityKind`: a predefined kind of creature or people (human, orc,
  dragon): lifespan, adult age, strength, the range each personality `Trait`
  can roll in, the `Goal`s its members can have, the biomes it lives in, its
  name parts, the actions its members may take, how it travels
  (`KindTravel`, with its rest after a trip) and, for monsters, how grown
  members appear (`KindSpawning`). Kinds are data; `RpgSim.Simulation` loads
  them from JSON.
- `Sites/Site`: a place in one region; settlements and lairs share one id
  sequence (`SiteId`), and a region holds at most one site.
- `Sites/Settlement`: a village or town of one people: population, food,
  wealth, trade partners and what it knows. Its people are numbers, not
  individuals. Once abandoned it stays in the world, marked by the event
  that emptied it.
- `Sites/Lair`: a monster's den and its hoard (empty until raids fill it;
  a dead monster's hoard stays there).
  When the owner moves on it stays in the world, marked by the event that
  left it.
- `History/WorldState`: everything the world is at one moment: the map, the
  date, the ages (`WorldAge`), the sites, the figures and the `EventLog`.
- `History/GameDate`: the one clock that history and play share, counted in
  minutes on a regular calendar (12 months of 4 weeks of 7 days, a 24-hour
  day). History moves it a month at a time.
- `History/HistoryEvent` and its subtypes: the true, append-only record of
  what happened. Every event lists the earlier events that caused it.
  `HistoryText` turns events into sentences.
- `Figures/Figure`: a named individual (leaders, notables and their
  families): sex, kind, personality (`Personality`, the six trait values),
  birth, lifespan, home and two-sided `Relationship`s (parent, child,
  partner, friend), plus what changes as it acts: the region it is in, its
  gold, what it knows (`Knowledge`, see below), its decision log, when it
  last came home, the trip it is on (`Journey`: action, destination,
  goal region, route ahead, the decision that began it), its `Health`
  (healthy, wounded, badly wounded), the `Grudge`s it holds (against
  whom, for which `Harm`, the causing event, a strength) and the hunter it
  is `Following` in a hunting party, if any. Ordinary people
  stay as numbers in their settlement.
  `Sites/Settlement` lists its living figures (`Residents`) and its leader.
- `Decisions/DecisionLog`: each figure's monthly choices (`FigureDecision`
  subtypes such as `StayedHome`, and the `TravelDecision`s `Explored`,
  `TravelledToTrade`, `TravelledToSettle`, `TravelledHome`, `MovedLair`,
  `TravelledToRaid` and `TravelledToHunt`, which record
  the regions passed and settlements seen that month), with score, the two
  next-best options and the reasons. The same choice for the same reasons in
  consecutive months extends one entry's span; months on the road never
  merge. Events can cite a decision by `DecisionRef`, and
  a decision can list the events that caused it. `DecisionText` writes them
  as sentences.
- `Knowledge/`: what settlements and figures know. A `Fact` is an
  `EventFact` (points at the true event) or a `PlaceFact` (a settlement's
  location, population and wealth as last seen), with when it was learned,
  its `FactSource` and its hops. A `KnowledgeStore` holds a bounded number
  of facts, forgetting the least interesting first; pinned facts never go.
  `Settlement.Knowledge` holds 40 and `Figure.Knowledge` 15.
  `Settlement.Tales` is a second store of 10 for the great events its people
  keep telling for generations, as `TaleFact`s that drift: `TaleDrift` has
  the rules and `TaleText` writes a town's version; `TaleStages` says when a tale is recent, a
  legend (50 years) or a myth (200 years), and `WorldState.Tales` lists
  every event ever told as a tale. `KnowledgeText` writes the legends'
  "Knows of" lines.
- `Legends/WorldLegends`: the legends of a world after history has run: a
  `LegendEntry` for the world, each people, each creature kind (such as
  dragons), each settlement, each lair, each figure and each tale, with a
  description and a timeline of every event it took part in. Names in the
  text are `LinkedLine`s that link to other entries (`LegendRef`).
  `LegendsBrowser` is the reader's place in them (open entry, back, search,
  the `LegendsTab` shown, entries or tales, and the list's `Rows`, whose
  groups start collapsed),
  kept here so the viewer's behaviour is testable without a window.
  `HistoryText.Sentence` writes each event as such a linked sentence.
- `Regions/RegionMapText`: writes a region map's biomes as text, one
  character per region. Used for snapshot tests and for reading a world in a
  terminal or a pull request diff.
