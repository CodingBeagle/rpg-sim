namespace RpgSim.World;

/// <summary>
/// What the ground of one tile is. The world model only says what a tile is;
/// how each kind looks is up to the renderer.
/// </summary>
public enum Terrain
{
    Grass,

    /// <summary>A tile of trees, too dense to walk through.</summary>
    Trees,
    Dirt,
    Sand,

    /// <summary>Water shallow enough to wade through.</summary>
    ShallowWater,

    /// <summary>Bare rock, too steep or solid to walk over.</summary>
    Rock,
    TallGrass,
    Bush,
    Snow,
    Ice,

    /// <summary>Water too deep to wade through.</summary>
    DeepWater,
}
