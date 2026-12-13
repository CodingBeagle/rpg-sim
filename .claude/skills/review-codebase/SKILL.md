---
name: review-codebase
description: Use when asked to review the code, audit a module, or run a periodic quality review of rpg-sim. Reviews the whole codebase (or one area) for correctness against the design documents, determinism, world invariants, numeric safety, architecture and test quality, and reports evidence-backed findings without fixing them.
---

# Review the codebase

This review looks for what is wrong, not for what could be different. Its job
is to make the world generator and the history simulation as correct as
possible: the code does what the design documents say, the same seed always
gives the same history, and the world never reaches a state the rules forbid.

It reviews the **whole codebase**, or one area of it, not just a diff. A diff
review sees what changed; this one also finds bugs that were always there,
rules that drifted from the design, and interactions between phases that no
single pull request showed.

## The reviewer's stance

- **Impartial.** Judge the code against the written rules (CONTRIBUTING.md,
  the design documents, the decision log, the module READMEs) and against
  plain correctness. Not against your own taste. Who wrote the code, or how
  recently, does not matter.
- **Evidence or it is not a finding.** Every finding names a file and line,
  says which rule or invariant it breaks, and shows why: a failing test, a
  seed and month that reproduce it, or a short trace through the code. If you
  cannot show it, mark it **suspected** and say what would confirm it.
- **Verify before reporting.** Try to disprove each finding first. Read the
  callers, the tests and the decision log; a "bug" may be a recorded
  decision. Drop what does not survive.
- **No noise.** Do not report what the build already enforces
  (`.editorconfig`, analyzers, warnings as errors, `RPG0001`), personal style
  preferences, or speculative refactors. A short report with real findings
  beats a long one.
- **Report, do not fix.** The review changes no production code. Fixes are
  separate pull requests, and a fix that changes behaviour goes through
  [analyze-before-implementing](../analyze-before-implementing/SKILL.md).
  A design question you find is asked, not decided.

## Scope

Pick one, and say which in the report:

