#:project ../src/RpgSim.Simulation/RpgSim.Simulation.csproj

// Counts how often things happen in full prototype histories, for
// docs/design/balance.md. Run from the repository root:
//
//     dotnet run -c Release tools/balance-stats.cs -- 1 2 3 4 5 6 7 8 9 10
//
// The arguments are the seeds (default 1 to 10). It prints a Markdown table
// with one column per seed and the mean.

using System.Diagnostics;
using System.Globalization;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.WorldGeneration;
using RpgSim.World.History;
using RpgSim.World.Kinds;
using RpgSim.World.Knowledge;

ulong[] seeds = args.Length > 0 ? [.. args.Select(a => ulong.Parse(a, CultureInfo.InvariantCulture))] : [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
var kinds = KindLoader.LoadBundled();
var rows = new List<(string Name, double[] Values)>();

void Add(string name, int seedIndex, double value)
{
    int row = rows.FindIndex(r => r.Name == name);
    if (row < 0)
    {
        rows.Add((name, new double[seeds.Length]));
        row = rows.Count - 1;
    }

    rows[row].Values[seedIndex] = value;
}

for (int i = 0; i < seeds.Length; i++)
{
    var clock = Stopwatch.StartNew();
    var world = HistorySimulation.Run(seeds[i], WorldGenSettings.Prototype, HistorySettings.Prototype, kinds);
    double seconds = clock.Elapsed.TotalSeconds;
    var events = world.Events.All;
    var people = world.Figures.Where(f => f.Kind.Category == KindCategory.People).ToList();
    var standing = world.Settlements.Where(s => !s.IsAbandoned).ToList();

    Add("Run time, seconds (Release, one machine)", i, Math.Round(seconds, 1));
    Add("**Settlements**", i, double.NaN);
    Add("Settlements founded", i, world.Settlements.Count);
    Add("Standing at the end", i, standing.Count);
    Add("Abandoned (starvation)", i, events.OfType<SettlementAbandoned>().Count(e => e.Causes.Count == 0));
    Add("Abandoned (ruined by a raid)", i, events.OfType<SettlementAbandoned>().Count(e => e.Causes.Count > 0));
    Add("Famines", i, events.OfType<FamineStruck>().Count());
    Add("Trade links begun", i, events.OfType<TradeBegan>().Count());
    Add("Mean population at the end", i, standing.Count == 0 ? 0 : Math.Round(standing.Average(s => s.Population)));
    Add("Mean wealth at the end", i, standing.Count == 0 ? 0 : Math.Round(standing.Average(s => s.Wealth)));
    Add("**Figures (peoples)**", i, double.NaN);
    Add("Figures ever", i, people.Count);
    Add("Alive at the end", i, people.Count(f => f.IsAlive));
    Add("Born", i, events.OfType<FigureBorn>().Count());
    Add("Rose from the people", i, events.OfType<FigureEmerged>().Count(e => e.Causes.Count == 0));
    Add("Rose as survivors of a burning", i, events.OfType<FigureEmerged>().Count(e => e.Causes.Any(c => events[c.Value] is SettlementRaided)));
    Add("Became leader", i, events.OfType<BecameLeader>().Count());
    Add("Couples formed", i, events.OfType<PartnersJoined>().Count());
    Add("Friendships formed", i, events.OfType<FriendshipFormed>().Count());
    Add("Died of old age", i, events.OfType<FigureDied>().Count());
    Add("Killed", i, events.OfType<FigureKilled>().Count(e => world.FigureById(e.Figure).Kind.Category == KindCategory.People));
    Add("Trading visits", i, events.OfType<FigureTraded>().Count());
    Add("Moved home", i, events.OfType<FigureMoved>().Count());
    Add("Grudges held (ever)", i, people.Sum(f => f.Grudges.Count));
    Add("**Dragons**", i, double.NaN);
    Add("Dragons appeared", i, events.OfType<MonsterAppeared>().Count());
    Add("Lairs made (first lairs and moves)", i, events.OfType<LairMade>().Count());
    Add("Dragons alive at the end", i, world.Figures.Count(f => f.Kind.Category == KindCategory.Monster && f.IsAlive));
    Add("Gold in hoards at the end", i, Math.Round(world.Lairs.Sum(l => l.Hoard)));
    Add("**Raids**", i, double.NaN);
    Add("Raids", i, events.OfType<SettlementRaided>().Count());
    foreach (var outcome in Enum.GetValues<RaidOutcome>())
    {
        Add($"Raids: {outcome}", i, events.OfType<SettlementRaided>().Count(e => e.Outcome == outcome));
    }

    Add("People killed in raids", i, events.OfType<SettlementRaided>().Sum(e => e.Killed));
    Add("**Hunts**", i, double.NaN);
    Add("Hunts (fights at a lair)", i, events.OfType<LairAttacked>().Count());
    foreach (var outcome in Enum.GetValues<HuntOutcome>())
    {
        Add($"Hunts: {outcome}", i, events.OfType<LairAttacked>().Count(e => e.Outcome == outcome));
    }

    Add("Hunters' party members killed", i, events.OfType<LairAttacked>().Sum(e => e.Killed));
    Add("Monster grudges (ever)", i, world.Figures.Where(f => f.Kind.Category == KindCategory.Monster).Sum(f => f.Grudges.Count));
    Add("**Tales**", i, double.NaN);
    var told = world.Settlements.SelectMany(s => s.Tales.Facts.OfType<TaleFact>()).GroupBy(f => f.Event).ToList();
    Add("Events that became tales (ever)", i, world.Tales.Count);
    Add("Tales still told at the end", i, told.Count);
    foreach (var stage in Enum.GetValues<TaleStage>())
    {
        Add($"Still told: {stage}", i, told.Count(g => TaleStages.Of(events[g.Key.Value].Date, world.Date) == stage));
    }

    Add("Mean settlements telling a tale", i, told.Count == 0 ? 0 : Math.Round(told.Average(g => g.Count()), 1));
    Add("Most retellings of a tale", i, told.Count == 0 ? 0 : told.Max(g => g.Max(f => f.Hops)));
    Add("Mean growth of numbers, all tellings (x)", i, told.Count == 0 ? 0 : Math.Round(told.SelectMany(g => g).Average(f => f.Scale), 1));
    Add("Largest growth of numbers (x)", i, told.Count == 0 ? 0 : Math.Round(told.Max(g => g.Max(f => f.Scale)), 1));
    Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture, $"seed {seeds[i]}: {seconds:F1}s"));
}

Console.WriteLine("| | " + string.Join(" | ", seeds.Select(s => s.ToString(CultureInfo.InvariantCulture))) + " | Mean |");
Console.WriteLine("| --- |" + string.Concat(Enumerable.Repeat(" ---: |", seeds.Length + 1)));
foreach (var (name, values) in rows)
{
    if (double.IsNaN(values[0]))
    {
        Console.WriteLine($"| {name} |" + string.Concat(Enumerable.Repeat(" |", seeds.Length + 1)));
        continue;
    }

    string Format(double v) => v.ToString(v == Math.Floor(v) ? "0" : "0.0", CultureInfo.InvariantCulture);
    Console.WriteLine($"| {name} | " + string.Join(" | ", values.Select(Format)) + $" | {Format(Math.Round(values.Average(), 1))} |");
}
