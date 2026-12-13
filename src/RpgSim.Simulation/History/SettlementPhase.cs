using RpgSim.Simulation.Randomness;
using RpgSim.World.History;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.History;

/// <summary>
/// The monthly settlement phase: every settlement harvests and eats, grows
/// or starves, earns from crafts and trade, and sometimes sends settlers to
/// found a new settlement. Settlements are processed in id order.
/// </summary>
public static class SettlementPhase
{
    /// <summary>Food one person eats in a month.</summary>
    public const double FoodPerPersonPerMonth = 1.0;

    /// <summary>The most food a settlement can store, in months of eating.</summary>
    public const double FoodStorageMonths = 12.0;

    /// <summary>Share of the people who go unfed in a month that die of it.</summary>
    public const double StarvationDeathRate = 0.3;

    /// <summary>Births per person per month while food is plentiful (about 5% a year).</summary>
    public const double BirthRatePerMonth = 0.004;

    /// <summary>Deaths from age and illness per person per month (about 2% a year).</summary>
    public const double DeathRatePerMonth = 0.0015;

    /// <summary>
    /// Births only happen with at least this many months of food stored and
    /// while the harvest still covers everyone, so a settlement fills up to
    /// what its land can feed instead of overshooting into famine.
    /// </summary>
    public const double MonthsOfFoodToGrow = 2.0;

    /// <summary>Wealth one person makes in a month from crafts and work, in gold.</summary>
    public const double CraftWealthPerPerson = 0.01;

    /// <summary>Monthly wealth each side gains from a trade link, per person of the smaller side.</summary>
    public const double TradeWealthPerPerson = 0.005;

    /// <summary>
    /// Share of its wealth a settlement spends each month on upkeep, feasts
    /// and repairs. This makes wealth level off at about 100 months of income
    /// instead of growing forever, so a busy trading town is rich and a
    /// lonely hamlet is poor.
    /// </summary>
    public const double WealthUpkeepPerMonth = 0.01;

    /// <summary>
    /// A shortfall only counts as a famine (and is logged) when at least this
    /// share of the people die of it in a month. Smaller dips are ordinary
    /// lean months.
    /// </summary>
    public const double FamineDeathShare = 0.02;

    /// <summary>A famine ends once this many months of food are stored again.</summary>
    public const double MonthsOfFoodToEndFamine = 3.0;

    /// <summary>A settlement with fewer people than this is abandoned.</summary>
    public const int AbandonBelow = 10;

    /// <summary>Monthly chance that a crowded, well-fed settlement sends out settlers.</summary>
    public const double SettlerChancePerMonth = 0.01;

    /// <summary>Share of the population that leaves as settlers.</summary>
    public const double SettlerShare = 0.25;

    /// <summary>Fewer settlers than this could not survive on their own, so they do not set out.</summary>
    public const int MinimumSettlers = 20;

    /// <summary>Runs one month for every settlement that is not abandoned.</summary>
    /// <param name="world">The world to update.</param>
    /// <param name="random">The settlement phase's random stream; each settlement forks its own from it.</param>
    public static void Run(WorldState world, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(random);

        // A snapshot of the list: settlements founded this month start next month.
        foreach (var settlement in world.Settlements.ToList())
        {
            if (settlement.IsAbandoned)
            {
                continue;
            }

            // Each settlement's dice depend only on its id and the month, so
            // adding or removing another settlement never changes its fate.
            var dice = random.Fork(StableHash.Combine((ulong)settlement.Id.Value, (ulong)world.Date.MonthsSinceStart));

            bool harvestCoversEveryone = Feed(world, settlement, dice);
            ChangePopulation(settlement, harvestCoversEveryone, dice);
            EarnWealth(world, settlement);
            if (!AbandonIfEmpty(world, settlement))
            {
                MaybeSendSettlers(world, settlement, dice);
            }
        }
    }

