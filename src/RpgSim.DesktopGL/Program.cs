using RpgSim.DesktopGL;

// Optional first argument: the world seed, so a world can be shared and
// reopened. Defaults to 1.
ulong seed = args.Length > 0 && ulong.TryParse(args[0], out ulong parsed) ? parsed : 1;

using var game = new RpgSimGame(seed);
game.Run();
