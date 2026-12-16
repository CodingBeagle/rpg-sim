using RpgSim.Simulation.Conflict;
using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Conflict;

public sealed class HuntTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();
    private static readonly SiteId _ashfordId = new(0);
    private static readonly RegionPosition _ashford = new(2, 4);

    [Theory]
    [InlineData(0.0, HuntOutcome.MonsterSlain, Health.Healthy)]
    [InlineData(0.3, HuntOutcome.MonsterWounded, Health.Wounded)]
    [InlineData(0.6, HuntOutcome.PartyDrivenOff, Health.Healthy)]
    public void One_roll_decides_the_hunt(double roll, HuntOutcome outcome, Health health)
    {
        Assert.Equal((outcome, health), Hunts.Outcome(0.5, roll, Health.Healthy));
        Assert.Equal(Health.BadlyWounded, Hunts.Outcome(0.5, 0.3, Health.Wounded).MonsterHealth);
    }

    [Fact]
    public void A_party_is_the_hunter_its_companions_and_a_twentieth_of_its_town_against_a_monster_at_home()
    {
        var (world, hunter, _, _) = NewWorld();

        Assert.Equal(20, Hunts.Followers(world.SettlementById(_ashfordId)));
        Assert.Equal(10 + 10 + (20 * 10), Hunts.PartyStrength([hunter, hunter], 20, hunter.Kind), 9);
        Assert.Equal(1200 * 0.5 * 1.25, Hunts.MonsterStrength(_kinds.Get("dragon"), Health.Wounded), 9);
    }

    [Fact]
    public void A_slain_monster_dies_by_the_hunters_hand_and_part_of_its_hoard_goes_home()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        var ashford = world.SettlementById(_ashfordId);
        hunter.Position = lair.Position;

        var attack = Hunts.Resolve(world, hunter, lair, 0.0, [], new SeededRandom(1));

        Assert.Equal(HuntOutcome.MonsterSlain, attack.Outcome);
        Assert.Equal(21, attack.Fighters);
        Assert.False(dragon.IsAlive);
        var death = Assert.IsType<FigureKilled>(world.Events[dragon.DeathEvent!.Value]);
        Assert.Equal(hunter.Id, death.Killer);
        Assert.Equal([attack.Id], death.Causes);
        Assert.Equal(1000.0, attack.Gold, 9);
        Assert.Equal(3000.0, lair.Hoard, 9);
        Assert.Equal(hunter.IsAlive ? 400.0 : 0.0, hunter.Wealth, 9);
        Assert.Equal(500.0 + (hunter.IsAlive ? 600.0 : 1000.0), ashford.Wealth, 9);
    }

    [Fact]
    public void A_party_driven_off_loses_people_and_the_monster_holds_a_grudge_against_the_hunter()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        var companion = AddResident(world);
        companion.Following = hunter.Id;
        companion.Position = hunter.Position = lair.Position;

        var attack = Hunts.Resolve(world, hunter, lair, 0.99, [], new SeededRandom(1));

        Assert.Equal(HuntOutcome.PartyDrivenOff, attack.Outcome);
        Assert.Equal([companion.Id], attack.Companions);
        Assert.InRange(attack.Killed, 6, 17);
        Assert.Equal(400 - attack.Killed + world.Events.All.OfType<FigureKilled>().Count(), world.SettlementById(_ashfordId).Population);
        Assert.True(dragon.IsAlive);
        Assert.Null(companion.Following);
        if (hunter.IsAlive)
        {
            Assert.Equal(new Grudge(hunter.Id, Harm.Attacked, attack.Id, Grudges.Strength(dragon, Harm.Attacked)), Assert.Single(dragon.Grudges));
        }
    }

    [Fact]
    public void A_hunter_with_a_grudge_sets_out_for_the_lair_it_knows_and_takes_those_who_share_the_grudge()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        var cause = new EventId(0);
        hunter.AddGrudge(new Grudge(dragon.Id, Harm.PartnerKilled, cause, 100));
        var avenger = AddResident(world);
        avenger.AddGrudge(new Grudge(dragon.Id, Harm.FriendKilled, cause, 50));
        var bystander = AddResident(world);
        hunter.Knowledge.Learn(KnowledgePhase.SeenLair(world, lair));

        var options = new HuntAction().Options(Context(world, hunter)).ToList();
        var option = Assert.Single(options);
        Assert.Equal(lair.Id, option.Target);

        world.Date = GameDate.FromMonths(13);
        var decision = Assert.IsType<TravelledToHunt>(new HuntAction().ToDecision(Context(world, hunter), option, 1.0, [], []));
        new HuntAction().Perform(Context(world, hunter), decision, hunter.Decisions.Record(decision));

        Assert.Equal([cause], decision.Causes);
        Assert.Equal(hunter.Id, avenger.Following);
        Assert.Null(bystander.Following);
        Assert.Equal(hunter.Position, avenger.Position);
        Assert.IsType<FollowedHunt>(Assert.Single(avenger.Decisions.Entries).Decision);
    }

    [Fact]
    public void Hunters_wait_at_a_lair_whose_monster_is_out_then_give_up()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        hunter.AddGrudge(new Grudge(dragon.Id, Harm.PartnerKilled, new EventId(0), 100));
        hunter.Knowledge.Learn(KnowledgePhase.SeenLair(world, lair));
        dragon.Position = new RegionPosition(0, 0);
        hunter.Position = new RegionPosition(lair.Position.X - 1, lair.Position.Y);
        hunter.Journey = new Journey(TravelledToHunt.ActionId, lair.Id, lair.Position, [lair.Position], new DecisionRef(hunter.Id, 0));
        hunter.Home = _ashfordId;

        for (int month = 13; month <= 17; month++)
        {
            world.Date = GameDate.FromMonths(month);
            DecisionPhase.Decide(world, hunter, new SeededRandom((ulong)month));
        }

        var log = hunter.Decisions.Entries.Select(e => e.Decision).ToList();
        Assert.All(log.Take(4), d => Assert.IsType<TravelledToHunt>(d));
        Assert.Equal([1, 0, 0, 0], log.Take(4).Select(d => ((TravelDecision)d).Path.Count));
        Assert.IsNotType<TravelledToHunt>(log[4]);
        Assert.Empty(world.Events.All.OfType<LairAttacked>());
    }

    [Fact]
    public void A_lair_heard_to_be_left_is_no_longer_a_hunting_ground()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        hunter.Knowledge.Learn(KnowledgePhase.SeenLair(world, lair));
        Assert.Single(Beliefs.KnownLairs(world, hunter));

        dragon.Died = world.Date;
        dragon.DeathEvent = world.Events.Add(new FigureKilled(world.Events.NextId, world.Date, [], dragon.Id, null, _ashfordId)).Id;
        hunter.Knowledge.Learn(new EventFact(world.Date, FactSource.FirstHand, 0, 90, dragon.DeathEvent.Value, world.Date));

        Assert.Empty(Beliefs.KnownLairs(world, hunter));
    }

    [Fact]
    public void A_monster_wants_to_raid_the_home_of_someone_it_holds_a_grudge_against()
    {
        var (world, hunter, dragon, lair) = NewWorld();
        dragon.Position = lair.Position;
        Beliefs.Sees(world, dragon, world.SettlementById(_ashfordId));
        var context = Context(world, dragon);
        double before = Assert.Single(new RaidAction().Options(context)).Score;

        dragon.AddGrudge(new Grudge(hunter.Id, Harm.Attacked, new EventId(0), 60));

        var raid = Assert.Single(new RaidAction().Options(Context(world, dragon)));
        Assert.Contains(raid.Contributions, c => c.Goal.Goal == World.Kinds.Goal.TakeRevenge && c.Serves == 1.0);
        Assert.True(raid.Score > before);
    }

    private static DecisionContext Context(WorldState world, Figure figure) =>
        new(world, figure, GoalWeights.For(world, figure), new SeededRandom(1));

    // Grassland: Ashford (400 humans, 500 gold) at (2, 4) with a brave hunter
    // at home, and a healthy dragon at home in its lair at (8, 4) on 4,000 gold.
    private static (WorldState World, Figure Hunter, Figure Dragon, Lair Lair) NewWorld()
    {
        var map = new RegionMap(16, 8);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                map[x, y] = new Region(100.0, 15.0, 800.0, Biome.Grassland);
            }
        }

        var world = new WorldState(map) { Date = GameDate.FromMonths(12) };
        var ashford = new Settlement(_ashfordId, "Ashford", _kinds.Get("human"), _ashford, 400, GameDate.Start) { Wealth = 500 };
        world.AddSettlement(ashford);

        var dragon = new Figure(
            world.NextFigureId, "Vyrnax", null, null, _kinds.Get("dragon"), GameDate.FromMonths(-1200), 3000 * GameDate.MonthsPerYear,
            new Personality([80, 90, 70, 50, 5, 10]), Sex.Male)
        {
            Position = new RegionPosition(8, 4),
        };
        world.AddFigure(dragon);
        var lair = new Lair(world.NextSiteId, "Vyrnax's Lair", dragon.Position, dragon.Id, GameDate.Start) { Hoard = 4000 };
        world.AddLair(lair);
        dragon.Home = lair.Id;

        var hunter = AddResident(world, courage: 100);
        return (world, hunter, dragon, lair);
    }

    private static Figure AddResident(WorldState world, int courage = 50)
    {
        var ashford = world.SettlementById(_ashfordId);
        var figure = new Figure(
            world.NextFigureId, $"Figure{world.Figures.Count}", _ashfordId, "Ashford", ashford.People, GameDate.FromMonths(-360),
            1000 * GameDate.MonthsPerYear, new Personality([50, 50, courage, 50, 50, 50]), Sex.Female)
        {
            Home = _ashfordId,
            Position = ashford.Position,
        };
        world.AddFigure(figure);
        ashford.AddResident(figure.Id);
        Beliefs.PinHome(world, figure, ashford);
        return figure;
    }
}
