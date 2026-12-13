using RpgSim.World.Decisions;
using RpgSim.World.History;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Figures;

/// <summary>
/// A trip a figure is committed to: what it set out to do, where it is going
/// and the regions still ahead. The figure follows the route a few regions a
/// month, deciding each month whether to keep going, until it arrives or
/// changes its mind.
/// </summary>
public sealed class Journey
{
    private readonly RegionPosition[] _route;
    private int _next;

    /// <param name="action">The id of the action the trip serves, such as <c>"visit"</c>.</param>
    /// <param name="destination">The settlement it is heading for, or null when exploring.</param>
    /// <param name="goal">The region it is heading for.</param>
    /// <param name="route">The regions to pass through, in order, ending at <paramref name="goal"/>; not the region it starts in.</param>
    /// <param name="startedBy">The decision that began the trip, for events at its end to cite.</param>
    public Journey(string action, SiteId? destination, RegionPosition goal, IEnumerable<RegionPosition> route, DecisionRef startedBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(route);

        Action = action;
        Destination = destination;
        Goal = goal;
        _route = [.. route];
        StartedBy = startedBy;
    }

    /// <summary>The id of the action the trip serves, such as <c>"visit"</c>.</summary>
    public string Action { get; }

    /// <summary>The settlement the figure is heading for, or null when it is exploring.</summary>
    public SiteId? Destination { get; }

    /// <summary>The region the figure is heading for.</summary>
    public RegionPosition Goal { get; }

    /// <summary>The decision that began the trip.</summary>
    public DecisionRef StartedBy { get; }

    /// <summary>The regions still ahead, in order.</summary>
    public ReadOnlySpan<RegionPosition> Remaining => _route.AsSpan(_next);

    /// <summary>
    /// When the figure reached its goal and began waiting there, such as a
    /// hunter waiting at a lair for its owner to come home; null while it is
    /// still on the way.
    /// </summary>
    public GameDate? WaitingSince { get; set; }

    /// <summary>Whether the figure has reached the goal.</summary>
    public bool HasArrived => _next >= _route.Length;

    /// <summary>Moves up to <paramref name="steps"/> regions along the route, and returns the regions passed through.</summary>
    public RegionPosition[] Advance(int steps)
    {
        int taken = Math.Min(steps, _route.Length - _next);
        var passed = _route[_next..(_next + taken)];
        _next += taken;
        return passed;
    }
}
