using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Regions;

namespace RpgSim.World.Sites;

/// <summary>
/// The den of a monster such as a dragon, and the hoard it keeps there. A
/// lair starts with no hoard: gold only comes from raids. When its owner
/// moves on or dies, the lair stays on the map, empty, with whatever hoard
/// is left in it.
/// </summary>
public sealed class Lair : Site
{
    /// <summary>Creates a lair.</summary>
    /// <param name="id">The lair's id, the next in the world's site sequence.</param>
    /// <param name="name">The lair's name.</param>
    /// <param name="position">The region the lair is in.</param>
    /// <param name="owner">The monster that made the lair.</param>
    /// <param name="established">When the lair was made.</param>
    public Lair(SiteId id, string name, RegionPosition position, FigureId owner, GameDate established)
        : base(id, name, position)
    {
        Owner = owner;
        Established = established;
    }

    /// <summary>The monster that made the lair. It stays the owner after it leaves or dies.</summary>
    public FigureId Owner { get; }

    /// <summary>When the lair was made.</summary>
    public GameDate Established { get; }

    /// <summary>The gold kept here.</summary>
    public double Hoard { get; set; }

    /// <summary>The event that left the lair empty (its owner moving on), or null while the owner lives here.</summary>
    public EventId? LeftBy { get; private set; }

    /// <summary>Whether the owner has moved on.</summary>
    public bool IsLeft => LeftBy is not null;

    /// <summary>Marks the lair as left by its owner.</summary>
    /// <param name="cause">The event in which the owner moved on.</param>
    public void Leave(EventId cause) => LeftBy = cause;
}
