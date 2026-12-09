# Agent instructions

Read [CONTRIBUTING.md](CONTRIBUTING.md) before making changes: it has the
module map, the architecture rules and the conventions, and it applies to
agents and humans alike.

Quick reference:

```sh
dotnet format && dotnet build && dotnet test
```

The most important rule: MonoGame is only used in `src/RpgSim.Rendering` and
`src/RpgSim.DesktopGL` (plus the `src/RpgSim.Content` build tool). Everything
else is plain C#, and the build fails if that is broken.
