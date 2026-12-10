namespace RpgSim.World.Legends;

/// <summary>
/// One row of the legends list: either a group heading (<c>Entry</c> is
/// null), which can be collapsed to hide its entries, or an entry.
/// </summary>
/// <param name="Category">The group the row belongs to.</param>
/// <param name="Entry">The entry, or null for the group's heading.</param>
/// <param name="Count">For a heading, how many entries the group has (matching the search, if any).</param>
/// <param name="IsCollapsed">For a heading, whether its entries are hidden.</param>
public sealed record LegendListRow(LegendCategory Category, LegendEntry? Entry, int Count, bool IsCollapsed)
{
    public bool IsHeading => Entry is null;
}
