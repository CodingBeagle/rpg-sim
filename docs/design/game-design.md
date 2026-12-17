# Game design

What the game is and why: vision, pillars, principles, roadmap and open questions. Decisions are in the [decision log](decision-log.md); how the history simulation works is in [History simulation](history-simulation.md).

## Vision

A 2D top-down RPG where you control one character in a procedurally generated world that already has hundreds of years of simulated history behind it. Nothing is scripted: every village, ruin, feud, hero and dragon exists because the simulation produced it.

**The player fantasy:** you arrive in a world that has its own past. You hear a rumor in a tavern about a dragon that burned a gold-rich village a century ago, you find the ruins, and you learn that an orc hero went hunting the beast and never came back. You can follow that thread, ignore it, or start writing your own chapter of the world's history.

**What makes it different:** the world is not a backdrop for the player. It is a living record of interdependent people and creatures who wanted things and acted on them. Exploration means uncovering that record, and the player's actions become part of it.

**Inspirations:** Dwarf Fortress (generated history and legends), classic top-down RPGs (exploration, loot, character), and immersive sims (systems that interact in ways the designer did not script).

## Design pillars

Every feature should strengthen at least one of three pillars. Each pillar feeds the next: world generation builds the stage, history fills it with a past, and exploration lets the player uncover that past and add to it.

**Goal:** a living, generated world with its own past, free to explore.

| Pillar | What it covers | Role |
| --- | --- | --- |
| World generation | Seeded, reproducible maps; biomes, caves, resources; sites for the first peoples | Builds the stage |
| Generated history | Centuries simulated; NPCs and monsters with goals; rumors and myths spread | Writes the past |
| Exploration and play | Villages, caves, monsters; loot with a traceable story; NPC relationships | Lets the player uncover it |

**Foundation:** custom engine, deterministic simulation, readable code.

A feature that serves none of the pillars needs a strong reason to exist.

## Pillar 1: Procedural world generation

World generation builds the physical stage that history plays out on. It runs once per new game, from a seed, and is deterministic: the same seed and version always produce the same world.

**Likely stages, in order** (to be refined):

1. **Terrain:** heightmap, continents, mountains, coastlines.
2. **Climate and water:** temperature, rainfall, rivers, lakes.
3. **Biomes:** forests, deserts, tundra, swamps, derived from climate and height.
4. **Underground:** cave networks, mineral and resource deposits.
5. **Life:** where species and peoples can live, and where creatures and monsters lair.
6. **Initial settlement:** founding sites for the first civilizations, which hand off to history generation.

**Built so far:** a 64×64 region map from three stages, terrain (`ElevationStage`), climate with temperature and rainfall but no rivers or lakes (`ClimateStage`) and biomes (`BiomeClassifier`), run by `RegionMapGenerator`. The first settlements are placed at the start of history (`SettlementPlacement`). Underground, resources and local tile maps are not started.

**Constraints we want from the start:**

- Seeded and reproducible, so bugs and interesting worlds can be shared by seed.
- Each stage is a separate, testable step with clear inputs and outputs, so stages can be swapped or tuned independently.
- Generation produces data, not tiles. The renderer turns world data into what the player sees, which keeps the world model independent of art.

## Pillar 2: Generated history

After the world is built, the simulation runs it forward for hundreds of years before the player arrives. Individual NPCs, creatures and groups pursue goals and live their lives, and their interactions become the world's history. That history is not flavor text: it leaves ruins, grudges, treasure, heirs and stories the player can find.

**Reference story.** This is the kind of chain the system should be able to produce without anyone scripting it:

1. A dragon is born and, driven by greed, roams in search of treasure.
2. It discovers a human village that has hoarded wealth through trade.
3. It attacks, destroys the village, and takes the gold as its hoard. The village becomes a ruin and its survivors scatter.
4. Survivors and travelers carry the story. Over decades it spreads and distorts into rumor and myth.
5. An ambitious orc adventurer hears the myth, seeks out the dragon, and kills it. The orc becomes a figure of legend, and the hoard has a new owner or lies unclaimed.

**What the example implies the simulation needs** (working assumptions, not decisions):

- **Entities with goals:** individuals and creatures that want things (wealth, safety, glory, revenge) and choose actions to get them.
- **Relationships:** who knows, loves, fears or hates whom; membership in families, villages and civilizations.
- **Events:** a durable record of what happened, who was involved, where and when.
- **Knowledge and rumor:** information that travels between entities, loses accuracy, and changes their behavior.
- **Consequences in the world:** events change places and objects (ruins, hoards, artifacts), so the player can find evidence of history.