    // Returns whether this month's harvest alone fed everyone.
    private static bool Feed(WorldState world, Settlement settlement, SeededRandom dice)
    {
        var biome = world.Map[settlement.Position.X, settlement.Position.Y].Biome;
        double harvest = settlement.Population * RegionFood.HarvestPerPerson(biome, settlement.Population);
        double eaten = settlement.Population * FoodPerPersonPerMonth;
        double food = settlement.Food + harvest - eaten;
        bool harvestCoversEveryone = harvest >= eaten;

        if (food >= 0.0)
        {
            settlement.Food = Math.Min(food, settlement.Population * FoodStorageMonths);

            if (settlement.Food >= settlement.Population * MonthsOfFoodToEndFamine)
            {
                settlement.InFamine = false;
            }

            return harvestCoversEveryone;
        }

        settlement.Food = 0.0;
        double unfed = -food / FoodPerPersonPerMonth;
        int deaths = Math.Min(settlement.Population, RoundRandomly(unfed * StarvationDeathRate, dice));
        bool isFamine = deaths > 0 && deaths >= settlement.Population * FamineDeathShare;
        settlement.Population -= deaths;

        if (isFamine && !settlement.InFamine)
        {
            settlement.InFamine = true;
            world.Events.Add(new FamineStruck(world.Events.NextId, world.Date, [], settlement.Id, deaths));
        }

        return false;
    }

    private static void ChangePopulation(Settlement settlement, bool harvestCoversEveryone, SeededRandom dice)
    {
        int deaths = RoundRandomly(settlement.Population * DeathRatePerMonth, dice);
        int births = harvestCoversEveryone && settlement.Food >= settlement.Population * MonthsOfFoodToGrow
            ? RoundRandomly(settlement.Population * BirthRatePerMonth, dice)
            : 0;

        settlement.Population = Math.Max(0, settlement.Population + births - deaths);
    }

    private static void EarnWealth(WorldState world, Settlement settlement)
    {
        double earned = settlement.Population * CraftWealthPerPerson;
        foreach (var partnerId in settlement.TradePartners)
        {
            var partner = world.SettlementById(partnerId);
            if (!partner.IsAbandoned)
            {
                earned += Math.Min(settlement.Population, partner.Population) * TradeWealthPerPerson;
            }
        }

        settlement.Wealth += earned - (settlement.Wealth * WealthUpkeepPerMonth);
    }

    private static bool AbandonIfEmpty(WorldState world, Settlement settlement)
    {
        if (settlement.Population >= AbandonBelow)
        {
            return false;
        }

        Abandon(world, settlement, []);
        return true;
    }

    /// <summary>
    /// Leaves <paramref name="settlement"/> in ruins because of <paramref name="causes"/>:
    /// logs the abandonment, and finds new trade partners for any of its
    /// partners it leaves alone. Its gold stays in the ruins; its figures
    /// leave in the next figure phase.
    /// </summary>
    public static void Abandon(WorldState world, Settlement settlement, IReadOnlyList<EventId> causes)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(causes);

        var abandoned = world.Events.Add(new SettlementAbandoned(world.Events.NextId, world.Date, causes, settlement.Id));
        settlement.Abandon(abandoned.Id);
        SettlementFounding.RelinkLonelyPartners(world, settlement, abandoned.Id);
    }

    private static void MaybeSendSettlers(WorldState world, Settlement settlement, SeededRandom dice)
    {
        var biome = world.Map[settlement.Position.X, settlement.Position.Y].Biome;
        bool crowded = settlement.Population >= RegionFood.StablePopulation(biome) * 0.9;
        bool wellFed = settlement.Food >= settlement.Population * MonthsOfFoodToGrow;
        if (!crowded || !wellFed || !dice.Chance(SettlerChancePerMonth))
        {
            return;
        }

        int settlers = (int)(settlement.Population * SettlerShare);
        if (settlers < MinimumSettlers)
        {
            return;
        }

        var destination = SettlementPlacement.SettlerDestination(world, settlement.People, settlement.Position, dice);
        if (destination is not { } position)
        {
            return;
        }

        settlement.Population -= settlers;

        // Settlers take their share of the stored food with them.
        settlement.Food -= settlers * SettlementFounding.StartingFoodMonths;
        settlement.Food = Math.Max(0.0, settlement.Food);

        SettlementFounding.Found(world, settlement.People, position, settlers, settlement, dice);
    }

    // Turns an expected number such as 2.3 into 2 or 3, choosing 3 with
    // probability 0.3, so small settlements still grow and die on average.
    private static int RoundRandomly(double expected, SeededRandom dice)
    {
        int whole = (int)Math.Floor(expected);
        return whole + (dice.Chance(expected - whole) ? 1 : 0);
    }
}
