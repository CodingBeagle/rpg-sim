using System.Runtime.CompilerServices;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;

namespace RpgSim.Simulation.Travel;

/// <summary>
/// How figures get from region to region. Walkers move between neighbouring
/// land regions (diagonals included) and never cross the sea; fliers go
/// straight. Routes are shortest in steps, and ties always break the same
/// way, so the same world gives the same routes.
/// </summary>
public sealed class TravelMap
{
    private static readonly ConditionalWeakTable<RegionMap, TravelMap> _cache = [];

    // Neighbour order is fixed, which settles ties between equally short routes.
    private static readonly (int Dx, int Dy)[] _neighbours =
        [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];

    private readonly RegionMap _map;

    // For each region, which stretch of connected land it belongs to, or -1 for sea.
    private readonly int[] _landmass;

    private TravelMap(RegionMap map)
    {
        _map = map;
        _landmass = LabelLandmasses(map);
    }

    /// <summary>The travel map for <paramref name="map"/>, built once and then reused.</summary>
    public static TravelMap For(RegionMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return _cache.GetValue(map, m => new TravelMap(m));
    }

    /// <summary>Whether a member of <paramref name="kind"/> can get from <paramref name="from"/> to <paramref name="to"/> at all.</summary>
    public bool CanReach(EntityKind kind, RegionPosition from, RegionPosition to)
    {
        ArgumentNullException.ThrowIfNull(kind);
        if (kind.Travel.Flies)
        {
            return true;
        }

        int landmass = _landmass[Index(from)];
        return landmass >= 0 && landmass == _landmass[Index(to)];
    }

    /// <summary>
    /// About how many months the trip takes, from the straight-line distance.
    /// Walkers going around water take longer; the estimate keeps scoring
    /// cheap, and the real route is found once a figure sets out.
    /// </summary>
    public static int MonthsTo(EntityKind kind, RegionPosition from, RegionPosition to)
    {
        ArgumentNullException.ThrowIfNull(kind);
        int speed = kind.Travel.RegionsPerMonth;
        return (from.StepsTo(to) + speed - 1) / speed;
    }

    /// <summary>
    /// The regions a member of <paramref name="kind"/> passes through from
    /// <paramref name="from"/> to <paramref name="to"/>, in order, ending at
    /// <paramref name="to"/> and not including <paramref name="from"/>.
    /// Null if it cannot get there.
    /// </summary>
    public IReadOnlyList<RegionPosition>? Route(EntityKind kind, RegionPosition from, RegionPosition to)
    {
        ArgumentNullException.ThrowIfNull(kind);
        if (!CanReach(kind, from, to))
        {
            return null;
        }

        return kind.Travel.Flies ? StraightLine(from, to) : WalkingRoute(from, to);
    }

    /// <summary>
    /// The land regions a member of <paramref name="kind"/> could reach from
    /// <paramref name="from"/> in at most <paramref name="maxSteps"/> steps,
    /// with the steps each takes, in a fixed order. Not <paramref name="from"/> itself.
    /// </summary>
    public IEnumerable<(RegionPosition Position, int Steps)> LandWithin(EntityKind kind, RegionPosition from, int maxSteps)
    {
        ArgumentNullException.ThrowIfNull(kind);
        if (kind.Travel.Flies)
        {
            return FlyingReach(from, maxSteps);
        }

        var steps = Distances(from, maxSteps);
        return Enumerable.Range(0, steps.Length)
            .Where(i => steps[i] > 0)
            .Select(i => (Position(i), steps[i]));
    }

    private List<(RegionPosition Position, int Steps)> FlyingReach(RegionPosition from, int maxSteps)
    {
        var reach = new List<(RegionPosition, int)>();
        for (int y = from.Y - maxSteps; y <= from.Y + maxSteps; y++)
        {
            for (int x = from.X - maxSteps; x <= from.X + maxSteps; x++)
            {
                var position = new RegionPosition(x, y);
                if (_map.Contains(x, y) && _map[x, y].IsLand && position != from)
                {
                    reach.Add((position, from.StepsTo(position)));
                }
            }
        }

        return reach;
    }

    // One step a region, diagonally while both coordinates differ.
    private static List<RegionPosition> StraightLine(RegionPosition from, RegionPosition to)
    {
        var route = new List<RegionPosition>();
        var at = from;
        while (at != to)
        {
            at = new RegionPosition(at.X + Math.Sign(to.X - at.X), at.Y + Math.Sign(to.Y - at.Y));
            route.Add(at);
        }

        return route;
    }

    // Among the shortest routes, each step goes to the neighbour nearest the
    // goal as the crow flies, so walkers keep to a natural line.
    private List<RegionPosition> WalkingRoute(RegionPosition from, RegionPosition to)
    {
        var stepsToGoal = Distances(to, int.MaxValue);
        var route = new List<RegionPosition>();
        int at = Index(from);
        while (stepsToGoal[at] > 0)
        {
            int best = -1;
            int bestDistance = int.MaxValue;
            foreach (int next in LandNeighbours(at))
            {
                if (stepsToGoal[next] != stepsToGoal[at] - 1)
                {
                    continue;
                }

                // Squared distance in whole numbers: exact, and no Math.Pow
                // (banned in simulation code, see history-simulation.md).
                var position = Position(next);
                int dx = position.X - to.X;
                int dy = position.Y - to.Y;
                int distance = (dx * dx) + (dy * dy);
                if (distance < bestDistance)
                {
                    best = next;
                    bestDistance = distance;
                }
            }

            at = best;
            route.Add(Position(at));
        }

        return route;
    }

    // Steps from 'from' to every land region within maxSteps on foot; -1 where out of reach.
    private int[] Distances(RegionPosition from, int maxSteps)
    {
        var steps = new int[_landmass.Length];
        Array.Fill(steps, -1);
        int start = Index(from);
        steps[start] = 0;

        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            if (steps[current] == maxSteps)
            {
                continue;
            }

            foreach (int next in LandNeighbours(current))
            {
                if (steps[next] < 0)
                {
                    steps[next] = steps[current] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        return steps;
    }

    private IEnumerable<int> LandNeighbours(int index) => LandNeighboursOf(_map, index);

    private static int[] LabelLandmasses(RegionMap map)
    {
        var labels = new int[map.Width * map.Height];
        Array.Fill(labels, -1);
        int next = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            var start = Position(i, map.Width);
            if (labels[i] >= 0 || !map[start.X, start.Y].IsLand)
            {
                continue;
            }

            labels[i] = next;
            var queue = new Queue<int>();
            queue.Enqueue(i);
            while (queue.Count > 0)
            {
                foreach (int neighbour in LandNeighboursOf(map, queue.Dequeue()))
                {
                    if (labels[neighbour] < 0)
                    {
                        labels[neighbour] = next;
                        queue.Enqueue(neighbour);
                    }
                }
            }

            next++;
        }

        return labels;
    }

    private static IEnumerable<int> LandNeighboursOf(RegionMap map, int index)
    {
        var at = Position(index, map.Width);
        foreach (var (dx, dy) in _neighbours)
        {
            int x = at.X + dx;
            int y = at.Y + dy;
            if (map.Contains(x, y) && map[x, y].IsLand)
            {
                yield return (y * map.Width) + x;
            }
        }
    }

    private int Index(RegionPosition position) => (position.Y * _map.Width) + position.X;

    private RegionPosition Position(int index) => Position(index, _map.Width);

    private static RegionPosition Position(int index, int width) => new(index % width, index / width);
}
