namespace RpgSim.World.Legends;

/// <summary>
/// Where the reader is in the legends: the open entry, the way back, the
/// search text that filters the list of entries, and which groups of the
/// list are collapsed. Plain state with no
/// drawing, so the viewer's behaviour can be tested without a window.
/// </summary>
public sealed class LegendsBrowser
{
    private readonly Stack<LegendRef> _back = new();
    private string _query = string.Empty;

    // Every group but the world starts collapsed, so a long group (hundreds
    // of figures) never has to be scrolled past to reach the next.
    private readonly HashSet<LegendCategory> _collapsed =
        [.. Enum.GetValues<LegendCategory>().Where(category => category != LegendCategory.World)];

    public LegendsBrowser(WorldLegends legends)
    {
        ArgumentNullException.ThrowIfNull(legends);
        Legends = legends;
        Current = legends.Entries[0];
        Matches = legends.Entries;
        Rows = BuildRows();
    }

    public WorldLegends Legends { get; }

    /// <summary>The open entry. The world overview at first.</summary>
    public LegendEntry Current { get; private set; }

    /// <summary>Whether <see cref="Back"/> has somewhere to go.</summary>
    public bool CanGoBack => _back.Count > 0;

    /// <summary>The search text. Setting it updates <see cref="Matches"/>.</summary>
    public string Query
    {
        get => _query;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _query = value;
            Matches = Legends.Search(value);
            Rows = BuildRows();
        }
    }

    /// <summary>The entries whose titles match <see cref="Query"/>, in list order.</summary>
    public IReadOnlyList<LegendEntry> Matches { get; private set; }

    /// <summary>
    /// The list as shown: a heading for each group with matches (the world
    /// has none), followed by its matching entries unless it is collapsed.
    /// While searching, every group is shown open, so matches are never hidden.
    /// </summary>
    public IReadOnlyList<LegendListRow> Rows { get; private set; }

    /// <summary>Whether <paramref name="category"/>'s group is collapsed (when not searching).</summary>
    public bool IsCollapsed(LegendCategory category) => _collapsed.Contains(category);

    /// <summary>Collapses <paramref name="category"/>'s group if it is open, or opens it if it is collapsed.</summary>
    public void ToggleGroup(LegendCategory category)
    {
        if (!_collapsed.Remove(category))
        {
            _collapsed.Add(category);
        }

        Rows = BuildRows();
    }

    /// <summary>Opens the entry <paramref name="target"/> points at, remembering the current one for <see cref="Back"/>.</summary>
    public void Open(LegendRef target)
    {
        var entry = Legends.Get(target);
        if (entry.Ref == Current.Ref)
        {
            return;
        }

        _back.Push(Current.Ref);
        Current = entry;
    }

    /// <summary>Returns to the entry that was open before the current one. Does nothing at the start.</summary>
    public void Back()
    {
        if (_back.TryPop(out var previous))
        {
            Current = Legends.Get(previous);
        }
    }

    private List<LegendListRow> BuildRows()
    {
        bool searching = _query.Trim().Length > 0;
        var rows = new List<LegendListRow>();
        foreach (var group in Matches.GroupBy(entry => entry.Ref.Category))
        {
            if (group.Key == LegendCategory.World)
            {
                rows.AddRange(group.Select(entry => new LegendListRow(group.Key, entry, 0, false)));
                continue;
            }

            bool collapsed = !searching && _collapsed.Contains(group.Key);
            var entries = group.ToList();
            rows.Add(new LegendListRow(group.Key, null, entries.Count, collapsed));
            if (!collapsed)
            {
                rows.AddRange(entries.Select(entry => new LegendListRow(group.Key, entry, 0, false)));
            }
        }

        return rows;
    }
}
