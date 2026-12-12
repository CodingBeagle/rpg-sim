---
name: write-sim-tests
description: Use when writing or changing tests for world generation, the history simulation, the world model or kind data. Shows how to keep tests small, fast and deterministic, on tiny worlds and short history spans.
---

# Write simulation tests

The test suite must stay small and fast, so it is run often. A test proves one
rule, on the smallest world and the shortest history that show it. Test
conventions in general (naming, layout, xUnit v3) are in
[CONTRIBUTING.md](../../../CONTRIBUTING.md#tests).

## Pick the smallest kind of test

Prefer the first kind that can show the rule:

1. **A pure function or a single type.** Noise, hashing, a biome lookup, a
   date, a name generator. No world needed.
2. **One phase on a hand-built world.** Build a tiny `WorldState` (an 8×8
   region map, two settlements, the few figures the rule needs) and run one
   phase once. This is the default for history rules. See
   `tests/RpgSim.Simulation.Tests/History/FigurePhaseTests.cs`: its `NewWorld`,
   `AddFigure` and `Couple` helpers set up exactly the situation under test,
   with every other trait at a neutral 50.
3. **A short generated run.** Only for rules that need a real generated world,
   such as "first settlements are spread apart". Run as few months or years as
   the rule needs. Tests that read the same run share it through one `Lazy`
   field, as `HistorySimulationTests` does.

Never run the full history (200 years) in a test.

## Make the situation certain, not likely

- Set up the state that makes the rule fire, rather than running time until it
  happens by chance. To test succession, make a leader and move the date to
  their death; do not wait for one to die.
- When a rule has a chance, test it at the edges (a trait at 0 or 100, a
  chance forced to 0 or 1 through the setup) or test what it can and cannot
  produce, not a particular roll.
- Pass an explicit `SeededRandom` with a fixed seed. Never use
  `System.Random`, the clock or anything else that changes between runs.

## Assert on the rule, and on the record

- Assert the outcome the rule promises: who became leader, how much food was
  eaten, which settlement was founded.
- Assert the event it logged, including its causes, because the event log is
  the history. For example, a `BecameLeader` event cites the `FigureDied`
  event that caused it.
- One rule per test, named as a sentence that states it:
  `A_childless_leader_is_succeeded_by_the_surviving_partner`.

## Snapshots

There are two snapshot tests, both on seed 1: the generated region map, and
the first ten years of history. They catch accidental changes to determinism.
Do not add more, and never snapshot a full history. When a change to world
generation or history is intended, regenerate the snapshot (see
`src/RpgSim.Simulation/README.md`) and explain the diff in the pull request.

## Keep it fast

- A new test should run in milliseconds. If it takes more than a fraction of a
  second, shrink the world or the time span.
- Share expensive setup between tests with a static `Lazy`, and never mutate
  shared state.
- If a rule seems to need a long run to test, that is a sign it needs a
  smaller seam: ask whether the phase can be run on a hand-built world
  instead.