### Decided: how history is made

History is pure simulation. Nothing is templated or scripted: every story, including the dragon and the orc, happens only because entities acted on their own traits, goals and surroundings.

- **Entity kinds are predefined data** (creatures, humanoids, spirits and so on). Each kind defines its behavioural traits and the goals it can have, for example a dragon's greed and territoriality.
- **Each individual is generated:** it is born at a place and time, with its own personality and goals rolled within its kind's ranges.
- **Behaviour comes from three inputs:** where the entity is, its kind's traits, and its own personality and goals. An aggressive, destructive dragon born near a village will seek that village out; a timid one may not.
- **The event log is the record of history.** Rumors, legends and myths are knowledge carried by simulated entities, not text written by a generator.

### Decided: the simulation runs on a coarse region grid

History runs on a coarse grid of regions, each standing for a few square kilometres and holding terrain, biome, resources and the sites in it. Entities move between regions and events resolve per region. Detailed tile maps are generated on demand from the seed plus a region's data and history, so a burned village appears as ruins when the player arrives. How the player moves between local maps (seamless streaming or separate areas) is still open and does not affect history generation.

The first prototype is scoped deliberately small and grown step by step.

### History prototype specification

The first prototype turns a seed into a 64×64-region world with 200 years of simulated history, and a viewer to read it. It has no player and no local maps. Agreed 2026-12-10.

