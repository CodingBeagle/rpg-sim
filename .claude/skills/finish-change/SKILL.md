---
name: finish-change
description: Use when a change is implemented and before opening or updating a pull request. Checks scope, runs format, build and tests, keeps the docs and design documents in step, and writes the pull request description.
---

# Finish a change

Run this checklist before you open a pull request or push more work to one.
It turns "the code works" into "the change is ready to merge". The rules it
checks are in [CONTRIBUTING.md](../../../CONTRIBUTING.md); this is the order to
check them in.

## 1. Scope

- Read your own diff (`git diff main...`). Every change in it should serve the
  one purpose of this pull request.
- Move anything else out: an unrelated fix, a refactor the feature did not
  need, a rename. Mention it in the pull request as a follow-up instead.
- If the diff mixes a refactor with a feature, split it: refactor first, in
  its own pull request.
- If you made a design decision that was not agreed with the maintainer and
  was not banal, stop and ask (see
  [analyze-before-implementing](../analyze-before-implementing/SKILL.md)).

## 2. Format, build, test

```sh
dotnet format && dotnet build && dotnet test
```

- All three must pass. Fix the cause of a warning or a failing test; never
  silence an analyzer rule or skip a test to get green.
- When a test fails, re-run only the failing tests while you fix it, then the
  whole suite once at the end.
- If a snapshot test fails, decide whether the change to the world or history
  was intended. If it was, regenerate the snapshot (the steps are in
  `src/RpgSim.Simulation/README.md`), read the diff, and say in the pull
  request what changed and why. If it was not, you have a determinism bug: fix
  it.

## 3. Tests for the change

- New behaviour has at least one small, fast test that fails without the
  change. See [write-sim-tests](../write-sim-tests/SKILL.md) for simulation
  code.
- The suite is still fast. Do not add full-history runs or big snapshots.

## 4. Docs in step

Update every document the change made wrong, in this pull request:

- The `README.md` of each project you changed, when its purpose, contents or
  dependencies changed.
- [CONTRIBUTING.md](../../../CONTRIBUTING.md), when a rule or convention
  changed.
- The [design documents](../../../docs/design/README.md):
  - a row in the decision log for each design decision made for this change,
    with the date and the reason
  - the open question ticked, if the change answers one
  - the section that describes the behaviour (the prototype specification,
    the history simulation, the build order and its status)
  - [History generation by example](../../../docs/design/history-by-example.md),
    when the change alters a rule, a class or a method its examples and
    diagrams trace, or builds something it lists under "Not built yet"
  - [Balance](../../../docs/design/balance.md), when the change adds a kind
    of event or changes how often things happen: run
    `tools/balance-stats.cs` again, replace the table, and add a line to its
    change history
- Data READMEs, such as the one for kind JSON files, when the data format
  changed.

## 5. See it run

If the change shows on screen (map, legends viewer, rendering), run the app
and look at it. Take a screenshot for the pull request when it helps the
reviewer. If you cannot run it, say so in the pull request.

## 6. The pull request

Keep it small, and write the description for a reviewer who did not follow
the conversation:

- **Why:** the problem or the goal, in one or two sentences.
- **What changed:** the main pieces, grouped by project. Call out any
  snapshot diff, data format change or new dependency, with its reason.
- **Decisions:** design decisions made for this change, each linked to its
  decision log row.
- **How I checked it:** the commands you ran and what you looked at. Be
  honest about anything you could not check.
- **Follow-ups:** anything you noticed but left out of scope.
