namespace RpgSim.World;

/// <summary>
/// What the ground of one tile is. The world model only says what a tile is;
/// how each kind looks is up to the renderer.
/// </summary>
public enum Terrain
{
    Grass,
    Forest,
    Dirt,
    Sand,
    Water,
    Stone,
}
