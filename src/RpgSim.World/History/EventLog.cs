namespace RpgSim.World.History;

/// <summary>
/// Every event in the world's history, in the order it happened. Events can
/// only be added, never changed or removed.
/// </summary>
public sealed class EventLog
{
    private readonly List<HistoryEvent> _events = [];

    /// <summary>All events, oldest first. An event's id is its index here.</summary>
    public IReadOnlyList<HistoryEvent> All => _events;

    /// <summary>The id the next added event must have.</summary>
    public EventId NextId => new(_events.Count);

    /// <summary>The event with the given id.</summary>
    public HistoryEvent this[EventId id] => _events[id.Value];

    /// <summary>
    /// Adds an event. Build it with <see cref="NextId"/> as its id, for
    /// example <c>log.Add(new TradeBegan(log.NextId, ...))</c>.
    /// </summary>
    /// <returns>The event, for convenience.</returns>
    /// <exception cref="ArgumentException">The event's id is not <see cref="NextId"/>, or it is dated before the last event.</exception>
    public T Add<T>(T historyEvent)
        where T : HistoryEvent
    {
        ArgumentNullException.ThrowIfNull(historyEvent);
        if (historyEvent.Id != NextId)
        {
            throw new ArgumentException(
                $"Event id {historyEvent.Id} is out of order; the next id is {NextId}.", nameof(historyEvent));
        }

        if (_events.Count > 0 && historyEvent.Date.IsBefore(_events[^1].Date))
        {
            throw new ArgumentException(
                $"Event {historyEvent.Id} is dated {historyEvent.Date}, before the last event.", nameof(historyEvent));
        }

        _events.Add(historyEvent);
        return historyEvent;
    }
}
