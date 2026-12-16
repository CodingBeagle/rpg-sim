using RpgSim.Simulation.Conflict;
using RpgSim.Simulation.Decisions;
using RpgSim.Simulation.History;
using RpgSim.Simulation.Kinds;
using RpgSim.Simulation.Knowledge;
using RpgSim.Simulation.Randomness;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Tests.Conflict;

public sealed class RaidTests
{
    private static readonly KindCatalog _kinds = KindLoader.LoadBundled();
    private static readonly SiteId _ashfordId = new(0);
    private static readonly SiteId _elmbyId = new(1);

    [Theory]
    [InlineData(0.0, RaidOutcome.Burned, Health.Healthy)]
    [InlineData(0.3, RaidOutcome.Looted, Health.Healthy)]
    [InlineData(0.55, RaidOutcome.Repelled, Health.Wounded)]
    [InlineData(0.75, RaidOutcome.Repelled, Health.BadlyWounded)]
    [InlineData(0.95, RaidOutcome.RaiderSlain, Health.Healthy)]
    public void One_roll_decides_the_raid_by_how_far_it_falls_from_the_win_chance(double roll, RaidOutcome outcome, Health health)
    {
        Assert.Equal((outcome, health), Raids.Outcome(0.5, roll, Health.Healthy));
    }

    [Fact]
    public void A_burning_kills_many_takes_half_the_gold_to_the_hoard_and_leaves_grudges()
    {
        var (world, dragon, lair) = NewWorld(population: 400);
        var ashford = world.SettlementById(_ashfordId);
        var leader = AddResident(world);
        var partner = AddResident(world);
        var away = AddResident(world);
        Figure.Link(leader, RelationshipType.Partner, partner, RelationshipType.Partner);
        ashford.SetLeader(leader.Id);
        away.Position = new RegionPosition(6, 4);

        var raid = Raids.Resolve(world, dragon, ashford, 0.0, [], new SeededRandom(1));

        Assert.Equal(RaidOutcome.Burned, raid.Outcome);
        Assert.InRange(raid.Killed, 160, 280);
        Assert.Equal(400 - raid.Killed, ashford.Population);
        Assert.Equal(500.0, raid.Gold, 9);
        Assert.Equal(500.0, ashford.Wealth, 9);
        Assert.Equal(500.0, lair.Hoard, 9);
        Assert.True(away.IsAlive);

        // Every named death cites the raid and leaves grudges; every survivor lost a home.
        foreach (var killed in world.Events.All.OfType<FigureKilled>())
        {
            Assert.Equal([raid.Id], killed.Causes);
            Assert.Equal(dragon.Id, killed.Killer);
            Assert.DoesNotContain(killed.Figure, ashford.Residents);
        }

        Assert.All(ashford.Residents.Select(world.FigureById), survivor =>
            Assert.Contains(survivor.Grudges, g => g.Against == dragon.Id && g.Harm == Harm.HomeDestroyed && g.Cause == raid.Id));
        var promoted = Assert.Single(world.Events.All.OfType<FigureEmerged>());
        Assert.Equal([raid.Id], promoted.Causes);
        Assert.Contains(promoted.Figure, ashford.Residents);

        if (!leader.IsAlive && partner.IsAlive)
        {
            Assert.Contains(partner.Grudges, g => g.Harm == Harm.PartnerKilled);
        }
    }

    [Fact]
    public void A_settlement_left_with_too_few_people_is_abandoned_and_its_survivors_join_a_trade_partner()
    {
        var (world, dragon, _) = NewWorld(population: 12);
        var ashford = world.SettlementById(_ashfordId);
        int elmbyBefore = world.SettlementById(_elmbyId).Population;

        var raid = Raids.Resolve(world, dragon, ashford, 0.0, [], new SeededRandom(1));

        var abandoned = Assert.IsType<SettlementAbandoned>(world.Events[ashford.AbandonedBy!.Value]);
        Assert.Equal([raid.Id], abandoned.Causes);
        Assert.Equal(0, ashford.Population);
        Assert.Equal(elmbyBefore + 12 - raid.Killed, world.SettlementById(_elmbyId).Population);
        Assert.Equal(500.0, ashford.Wealth, 9);
        Assert.Equal(2, world.Events.All.OfType<FigureEmerged>().Count(e => e.Causes.Contains(raid.Id)));
    }

