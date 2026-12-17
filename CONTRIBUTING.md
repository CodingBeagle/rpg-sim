# Contributing

This guide is for every contributor, human or AI agent. It covers how the code
is organized, the rules that keep it that way, and how a change gets in.
The game's design (what we are building and why) lives in the
[design documents](docs/design/README.md) in `docs/design/`.

## Build, test, format

Everything runs from the repository root with the .NET SDK pinned in
`global.json`.

```sh
dotnet build                          # build everything; warnings are errors
dotnet test                           # run all tests
dotnet format                         # fix formatting and style
dotnet run --project src/RpgSim.DesktopGL
```

CI runs `dotnet build` and `dotnet test` on every pull request and push to
`main`, on Linux and Windows, and `dotnet format --verify-no-changes` on
Linux. A change is ready when all three
pass locally.

## Module map

| Project | Layer | May use MonoGame | Depends on |
| --- | --- | --- | --- |
| `src/RpgSim.World` | World model: plain data for the world | No | nothing |
| `src/RpgSim.Simulation` | World generation and history simulation | No | World |
| `src/RpgSim.Game` | Game layer: the rules of play | No | Simulation, World |
| `src/RpgSim.Rendering` | Renderer: draws the world model | Yes | World |
| `src/RpgSim.DesktopGL` | Platform and executable: window, loop, input | Yes | Game, Rendering, Simulation, World |
| `src/RpgSim.Content` | Build tool: MonoGame Content Builder | Yes | nothing |
| `tests/RpgSim.Architecture.Tests` | Checks the dependency rules | No | World, Simulation, Game |
| `tests/RpgSim.World.Tests` | Unit tests for the world model | No | World |
| `tests/RpgSim.Simulation.Tests` | Unit tests for generation and simulation | No | Simulation |
| `tests/RpgSim.Game.Tests` | Unit tests for the rules of play | No | Game |

Each project has a short `README.md` with its purpose and
dependencies. Read it before changing the project, and update it when the
purpose or dependencies change.

## Architecture rules

1. **MonoGame stays in the platform and rendering layers.** World data,
   world generation, simulation and gameplay never use MonoGame types, so they
   run headless, are easy to test, and would survive a framework swap.
   This is enforced: every project is framework-free unless its `.csproj` sets
   `<AllowMonoGame>true</AllowMonoGame>`, and a framework-free project that
   references MonoGame, even indirectly, fails to build (`RPG0001`, see
   `Directory.Build.targets`). Do not add that property to get around the
   error; move the code instead.
2. **Dependencies point one way.** Platform → Rendering → World, and
   Platform → Game → Simulation → World. The world model never references the layers that
   read or write it. The architecture tests check this.
3. **Deterministic by default.** Randomness takes an explicit seed or random
   source as a parameter; in simulation code that is always `SeededRandom`,
   never `System.Random` (see `src/RpgSim.Simulation/README.md`). No hidden
   global state, so any world or bug can be reproduced from a seed.
4. **Data, not tiles.** The world model holds what the world *is*; the
   renderer decides what it looks like.

## Code conventions

Most style rules are in `.editorconfig` and enforced by the build. The ones a
tool cannot check:

- **Readable over clever.** Plain names, small methods, obvious control flow.
  Optimize only where profiling shows a need, and say why in a comment.
- **Comments explain why**, not what. Add an XML doc comment (`///`) to public
  types and to members whose purpose is not obvious from the name.
- **One public type per file**, named after the type. Namespaces match folders.
- **Prefer `sealed` classes, `readonly` fields and records** for data that
  does not change.
- **No new NuGet package without a reason** in the pull request. Versions go in
  `Directory.Packages.props`, never in a `.csproj`.

## Tests

- Tests live in `tests/`, one project per module named `<Module>.Tests`, using
  xUnit v3.
- Name tests as sentences: `Generated_map_is_the_same_for_the_same_seed`.
- Test world data, generation and simulation rules with small, fast unit tests.
  Run history on very short spans (months or a few years), never the full
  history, and keep the suite lean.
- Seeded output may have a short snapshot test (for example the seed-1 world
  map, or ten years of history) to catch accidental changes to determinism.
  Do not add full-history snapshots.
- Check rendering by running the game.
- Agents writing simulation tests follow
  [write-sim-tests](.claude/skills/write-sim-tests/SKILL.md).

## Pull requests

- **Small and focused.** One purpose per pull request. Split refactors from
  features.
- **Describe why**, what changed, and how you checked it.
- **Keep docs in step.** Update the project README, this guide or the design
  document when the change makes them wrong.
- Branch from `main`; CI must pass before merging.

## Notes for AI agents

- Read this file, then the `README.md` of each project you touch.
- Before implementing a new feature or a change in behaviour, follow
  [analyze-before-implementing](.claude/skills/analyze-before-implementing/SKILL.md):
  trace the knock-on effects and ask the maintainer the design questions they
  raise, instead of deciding them yourself. Only banal choices are yours to
  make.
- Before opening or updating a pull request, follow
  [finish-change](.claude/skills/finish-change/SKILL.md).
- When asked to review the code, follow
  [review-codebase](.claude/skills/review-codebase/SKILL.md): it reviews the
  whole codebase or one area against these rules and the design documents,
  and reports evidence-backed findings without fixing them.
- Run `dotnet format`, `dotnet build` and `dotnet test` before you finish. Do
  not silence a warning or analyzer rule to get a green build; fix the cause,
  or explain in the pull request why a suppression is right.
- Stay inside the task. If you find something else worth changing, mention it
  instead of changing it.
