---
name: analyze-before-implementing
description: Use before writing any code for a new feature or a change in behaviour (world generation, history simulation, world model, rendering, app). Traces the knock-on effects of the request and asks the maintainer the design questions they raise, with recommendations, instead of deciding them silently.
---

# Analyze before implementing

A request that looks small often has consequences the requester has not
spelled out. "Let people die" also asks: who takes a dead leader's seat, what
happens to their partner and children, what do the rumours about them say?
Those are **design decisions**, and they belong to the maintainer.

**The central rule: do not make assumptions or automatic decisions about
knock-on effects. Ask.** Decide something yourself only when it is banal: one
obvious answer that the maintainer would not care about, such as a field name
or which file a helper lives in. When in doubt, it is not banal.

## When to use it

Use it for every new feature and every change in behaviour, before any code
is written.

Skip it for typo fixes, renames, formatting, and bug fixes whose correct
behaviour is already clear. Also skip it when the maintainer says to go ahead
without questions.

## Steps

### 1. Understand the ask

- Restate the request in one or two sentences, as you understand it.
- Read [CONTRIBUTING.md](../../../CONTRIBUTING.md), the `README.md` of each
  project involved, the code you would change, and the sections of the
  [design documents](../../../docs/design/README.md) that cover it. Note any
  decision already recorded there, so you do not ask it again.

### 2. Trace the knock-on effects

Go through each lens below. For each one, write down what the change touches,
or nothing.

- **Lifecycle.** What refers to the thing being added or changed? What
  happens to those references when it appears, changes or disappears?
  Examples: relationships, family ties, settlement seats, ownership, knowledge
  and rumours, ongoing goals and decisions of other figures.
- **Invariants.** Which rules that hold today would this break? Examples:
  "every settlement has a leader", "a figure exists for the whole history",
  "populations only grow". Every broken rule is a question.
- **Behaviour.** How do figures, settlements and kinds react to the change?
  Does a goal, trait or decision need to take it into account? Behaviour must
  come from simulation (kind traits, personality, goals, location), never from
  scripted or templated outcomes.
- **Determinism.** Does it add randomness? Every random choice must use a
  seeded `SeededRandom` fork. Will existing seeds produce different worlds,
  and which snapshot or golden-value tests will change?
- **Data and content.** Does kind JSON data, its validation or its README
  need new fields?
- **Presentation.** Does the legends viewer, the world map or another view
  need to show it? Is the change visible in the event log?
- **Architecture.** Does it respect the layer rules in CONTRIBUTING.md? Does
  it fit the current structure, or does the code need a refactor first?
- **Performance.** Does it risk the history generation time budget given in
  the design document?
- **Tests.** Which small, fast tests show the new behaviour works?

### 3. Sort what you found

- **Design questions:** anything that changes how the world or the game
  behaves, or that the maintainer could reasonably want done differently.
  These go to the maintainer.
- **Banal choices:** state them in one line each, so the maintainer can
  object, and do not ask about them.
- **Refactors:** structural changes the feature needs first. Propose each one
  as its own pull request, before the feature.

### 4. Ask

Send the maintainer one message with:

1. Your one-line restatement of the ask.
2. **Numbered design questions.** Each one gets:
   - why it comes up (the knock-on effect behind it)
   - a recommendation and its reason
   - the alternatives, briefly

   Recommend the simplest option that works now and can grow later. Ask
   everything in one batch rather than drip-feeding questions.
3. The banal choices you will make.
4. The tests you plan to write.
5. The pull request split: refactors first, then the feature, each small.

If you found no design questions, say so, and still show the short analysis
(banal choices, tests, PR split).

Then **stop and wait** for the maintainer's answers. Do not start
implementing while questions are open.

### 5. Record the decisions

Add each answered design question to the
[decision log](../../../docs/design/decision-log.md),
with the date and a one-line reason. If an answer changes a rule in
CONTRIBUTING.md or a project README, update that file too, in the same pull
request as the feature.

## The maintainer's standing preferences

Use these to shape your recommendations. They are not a reason to skip a
question.

- **Simple first.** Start with the simplest version that works and add
  complexity step by step.
- **Pure simulation.** History comes from simulated behaviour, never from
  scripts, templates or authored storylines.
- **Small, focused pull requests.** Separate refactors from features.
- **Lean, fast tests.** Test core rules on very short history spans (months
  or a few years). Do not add full-history snapshot tests, and keep the suite
  small and fast.
- **Docs stay current.** The design document, CONTRIBUTING.md and project
  READMEs are updated whenever a change makes them wrong.