    [Fact]
    public void A_raider_can_be_slain_and_a_wounded_one_heals_one_step_every_six_months()
    {
        var (world, dragon, _) = NewWorld(population: 400);

        var repelled = Raids.Resolve(world, dragon, world.SettlementById(_ashfordId), 0.99, [], new SeededRandom(1));
        Assert.Equal(RaidOutcome.RaiderSlain, repelled.Outcome);
        Assert.False(dragon.IsAlive);
        var slain = Assert.Single(world.Events.All.OfType<FigureKilled>(), e => e.Figure == dragon.Id);
        Assert.Null(slain.Killer);
        Assert.Equal([repelled.Id], slain.Causes);

        var (healing, wounded, _) = NewWorld(population: 400);
        wounded.Health = Health.BadlyWounded;
        wounded.HealthSince = healing.Date;
        for (int month = 1; month <= 12; month++)
        {
            healing.Date = GameDate.FromMonths(healing.Date.MonthsSinceStart + 1);
            FigurePhase.Run(healing, new SeededRandom(1));
            Assert.Equal(month < 6 ? Health.BadlyWounded : month < 12 ? Health.Wounded : Health.Healthy, wounded.Health);
        }
    }

    [Fact]
    public void A_monster_at_its_lair_sees_nearby_settlements_and_is_offered_raids_on_them_unless_badly_wounded()
    {
        var (world, dragon, _) = NewWorld(population: 400, lair: new RegionPosition(5, 4));

        KnowledgePhase.WatchFromLairs(world);
        var options = new RaidAction().Options(new DecisionContext(world, dragon, GoalWeights.For(world, dragon), new SeededRandom(1))).ToList();

        Assert.Equal([_ashfordId, _elmbyId], options.Select(o => o.Target!.Value));
        dragon.Health = Health.BadlyWounded;
        Assert.Empty(new RaidAction().Options(new DecisionContext(world, dragon, GoalWeights.For(world, dragon), new SeededRandom(1))));
    }

    [Fact]
    public void A_raided_settlement_learns_who_raided_it_and_where_its_lair_is()
    {
        var (world, dragon, lair) = NewWorld(population: 400);
        var ashford = world.SettlementById(_ashfordId);

        var raid = Raids.Resolve(world, dragon, ashford, 0.5, [], new SeededRandom(1));
        KnowledgePhase.Witness(world, raid.Id, new SeededRandom(1));

        Assert.True(ashford.Knowledge.Knows(FactSubject.Of(raid.Id)));
        var known = Assert.Single(ashford.Knowledge.Places, p => p.Site == lair.Id);
        Assert.Equal(lair.Position, known.Position);
    }

    [Fact]
    public void Travellers_learn_of_lairs_they_pass_but_never_head_for_one()
    {
        var (world, _, lair) = NewWorld(population: 400, lair: new RegionPosition(5, 5));
        var traveller = AddResident(world);

        Beliefs.SeesLair(world, traveller, lair);

        Assert.Contains(traveller.Knowledge.Places, p => p.Site == lair.Id);
        Assert.DoesNotContain(Beliefs.KnownPlaces(world, traveller), p => p.Site == lair.Id);
    }

    // Grassland: Ashford (humans, 1000 gold) at (2, 4), its trade partner Elmby at (6, 4),
    // and a healthy dragon at home in its empty lair.
    private static (WorldState World, Figure Dragon, Lair Lair) NewWorld(int population, RegionPosition? lair = null)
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
        var humans = _kinds.Get("human");
        var ashford = new Settlement(_ashfordId, "Ashford", humans, new RegionPosition(2, 4), population, GameDate.Start) { Wealth = 1000 };
        var elmby = new Settlement(_elmbyId, "Elmby", humans, new RegionPosition(6, 4), 100, GameDate.Start) { Wealth = 1000 };
        world.AddSettlement(ashford);
        world.AddSettlement(elmby);
        ashford.AddTradePartner(_elmbyId);
        elmby.AddTradePartner(_ashfordId);

        var position = lair ?? new RegionPosition(12, 4);
        var dragon = new Figure(
            world.NextFigureId, "Vyrnax", null, null, _kinds.Get("dragon"), GameDate.FromMonths(-1200), 3000 * GameDate.MonthsPerYear,
            new Personality([80, 90, 70, 50, 5, 10]), Sex.Male)
        {
            Position = position,
        };
        world.AddFigure(dragon);
        var den = new Lair(world.NextSiteId, "Vyrnax's Lair", position, dragon.Id, GameDate.Start);
        world.AddLair(den);
        dragon.Home = den.Id;
        return (world, dragon, den);
    }

    private static Figure AddResident(WorldState world)
    {
        var ashford = world.SettlementById(_ashfordId);
        var figure = new Figure(
            world.NextFigureId, $"Figure{world.Figures.Count}", _ashfordId, "Ashford", ashford.People, GameDate.FromMonths(-360),
            1000 * GameDate.MonthsPerYear, new Personality([50, 50, 50, 50, 50, 50]), Sex.Female)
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
