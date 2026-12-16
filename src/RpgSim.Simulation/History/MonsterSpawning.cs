using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.History;

/// <summary>
/// Brings legendary monsters such as dragons into the world. They do not
/// breed: a grown one appears in a region of its habitat, away from other
/// lairs, and makes its lair there. Some appear in year 1, and more may
/// appear later as each kind's <see cref="KindSpawning"/> says.
/// </summary>
public static class MonsterSpawning
{
    /// <summary>A lair is made at least this many steps from any lair still lived in.</summary>
    public const int LairSpacing = 12;

    /// <summary>A monster appears aged between grown and this share of its kind's shortest lifespan.</summary>
    public const double OldestAppearingShareOfLifespan = 0.1;

    /// <summary>
    /// Lets <paramref name="perKind"/> grown members of every monster kind
    /// with spawning rules appear, in kind id order.
    /// </summary>
    public static void AppearAtStart(WorldState world, KindCatalog kinds, int perKind, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(random);

        foreach (var kind in Spawning(kinds))
        {
            var kindRandom = random.Fork(kind.Id);
            for (int i = 0; i < perKind; i++)
            {
                Appear(world, kind, kindRandom);
            }
        }
    }

    /// <summary>
    /// In a month when a kind's chance comes round (every
    /// <see cref="KindSpawning.EveryYears"/> years, counted from year 1), a
    /// grown member may appear.
    /// </summary>
    public static void Run(WorldState world, KindCatalog kinds, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(random);

        int month = world.Date.MonthsSinceStart;
        foreach (var kind in Spawning(kinds))
        {
            var spawning = kind.Spawning!.Value;
            if (month == 0 || month % (spawning.EveryYears * GameDate.MonthsPerYear) != 0)
            {
                continue;
            }

            var dice = random.Fork(kind.Id).Fork((ulong)month);
            if (dice.Chance(spawning.Chance))
            {
                Appear(world, kind, dice);
            }
        }
    }

    /// <summary>
    /// A grown member of <paramref name="kind"/> appears in a free region of
    /// its habitat and makes its lair there; null if there is no such region.
    /// </summary>
    public static Figure? Appear(WorldState world, EntityKind kind, SeededRandom dice)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(dice);

        var candidates = LairSites(world, kind, near: null, range: 0, leaving: null);
        if (candidates.Count == 0)
        {
            return null;
        }

        var position = candidates[dice.NextInt(candidates.Count)];
        var names = kind.FigureNames ?? throw new ArgumentException($"{kind.Name} has no figure names.", nameof(kind));
        var sex = dice.Chance(0.5) ? Sex.Male : Sex.Female;
        var taken = world.Figures.Where(f => f.Kind == kind).Select(f => f.GivenName).ToHashSet(StringComparer.Ordinal);
        string givenName = NameGenerator.Generate(names.For(sex), dice, taken);

        int youngest = kind.AdultAgeYears * GameDate.MonthsPerYear;
        int oldest = Math.Max(youngest, (int)(kind.LifespanYears.Min * OldestAppearingShareOfLifespan * GameDate.MonthsPerYear));
        var born = GameDate.FromMonths(world.Date.MonthsSinceStart - dice.NextInt(youngest, oldest + 1));
        int lifespanMonths = dice.NextInt(
            kind.LifespanYears.Min * GameDate.MonthsPerYear, (kind.LifespanYears.Max + 1) * GameDate.MonthsPerYear);

        var monster = new Figure(
            world.NextFigureId, givenName, null, null, kind, born, lifespanMonths, FigureCreation.RollPersonality(kind, dice), sex)
        {
            Position = position,
        };
        world.AddFigure(monster);
        var appeared = world.Events.Add(new MonsterAppeared(world.Events.NextId, world.Date, [], monster.Id, position));
        MakeLair(world, monster, position, [appeared.Id]);
        return monster;
    }

    /// <summary>
    /// Regions where a monster of <paramref name="kind"/> could make a lair,
    /// in row order: its habitat, with no site, and at least
    /// <see cref="LairSpacing"/> steps from every lair still lived in
    /// (except <paramref name="leaving"/>, the one it is leaving). With a
    /// <paramref name="near"/> position, only regions within
    /// <paramref name="range"/> steps of it count.
    /// </summary>
    public static IReadOnlyList<RegionPosition> LairSites(
        WorldState world, EntityKind kind, RegionPosition? near, int range, Lair? leaving)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(kind);

        var livedIn = world.Lairs.Where(l => l != leaving && !l.IsLeft && world.FigureById(l.Owner).IsAlive).ToList();
        var sites = new List<RegionPosition>();
        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                var position = new RegionPosition(x, y);
                if ((near is not { } centre || centre.StepsTo(position) <= range)
                    && kind.Habitats.Contains(world.Map[x, y].Biome)
                    && world.SiteAt(position) is null
                    && livedIn.All(l => l.Position.StepsTo(position) >= LairSpacing))
                {
                    sites.Add(position);
                }
            }
        }

        return sites;
    }

    /// <summary>
    /// <paramref name="monster"/> makes a new lair at
    /// <paramref name="position"/> and lives there. If it had a lair, it
    /// leaves it and takes its hoard along.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="monster">The monster making the lair.</param>
    /// <param name="position">The free region the lair is made in.</param>
    /// <param name="causes">What led to it, such as the monster's appearance.</param>
    /// <param name="decisions">The monster's decisions that led to it, for a move.</param>
    public static LairMade MakeLair(
        WorldState world, Figure monster, RegionPosition position, IReadOnlyList<EventId> causes, IReadOnlyList<DecisionRef>? decisions = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(monster);
        ArgumentNullException.ThrowIfNull(causes);

        var former = monster.Home is { } home ? world.LairById(home) : null;
        var lair = new Lair(world.NextSiteId, LairName(world, monster, position), position, monster.Id, world.Date);
        world.AddLair(lair);
        var made = world.Events.Add(new LairMade(world.Events.NextId, world.Date, causes, monster.Id, lair.Id, former?.Id)
        {
            Decisions = decisions ?? [],
        });
        if (former is not null)
        {
            former.Leave(made.Id);
            lair.Hoard = former.Hoard;
            former.Hoard = 0.0;
        }

        monster.Home = lair.Id;
        return made;
    }

    // "Vyrnax's Mountain Lair", then "Vyrnax's Mountain Lair II" for a second one in the same land.
    private static string LairName(WorldState world, Figure monster, RegionPosition position)
    {
        string biome = world.Map[position.X, position.Y].Biome.ToString();
        string name = $"{monster.GivenName}'s {biome} Lair";
        var taken = world.Lairs.Select(l => l.Name).ToHashSet(StringComparer.Ordinal);
        string[] numerals = ["II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X"];
        return taken.Contains(name)
            ? numerals.Select(n => $"{name} {n}").FirstOrDefault(n => !taken.Contains(n)) ?? $"{name} {world.Lairs.Count}"
            : name;
    }

    private static IEnumerable<EntityKind> Spawning(KindCatalog kinds) =>
        kinds.All.Where(kind => kind.Category == KindCategory.Monster && kind.Spawning is not null);
}
