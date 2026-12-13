using RpgSim.World.Regions;

namespace RpgSim.World.Sites;

/// <summary>
/// A named place in one region that figures live in, travel to and know
/// about: a <see cref="Settlement"/> or a <see cref="Lair"/>. A region holds
/// at most one site, and all sites share one id sequence.
/// </summary>
public abstract class Site
{
    /// <summary>Creates a site.</summary>
    /// <param name="id">The site's id, the next in the world's sequence.</param>
    /// <param name="name">The site's name.</param>
    /// <param name="position">The region the site is in.</param>
    protected Site(SiteId id, string name, RegionPosition position)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Id = id;
        Name = name;
        Position = position;
    }

    /// <summary>The site's id.</summary>
    public SiteId Id { get; }

    /// <summary>The site's name.</summary>
    public string Name { get; }

    /// <summary>The region the site is in.</summary>
    public RegionPosition Position { get; }

    /// <inheritdoc/>
    public override string ToString() => Name;
}
