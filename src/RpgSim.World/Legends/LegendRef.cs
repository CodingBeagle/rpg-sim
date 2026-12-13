using System.Globalization;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.World.Legends;

/// <summary>
/// Points at one legends entry, the target of a link. <c>Key</c> tells
/// entries of the same category apart: a kind id for peoples and
/// creatures, a site id for settlements and lairs, a figure id for figures, an
/// event id for tales.
/// </summary>
public readonly record struct LegendRef(LegendCategory Category, string Key)
{
    /// <summary>The overview page.</summary>
    public static LegendRef World => new(LegendCategory.World, "world");

    /// <summary>The entry for a kind: a people, or a creature such as dragons.</summary>
    public static LegendRef ForKind(EntityKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return new LegendRef(kind.Category == KindCategory.People ? LegendCategory.People : LegendCategory.Creature, kind.Id);
    }

    /// <summary>The entry for a settlement.</summary>
    public static LegendRef ForSettlement(SiteId settlement) =>
        new(LegendCategory.Settlement, settlement.Value.ToString(CultureInfo.InvariantCulture));

    /// <summary>The entry for a lair.</summary>
    public static LegendRef ForLair(SiteId lair) =>
        new(LegendCategory.Lair, lair.Value.ToString(CultureInfo.InvariantCulture));

    /// <summary>The entry for a site, whichever kind of site it is.</summary>
    public static LegendRef ForSite(Site site)
    {
        ArgumentNullException.ThrowIfNull(site);
        return site is Lair ? ForLair(site.Id) : ForSettlement(site.Id);
    }

    /// <summary>The entry for a figure.</summary>
    public static LegendRef ForFigure(FigureId figure) =>
        new(LegendCategory.Figure, figure.Value.ToString(CultureInfo.InvariantCulture));

    /// <summary>The entry for the tale of an event.</summary>
    public static LegendRef ForTale(EventId historyEvent) =>
        new(LegendCategory.Tale, historyEvent.Value.ToString(CultureInfo.InvariantCulture));

    public override string ToString() => $"{Category}:{Key}";
}
