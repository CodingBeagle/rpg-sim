using RpgSim.World.History;

namespace RpgSim.World.Decisions;

/// <summary>
/// One entry of a figure's decision log: a decision, and the span of months
/// it was made again and again unchanged.
/// </summary>
public sealed class DecisionLogEntry
{
    internal DecisionLogEntry(FigureDecision decision)
    {
        Decision = decision;
        Until = decision.Date;
    }

    /// <summary>The decision, as first made.</summary>
    public FigureDecision Decision { get; }

    /// <summary>The first month it was made.</summary>
    public GameDate From => Decision.Date;

    /// <summary>The last month it was made. The same as <see cref="From"/> for a one-off choice.</summary>
    public GameDate Until { get; internal set; }

    /// <summary>Whether the decision was repeated over more than one month.</summary>
    public bool IsSpan => Until != From;
}

/// <summary>
/// Every decision a figure made, oldest first. A figure decides every month;
/// when it makes the same choice for the same reasons as the month before,
/// the last entry's span is extended instead of adding a new one, so months
/// of staying home are one entry.
/// </summary>
public sealed class DecisionLog
{
    private readonly List<DecisionLogEntry> _entries = [];

    public IReadOnlyList<DecisionLogEntry> Entries => _entries;

    /// <summary>
    /// Records this month's decision, which must be later than the last one,
    /// and returns where it is, for events that cite it.
    /// </summary>
    public DecisionRef Record(FigureDecision decision)
    {
        ArgumentNullException.ThrowIfNull(decision);

        if (_entries.Count > 0)
        {
            var last = _entries[^1];
            if (!last.Until.IsBefore(decision.Date))
            {
                throw new ArgumentException(
                    $"A decision for {decision.Date} cannot follow one for {last.Until}.", nameof(decision));
            }

            if (last.Until.NextMonth() == decision.Date && last.Decision.IsSameChoiceAs(decision))
            {
                last.Until = decision.Date;
                return new DecisionRef(decision.Figure, _entries.Count - 1);
            }
        }

        _entries.Add(new DecisionLogEntry(decision));
        return new DecisionRef(decision.Figure, _entries.Count - 1);
    }

    /// <summary>The entry <paramref name="decision"/> points at.</summary>
    public DecisionLogEntry this[DecisionRef decision] => _entries[decision.Index];
}