- **Full review:** every project under `src/` and `tests/`, plus the docs.
- **Area review:** one module or one topic (for example "the knowledge
  phase" or "determinism across the simulation").
- **Since last review:** everything changed since the commit named in the
  last report, plus the areas those changes interact with (callers, phases
  that read the same state).

## Steps

### 1. Load the rules

Read, before any code:

- [CONTRIBUTING.md](../../../CONTRIBUTING.md): module map, architecture
  rules, conventions, test rules.
- The [design documents](../../../docs/design/README.md), especially the
  history prototype specification in `game-design.md`,
  `history-simulation.md` (the monthly tick, determinism, events and
  causality) and `history-by-example.md` (what each phase does today).
- The [decision log](../../../docs/design/decision-log.md). A behaviour that
  matches a recorded decision is not a bug, even if it looks odd.
- The `README.md` of every project in scope, and `Data/Kinds/README.md`.

Write down the rules and numbers the code must honour (rates, caps,
salience values, the phase order, who may travel, succession order). These
are what you check the code against.

### 2. Run the checks

```sh
dotnet format --verify-no-changes && dotnet build && dotnet test
```

Record the result. A failure is the first finding. If `dotnet` is not
available, say so in the report and continue with the static review; do not
claim anything was run.

### 3. Read the code, lens by lens

Read each file in scope. Go through every lens below and note findings with
their evidence. The lenses are ordered by how much damage a miss does.

**Determinism.** The same seed and version must give a bit-identical history
on Linux and Windows.

- No `System.Random`, `Guid`, `DateTime`, `Environment.TickCount`,
  `string.GetHashCode` or `object.GetHashCode` feeding the simulation. Hashes
  use `StableHash`.
- Every random draw comes from a `SeededRandom` fork. Each system, settlement
  and figure forks its own stream (by name, or by id and month), so adding a
  roll in one place does not reshuffle others. Look for a stream that is
  shared where it should be forked, or a fork key that two things can share.
- No `Dictionary`, `HashSet` or `Distinct()` whose iteration order reaches
  the simulation's output. Sorting the result afterwards is fine.
- Comparators passed to `Sort` and `OrderBy` are total: equal keys must fall
  through to a unique tie-break (usually the id). `List.Sort` is not stable.
- Floating-point math uses only `+ - * /` and comparisons. `Math.Pow`, `Exp`,
  `Log`, `Sin`, `Sqrt` and friends are forbidden in simulation code by the
  design document, because they may differ in the last bit between platforms.
- No parallelism, no `async`, no static mutable state.
- Entities are processed in id order, and the phases in the order the design
  document gives.

**Correctness against the design.** For each rule written down in step 1,
find the code that implements it and check that it does exactly that: the
right numbers, the right order of fallbacks, the right edge cases (empty
settlement, last figure dies, no trade partners, a kind with no actions).
Note rules that are documented but not built, and behaviour that is built
but not documented.

**World invariants.** State the invariants the world model relies on, and
look for code paths that break them. For example:

- Ids are dense and in order; every id held anywhere refers to an entity
  that exists.
- A dead figure holds no seat, takes no decisions, is on no journey and is
  no settlement's resident. An abandoned settlement has no residents and no
  leader.
- Relationships are symmetric where they should be (partners, friends).
- A figure's home, journey destination and known places point at real
  settlements; a "go home" journey points at the current home.
- Populations, food and wealth never go negative or NaN.
- Events are only appended; each event's causes are earlier events; dates
  never go backwards.

Pay special attention to the order of phases within a month: something a
phase does (a death, an abandonment) must be seen correctly by the phases
after it in the same month.

**Numeric safety.** Division by zero, integer overflow (`int` population or
wealth times a rate), rounding that biases results, `double` equality
comparisons, probabilities outside [0, 1] passed to `Chance`, ranges whose
minimum can exceed the maximum, and off-by-one in inclusive/exclusive bounds
(`NextInt(min, maxExclusive)`, `YearRange`, `TraitRange`).

**State and caching.** Collections mutated while being iterated (figures
born or settlements founded during a loop over them). Cached views (such as
the sorted lists in `KnowledgeStore`) that are not invalidated by every
write. Shared mutable objects handed out through read-only properties.

**Kind data.** `KindLoader` rejects every invalid JSON value the simulation
could not handle, with a clear message; the bundled kinds pass; the data
README matches what the loader accepts.

**Architecture.** The layer rules in CONTRIBUTING.md hold, including the
ones no tool checks: the world model holds data and not rules, rendering
decides nothing about the world, one public type per file, namespaces match
folders.

**Tests.** Do the tests check the rule they are named after? Could a
plausible bug pass them? Are any slow, flaky, dependent on order, or running
long histories? Is an important rule untested? Name the missing test; see
[write-sim-tests](../write-sim-tests/SKILL.md) for how it should look.

**Docs drift.** Module READMEs, CONTRIBUTING.md and the design documents
that describe code which no longer behaves that way.

**Performance.** Anything that scales badly against the budget in the design
document (2,400 months in under 30 seconds with about 3,000 living figures):
whole-world scans inside per-figure loops, repeated allocation in hot loops,
routes recomputed every month. Report only with a reason to think it matters.

**Rendering and app.** Lower priority: crashes on empty or unusual worlds,
layout that breaks on long names, input edge cases.

### 4. Probe at runtime (optional, recommended for full reviews)

Static reading misses bugs that only appear over long runs. In a scratch
test project or a test you **do not commit**, run several seeds (for example
1 to 10) for 50 to 200 years and check the invariants from step 3 every
month. Also run the same seed twice and compare the event logs. Report the
seed and month of each violation, with the smallest reproduction you can
make. Delete the scratch code afterwards.

### 5. Write the report

Lead with a summary: scope, the commit reviewed, what was run, and the count
of findings by severity. Then each finding:

- **Title**, one line.
- **Severity:**
  - *Critical*: breaks determinism, crashes, or corrupts world state.
  - *Major*: behaviour contradicts the design documents or the decision
    log, or an invariant can be broken.
  - *Minor*: a real defect with small effect, such as an edge case that is
    unlikely but wrong, a misleading test or stale docs.
  - *Question*: the code and the design disagree, or the design is silent,
    and the maintainer must decide which is right.
- **Status:** *confirmed* (with a failing test, a reproduction or an
  unambiguous trace) or *suspected* (with what would confirm it).
- **Where:** `path:line`.
- **What and why:** the rule or invariant broken, the evidence, and the
  effect on a generated world.
- **Suggested fix:** one or two sentences. Not a patch.

End with what was not reviewed or not run, so the next review knows where to
start.