| Area | Prototype decision |
| --- | --- |
| Definition of done | Headless run: seed → world + full event log, plus a way to read it |
| Viewing | Debug legends viewer in the app: biome-coloured region map with sites and figures; click a figure or site to read its timeline. Plain-text log export |
| Success test | In most seeds, at least one causal chain of 3+ steps that nobody coded as a chain (raid → survivors flee → a survivor's child takes revenge) |
| World size | 64×64 regions, grown later |
| Terrain | Noise heightmap → ocean, land, mountains; temperature from latitude and height; simple rainfall; biome lookup. No rivers, erosion or caves yet |
| Resources | Food and wealth only, as numbers per region and settlement |
| Entity kinds | Humans, orcs (peoples) and dragons (monster, very rare: one at the start, then a 20% chance every 50 years). Wild animals are only a food number |
| Fidelity | Tiered. Settlements hold population counts. Figures are leaders, monsters, adventurers and anyone promoted by a notable event |
| Life cycle | Figures are born, age and die; peoples produce new figures from their population. Dragons do not breed: they appear rarely in remote suitable regions and live for centuries |
| Personality | Six traits on 0–100: aggression, greed, courage, ambition, sociability, loyalty. Each kind sets the range |
| Goals | Survive (eat, flee), gain wealth, gain glory, protect home, take revenge. Each kind lists the goals it can have |
| Decisions | Utility AI: each month every possible action is scored from personality, goals and knowledge, and the best is picked with some randomness. Scores are logged so every choice can be explained |
| Knowledge | Entities know only what they have seen or been told. A dragon attacks a village only once it knows it exists |
| Settlements | Population, food, wealth. Grow on food surplus, starve on deficit, found a new settlement nearby when crowded. No buildings |
| Civilizations | Each settlement belongs to a people. No diplomacy, wars or borders yet; conflict comes from individuals and raids |
| Economy | Abstract food and wealth; neighbouring settlements trade, raising both sides' wealth. No item types yet |
| Conflict | Abstract strength plus dice; outcomes are killed, wounded, fled or looted. A monster against a village is a settlement-level battle |
| Rumors | Witnesses learn of events. Knowledge spreads between settlements along trade and travel, and between figures who meet. Retellings can lose detail or exaggerate numbers |
| Time | One monthly tick for everything; 500 years: a 300-year Age of Legends with only dragons, then 200 years with the peoples (changed from 200 years on 2026-12-13) |
| Budget | Under 30 seconds for the whole run |
| Determinism | Strict: same seed and version give an identical history, checked by a short seed-1 snapshot test. The simulation loop is single-threaded |
| Kind definitions | JSON data files from day one, loaded by the framework-free simulation |
| After the player arrives | Not in the prototype, but nothing may assume history ends |
| Setting | Predefined classic kinds with generated individuals and names. Whether magic, gods or religion belong in the long-term vision is open |

**Build order.** The prototype lands as small pull requests, each ending in something that runs or is tested. The table above is the target; until step 12 is done, parts of it (conflict, distorted rumours, figures meeting, the text export) are not built yet.

1. Simulation project, deterministic random numbers and noise. *Done.*
2. Region world model and terrain, climate and biome generation. *Done.*
3. Region map view in the app. *Done.*
4. Entity kind definitions as JSON, with a loader. *Done.*
5. History clock, event log and settlements (placement, growth, founding, trade), with a determinism snapshot test. *Done.*
6. Figures: birth, ageing, death, personality, names. *Done.*
7. Utility AI with logged reasons, and travel between regions. *Done.*
8. Knowledge and rumors. *Done (no distortion, as decided).*
9. Ages, dragons, raids and combat. *Done: ages, dragons, lairs, raids, wounds, ruins and generic grudges.*
10. Adventurers: glory, monster hunting, revenge, promotion of survivors.
11. Legends viewer (click a site or figure, read its timeline) and text export. *Viewer done early, as a searchable wiki; text export and sites on the map not yet.*
12. Performance pass against the 30-second budget.

How the history simulation works in detail (data model, monthly tick, decisions, rumors, conflict, causality): [History simulation](history-simulation.md). How the built parts work today, traced through the code with examples and diagrams: [History generation by example](history-by-example.md).

**Questions to scope together.** The maintainer wants to define this pillar jointly, so these are left open on purpose:

- [x] **Scale:** how many years, how many individually simulated entities, and how many as aggregate populations?
- [x] **Fidelity:** which entities get full goal-driven simulation (named heroes, monsters, rulers) and which are statistical (ordinary villagers)?
- [x] **Time step:** does history run in years, seasons or days? Does resolution change once the player arrives?
- [x] **Goals and decisions:** what goal types exist at first, and how does an entity choose between them (utility scores, rules, planners)?
- [x] **Rumors and myths:** how does information spread, how does it distort, and how does the player encounter it (dialogue, books, songs, maps)?
- [x] **Civilizations:** which peoples exist, and what do they do at a group level (trade, war, diplomacy, migration, religion)?
- [x] **Continuity:** does history keep simulating while the player plays, and at what detail far from the player?
- [x] **Generation budget:** how long may world plus history generation take on a typical machine, for example 30 seconds or 5 minutes?
- [x] **First slice:** what is the smallest history sim that would already feel alive, for example one civilization, one monster type and rumors?

## Pillar 3: Exploration and play

The player experiences the simulation by exploring it. Every activity below should draw on generated world and history data rather than hand-authored content wherever possible.

| Area | What the player does | Ties to the simulation |
| --- | --- | --- |
| Villages and towns | Trade, rest, hear rumors, take on tasks | Founded, grown or ruined by history; residents have memories and relationships |
| Civilizations | Travel between cultures, cross borders, get caught in conflicts | Shaped by generated wars, alliances and migrations |
| Caves and dungeons | Explore underground, find resources and danger | Lairs, lost mines and tombs placed by world gen and history |
| Monsters and evil creatures | Avoid, fight or hunt them | Creatures with their own goals and histories, such as the dragon and its hoard |
| Loot and epic loot | Find gear, treasure and legendary artifacts | Epic items are historical: forged, owned, lost and fought over by named entities |
| NPC relationships | Befriend, recruit, betray or romance NPCs | NPCs remember the player and act on what they hear about them |

**Ground facts:** turns, time, death and the three scales the world is travelled at are in [Play: ground facts](play.md).

**Design direction:** the most memorable loot and encounters should have a traceable story. A legendary sword should be able to answer *who made me, who carried me, and where was I lost?*

## Engineering principles

There is no deadline, so quality wins over speed. The codebase must be easy for both humans and AI agents to navigate, understand and change safely.

1. **Readable over clever.** Plain names, small functions, obvious control flow. Optimize only where profiling shows a need, and comment why.
2. **Clear module boundaries.** Platform, rendering, world data, simulation and game logic live in separate modules with narrow interfaces. A contributor should be able to work in one without reading the others.
3. **The framework stays behind a thin, encapsulated layer.** Only the platform and renderer modules call the framework's APIs (MonoGame). World generation, history simulation and gameplay never reference the framework, so they run headless, can be tested and profiled without a window or GPU, and would survive a framework swap.
4. **Deterministic by default.** Seeded randomness passed explicitly, no hidden global state, so any world or bug can be reproduced from a seed.
5. **Data-driven content.** Creature types, items, biomes and similar definitions live in data files, not code, so they can be added without touching engine code.
6. **Tests where they pay.** Small, fast unit tests for generation and simulation rules on short history spans; short seeded snapshot tests to catch determinism changes, never full-history ones; the renderer is checked by running it.
7. **Automated hygiene.** One-command build, an enforced formatter and linter, and CI on every pull request.
8. **Docs live next to code.** Each module has a short README stating its purpose, its public interface and its dependencies. Design and architecture decisions are recorded in the [decision log](decision-log.md), with their dates and reasons.
9. **AI-friendly by design.** A contributor guide and an agent instructions file (such as `CLAUDE.md` or `AGENTS.md`) describe conventions, the module map and how to run and test, so an agent can start work without tribal knowledge.
10. **Small, reviewable changes.** Work lands through focused pull requests with a clear description.

## Technical architecture

The engine is split into modules with one-way dependencies: world model, simulation, game layer, renderer and platform. The module map and the rules that enforce it are in [CONTRIBUTING.md](../../CONTRIBUTING.md#module-map).

The simulation writes to the world model and the renderer only reads from it, so world generation and history can run and be tested without a window. Nothing below the game layer knows the game layer exists. Only the platform and renderer touch framework APIs; the world model, simulation and game layer are plain code that reach input, time and drawing through the engine's own interfaces.

**Language and framework:** C# on .NET 11 with MonoGame (DesktopGL), using MonoGame's code-based Content Builder. See the [decision log](decision-log.md).

## Milestone roadmap

Milestone 1 is an engine vertical slice with no gameplay. Each milestone ends in something that runs, and there are no dates because there is no deadline.

| Milestone | What it delivers | Done when | Status |
| --- | --- | --- | --- |
| M0 · Foundations | Language chosen; repo, build, formatter, linter, CI, contributor and agent guide | A fresh clone builds and passes CI with one command | Done |
| M1 · Engine vertical slice | A window that loads a basic tile map and renders its tiles. No gameplay | A hand-made test map renders correctly and map loading is unit tested | Done |
| M2 · Character in the world | One controllable character walking turn by turn on generated, seamless local maps, with a clock | The player can walk across region borders in a generated world | In progress: calendar, local terrain, map browser and walking built; rest, fast travel and debug teleport next (see [Play](play.md)) |
| M3 · World generation v1 | Seeded terrain, climate, biomes and caves turned into walkable maps | The same seed always produces the same world | Region map done; local maps not started |
| M4 · History v1 | The smallest history sim that feels alive (the history prototype in Pillar 2) | Generated events leave traces the player can find in the world | In progress, current focus |
| M5 · Exploration v1 | Villages, NPCs, rumors, monsters and loot drawn from generated history | A player can follow a rumor to its source | Proposed |

M0 and M1 are done. World building and history generation came first, so the history prototype was built before the player character; with the play ground facts agreed (2026-12-16), M2 is next. The rest is a proposed order and will be reshaped as the design matures.

## Open questions

History-generation questions are listed under Pillar 2. The rest are here, roughly in the order they need answers.

**Engine and tooling**

- [x] **Language and framework.** Decided: C# with MonoGame (see the decision log).
- [x] **How much "from scratch"?** Decided: MonoGame handles windowing, input and sprite drawing; everything above it is our own.
- [ ] **Target platforms.** Windows only at first, or Windows, macOS and Linux from day one?
- [ ] **Tile map format.** A simple custom format, or an existing editor format such as Tiled for hand-made test maps?

**Game and presentation**

- [ ] **Art style.** Sprites at 16 × 16 pixels are decided (see [Play: ground facts](play.md)); the art style itself is open, with placeholder art until then.
- [x] **World shape.** Decided: an overworld, sub-region maps and seamlessly stitched local maps, with fast travel on the overworld (see [Play: ground facts](play.md)).
- [x] **Time and turns.** Decided: turn-based, a traditional roguelike; each step passes a fixed time on a 24-hour clock (see [Play: ground facts](play.md)).
- [ ] **Combat.** Action combat, tactical turns, or something lighter?
- [ ] **Player character.** Created by the player, or born into the generated world with a family and history?
- [x] **Death.** Decided: permadeath and no saves for now; more forgiving modes with saving may come later.

**Project**

- [ ] **Working title.** "Adventure Game" is a placeholder.
- [ ] **License and openness.** Private, source-available, or open source?

## Glossary

| Term | Meaning |
| --- | --- |
| World generation | Building the physical world from a seed: terrain, climate, biomes, caves, resources |
| History generation | Running the world forward for centuries before play, producing events and consequences |
| Entity | Anything with identity in the simulation: a person, creature, group or civilization |
| Event | A recorded happening with participants, place and time |
| Rumor / myth | Knowledge of an event carried between entities, possibly distorted over time |
| Vertical slice | A thin piece of working software that goes through every layer it needs, end to end |
