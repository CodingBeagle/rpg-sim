namespace RpgSim.World.Legends;

/// <summary>
/// Where the reader is in the legends: the open entry, the way back, and
/// the search text that filters the list of entries. Plain state with no
/// drawing, so the viewer's behaviour can be tested without a window.
/// </summary>
public sealed class LegendsBrowser
{
    private readonly Stack<LegendRef> _back = new();
    private string _query = string.Empty;

    public LegendsBrowser(WorldLegends legends)
    {
        ArgumentNullException.ThrowIfNull(legends);
        Legends = legends;
        Current = legends.Entries[0];
        Matches = legends.Entries;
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
        }
    }

    /// <summary>The entries whose titles match <see cref="Query"/>, in list order.</summary>
    public IReadOnlyList<LegendEntry> Matches { get; private set; }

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
}
