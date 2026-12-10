# RPG Sim

A 2D top-down RPG with a procedurally generated, simulated world.
Built in C# on [MonoGame](https://monogame.net).

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download) (pinned in `global.json`)

## Build and run

```sh
dotnet build
dotnet test
dotnet run --project src/RpgSim.DesktopGL            # world seed 1
dotnet run --project src/RpgSim.DesktopGL -- 42      # world seed 42
```

The game generates the world for the given seed, runs its 200 years of
history, and opens on the world map. L opens the legends: a browsable wiki of
everything in that history (the world, its peoples and every settlement),
each with a description and its full history; names are links, typing
searches, Backspace goes back and Escape returns to the map. N generates the
world for the next seed, and Tab switches to a small hand-made tile map
(`src/RpgSim.Content/Assets/Maps/demo.txt`) and back. Arrow keys or WASD move
the camera, + and - zoom, and Escape quits.

## Layout

| Path | What it is |
| --- | --- |
| `src/RpgSim.World/` | The world model: plain C#, no MonoGame. |
| `src/RpgSim.Simulation/` | World generation and the history simulation: plain C#, no MonoGame. |
| `src/RpgSim.Rendering/` | Draws the world model with MonoGame. |
| `src/RpgSim.DesktopGL/` | The game executable and platform layer (MonoGame DesktopGL: Windows, macOS, Linux). |
| `src/RpgSim.Content/` | The MonoGame Content Builder. Source assets go in `Assets/`; build rules live in `Builder/Builder.cs`. |
| `tests/` | Test projects, one per module. |
| `Directory.Build.props` | Settings shared by all projects (target framework, analyzers, warnings as errors). |
| `Directory.Build.targets` | The build check that keeps MonoGame out of framework-free projects. |
| `Directory.Packages.props` | Every NuGet package version, pinned in one place. |

See [CONTRIBUTING.md](CONTRIBUTING.md) for the architecture rules and
conventions.

## Content pipeline

The project uses MonoGame's **Content Builder** (introduced in 3.8.5), not the
older `.mgcb` file and MGCB Editor. The builder is a small C# console project.
Building the game runs it first (through `BuildContent.targets`), and it writes
compiled content into the game's `bin/.../Content/` folder. To add content, put
the file under `src/RpgSim.Content/Assets/` and add a rule for it in
`Builder.cs`. Load it at runtime by its path relative to `Assets/`, without the
extension, for example `Content.Load<Texture2D>("Textures/grass")`.
