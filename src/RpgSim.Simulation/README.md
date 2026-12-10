# RpgSim.Simulation

World generation and the history simulation. Given a seed, it builds the
world and runs it forward through history, writing the results into the world
model. See the design document, Pillar 2, "History prototype specification".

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
