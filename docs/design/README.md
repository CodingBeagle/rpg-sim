# Design documents

The single source of truth for what the game is and why. It changes often,
through pull requests like the code.

| Document | What it covers |
| --- | --- |
| [Game design](game-design.md) | Vision, pillars, world generation, the history prototype specification, exploration, engineering principles, roadmap, open questions, glossary |
| [History simulation](history-simulation.md) | The design of the history simulation: data model, monthly tick, decisions, knowledge and rumors, conflict, causality, determinism; each part marked built or planned |
| [History generation by example](history-by-example.md) | How the built simulation works today, through concrete examples, each traced through the code with a diagram |
| [Play: ground facts](play.md) | The fundamentals of play: turn-based roguelike, permadeath, time and calendar, the three map scales, seamless local maps, debug mode |
| [Balance](balance.md) | How rare or common each kind of event is today, measured over ten seeds, and how to measure it again |
| [Decision log](decision-log.md) | Every design decision with its date and reason, newest first |

## How to use these documents

- **Decided** facts are stated plainly. Anything not yet decided lives in Open
  questions, never as a hedge inside a section.
- **Every decision** gets a row in the decision log with its date and reason,
  so contributors can see why, not just what. When a question is answered,
  tick it in Open questions and update the section it affects.
- **Keep it in step with the code.** A pull request that changes a decided
  behaviour updates these documents in the same pull request: the design in
  History simulation (moving a part from planned to built), and the
  examples and diagrams in History generation by example when the code they
  trace changes.
- **Scope words:** *Now* means the current milestone, *Next* means the
  milestone after, *Someday* means the vision we are steering toward but have
  not scheduled.

How the code is organized, and the rules for changing it, are in
[CONTRIBUTING.md](../../CONTRIBUTING.md).
