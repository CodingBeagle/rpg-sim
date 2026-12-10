namespace RpgSim.World.Regions;

/// <summary>
/// The broad kind of land (or sea) a region is, derived from its elevation,
/// temperature and rainfall. Biomes decide what can live in a region and how
/// its local map will look once generated.
/// </summary>
public enum Biome
{
    Ocean,
    Glacier,
    Tundra,
    Taiga,
    Grassland,
    Forest,
    Desert,
    Savanna,
    Jungle,
    Mountain,
}
