using System.Globalization;
using RpgSim.World.Kinds;
using RpgSim.World.Sites;

namespace RpgSim.World.Legends;

/// <summary>
/// Points at one legends entry, the target of a link. <c>Key</c> tells
/// entries of the same category apart: a kind id for peoples, a site id
/// for settlements.
/// </summary>
public readonly record struct LegendRef(LegendCategory Category, string Key)
{
    /// <summary>The overview page.</summary>
    public static LegendRef World => new(LegendCategory.World, "world");

    /// <summary>The entry for a people.</summary>
    public static LegendRef ForPeople(EntityKind people)
    {
        ArgumentNullException.ThrowIfNull(people);
        return new LegendRef(LegendCategory.People, people.Id);
    }

    /// <summary>The entry for a settlement.</summary>
    public static LegendRef ForSettlement(SiteId settlement) =>
        new(LegendCategory.Settlement, settlement.Value.ToString(CultureInfo.InvariantCulture));

    public override string ToString() => $"{Category}:{Key}";
}
