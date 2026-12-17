using RpgSim.World;

namespace RpgSim.Game;

/// <summary>Which terrain the player can walk on.</summary>
public static class Passability
{
    /// <summary>Whether <paramref name="terrain"/> stops a walker: trees, rock and deep water do.</summary>
    public static bool Blocks(Terrain terrain) => terrain is Terrain.Trees or Terrain.Rock or Terrain.DeepWater;
}
