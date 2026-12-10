namespace RpgSim.World.History;

/// <summary>Identifies one event in the <see cref="EventLog"/>. Ids count up from 0 in the order events happen.</summary>
public readonly record struct EventId(int Value)
{
    public override string ToString() => $"#{Value}";
}
