# RpgSim.Simulation

World generation and the history simulation. Given a seed, it builds the
world and runs it forward through history, writing the results into the world
model. See the history prototype specification in
[Game design](../../docs/design/game-design.md#history-prototype-specification).

- **Depends on:** `RpgSim.World` and the .NET base library.
- **Must not reference:** MonoGame, `RpgSim.Rendering`, `RpgSim.DesktopGL`.
  The build fails if it does (see `Directory.Build.targets`).
- **Tests:** `tests/RpgSim.Simulation.Tests`.

## Rules for this module

- **All randomness comes from `SeededRandom`.** Never use `System.Random`,
  `Guid.NewGuid`, the clock or `string.GetHashCode` in simulation code:
  they differ between runs or .NET versions. Use `StableHash` for hashing.
- **Fork, don't share.** Each system takes its own stream with
  `SeededRandom.Fork("name")`, so a change in one system does not reshuffle
  the random numbers of all the others.
- **Single-threaded.** The same seed and version must give an identical
  world and history, and parallel loops would make the order of random draws
  depend on timing.

## Contents

- `Randomness/SeededRandom`: the seeded random number generator
  (xoshiro256**), with named and numbered forks.
- `Randomness/StableHash`: hashes that never change between runs, for
  strings and for combining numbers.
- `Noise/ValueNoise`: smooth 2D noise and layered (fractal) noise, the base
  for terrain and climate generation.
- `WorldGeneration/RegionMapGenerator`: builds the region map from a seed and
  `WorldGenSettings` by running three stages in order, each its own class:
  `ElevationStage` (continents in an ocean), `ClimateStage` (temperature
  from latitude and height, rainfall from noise and distance to the sea) and
  `BiomeClassifier`.
- `WorldGeneration/Local/TerrainField`: the ground of any tile in the world,
  computed on demand from the seed and the region map. Region values blend
  smoothly between region centres, noise in world tile coordinates adds
  detail, and each tile is classified with `BiomeClassifier`, then given a
  terrain by its biome. Because every tile depends only on its position,
  neighbouring local maps join seamlessly. `LocalMapGenerator` cuts one
  sub-region's 64 × 64 map out of it; `SubRegionSurveyor` samples a
  sub-region for its hover box.

- `Kinds/KindLoader` and `Kinds/KindCatalog`: load and look up the entity
  kinds defined in `Data/Kinds/*.json` (one file per kind; the format and its
  rules are in `Data/Kinds/README.md`). The JSON files are copied next to
  every program that references this project.

- `History/HistorySimulation`: runs history through its ages. `Begin`
  generates the world, begins the Age of Legends and lets the first dragons
  appear; when the Age of Legends ends (at once, with the default settings)
  the Age of Peoples begins and each people founds its first settlements.
  `AdvanceMonth` checks for that and for new monsters, then runs one month
  through the phases in a fixed order (`SettlementPhase`, `FigurePhase`,
  `DecisionPhase`, then `KnowledgePhase`);
  `Run` does the whole history. The full plan is in
  [History simulation](../../docs/design/history-simulation.md), and
  [History generation by example](../../docs/design/history-by-example.md)
  walks through what each phase does today, with diagrams.
- `History/SettlementPhase`: each month every settlement harvests and eats
  (`RegionFood`), grows or starves, earns from crafts and trade, and
  sometimes sends settlers to found a new settlement
  (`SettlementPlacement`, `SettlementFounding`). Each settlement rolls its
  dice from its own stream (its id and the month), so one settlement's fate
  never depends on another being added.

- `History/MonsterSpawning`: legendary monsters such as dragons. They do
  not breed: a grown one appears in a free habitat region away from other
  lairs (some in year 1, more as the kind's `spawning` data allows) and
  makes its lair there (`MakeLair`, also used when it moves).

- `History/FigurePhase`: named figures. Each month figures die of old age,
  heal one wound step every 6 months, and leave abandoned settlements (to a trade partner, or homeless);
  settlements without a leader fill the seat (the last leader's eldest adult
  child, else the surviving partner, else the most ambitious and loyal
  figure, else someone who rises from the people); and settlements short of
  notables see one rise now and then. Each year figures make friends, pair
  up (male and female only, at a rate set by their sociability) and have
  children. `FigureCreation` rolls new figures' sex, name, lifespan and
  personality; children inherit their parents' average traits.

- `Decisions/DecisionPhase`: every month each living adult figure scores
  the options its kind's actions offer (`FigureAction` subclasses, listed in
  `ActionCatalog`, allowed per kind in its JSON), picks the best with a small
  random nudge, records the typed decision with its reasons in the figure's
  decision log, and carries out one month of it. `GoalWeights` turns
  personality into how much the figure wants each goal. An option's score
  is its goal contributions times its `ScoreFactor`s (distance, family at
  home, just back from a trip), plus a commitment bonus for carrying on the
  current trip. Actions: `StayHomeAction` (`rest`), and the `TravelAction`s
  `ExploreAction`, `VisitAction` (trade, paying the figure and its home),
  `MoveHomeAction`, `GoHomeAction` (to a settlement or a lair) and
  `MoveLairAction` (a restless monster flies off to make a new lair) and
  `RaidAction` (a monster attacks a settlement it knows of) and
  `HuntAction` (a party sets out to kill a monster in a known lair).
  `Trips` holds the rules they share:
  who may travel (not leaders, not the old), what holds a figure back, which
  settlements it knows of and what it sees on the way. To add an action:
  write a `FigureAction` subclass (a `TravelAction` if it moves the figure)
  and its `FigureDecision` record (in `RpgSim.World/Decisions`, with a
  sentence in `DecisionText`), add it to `ActionCatalog`, and list its id in
  the kinds that may take it.

- `Knowledge/KnowledgePhase`: news. The settlements where the month's
  events happened learn them first-hand (and of the places involved; trade
  partners are pinned), then every settlement passes its 2 most interesting
  new facts to each trade partner, one link a month, and figures at home
  swap one with their settlement. `Salience` says how interesting each kind
  of event is. `Gossip` tells news between two holders (travellers swap two
  each way on arrival). `Beliefs` is what a figure's decisions may use: the
  settlements it knows of and does not believe abandoned. Only settlements
  witness events. Monsters in their lairs see the settlements within 3
  regions (`WatchFromLairs`), and travellers learn of lairs they pass
  (`Beliefs.SeesLair`). Last, `Tales` turns news of 85 salience or more
  into tales each settlement keeps telling, apart from its news; tales go
  to each trade partner once a year, and an abandoned settlement's tales go
  to its first standing partner. Each retelling grows a tale's numbers by a
  random factor; that is the only randomness in the phase.

- `Conflict/Combat`, `Conflict/Raids` and `Conflict/Grudges`: abstract
  fighting. `Combat` gives strengths and the win chance; `Raids.Resolve`
  plays a raid out from one roll (looted, burned, repelled or the raider
  slain), kills people and named figures, moves gold to the hoard and
  leaves a town below 10 people in ruins. `Grudges` is generic: any system
  reports a harm (`Harmed`, or `Killed` for a death) and the holder's
  personality sets the strength; nothing in it knows who did the harm.
  `Hunts` plays out a hunting party's attack on a monster in its lair:
  party strength, one roll, deaths, the hoard share and the monster's
  grudge against the hunter.

- `Travel/TravelMap`: routes between regions. Walkers keep to land and go
  around the sea (shortest in steps, keeping close to the straight line);
  fliers go straight. Built once per map.

## Changing world generation

`tests/RpgSim.Simulation.Tests/WorldGeneration/Snapshots/seed-1-prototype.txt`
holds the seed-1 world as text. Any change to generation, intended or not,
fails that test. If it was intended, regenerate the file (write
`RegionMapText.Format(RegionMapGenerator.Generate(1, WorldGenSettings.Prototype))`
to it) and check the map diff in the pull request.

`tests/RpgSim.Simulation.Tests/WorldGeneration/Snapshots/seed-1-local-map.txt`
does the same for one seed-1 local map (see `TerrainFieldTests` for which one
and `TileMapText` for the characters).

`tests/RpgSim.Simulation.Tests/History/Snapshots/seed-1-ten-years.txt`
does the same for history: it is the seed-1 event log for the first ten
years, from `HistoryText.DescribeAll(HistorySimulation.Run(1,
WorldGenSettings.Prototype, new HistorySettings(Years: 10),
KindLoader.LoadBundled()))`. Keep history tests short: test rules on tiny
hand-built worlds over a few months or years, not whole histories.
