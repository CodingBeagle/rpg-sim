# Agent instructions

Read [CONTRIBUTING.md](CONTRIBUTING.md) before making changes: it has the
module map, the architecture rules and the conventions, and it applies to
agents and humans alike.

Before implementing a new feature or a change in behaviour, follow the
[analyze-before-implementing](.claude/skills/analyze-before-implementing/SKILL.md)
skill: trace the knock-on effects and ask the maintainer the design questions
they raise. Do not make assumptions or automatic decisions about them unless
they are banal.

Before opening or updating a pull request, follow the
[finish-change](.claude/skills/finish-change/SKILL.md) checklist.

When asked to review the code (the whole codebase or one area), follow the
[review-codebase](.claude/skills/review-codebase/SKILL.md) skill.

Quick reference:

```sh
dotnet format && dotnet build && dotnet test
```

The most important rule: MonoGame is only used in `src/RpgSim.Rendering` and
`src/RpgSim.DesktopGL` (plus the `src/RpgSim.Content` build tool). Everything
else is plain C#, and the build fails if that is broken.
