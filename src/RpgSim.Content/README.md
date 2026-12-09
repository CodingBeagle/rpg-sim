# RpgSim.Content

The MonoGame Content Builder: a small console app that compiles source assets
in `Assets/` into `.xnb` files. It is a build tool, not part of the game.
Game projects run it at build time through `BuildContent.targets`.

- To add an asset: put the file under `Assets/` and add a rule for it in
  `Builder/Builder.cs`.
- **Allowed to use MonoGame:** yes (`<AllowMonoGame>true</AllowMonoGame>`).
