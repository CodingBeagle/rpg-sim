using RpgSim.World.History;
using RpgSim.World.Sites;

namespace RpgSim.Simulation.Knowledge;

/// <summary>
/// How interesting each kind of news is, from 0 (not news) to 100. More
/// interesting facts are passed on first and forgotten last, so they are
/// the ones that survive for centuries: a slain monster and a ruined
/// settlement most of all.
/// </summary>
public static class Salience
{
    /// <summary>
    /// How interesting it is that a place exists, and how big and rich it
    /// is: more than who leads where, so discovered places are remembered and
    /// passed on rather than pushed out by gossip about leaders.
    /// </summary>
    public const int Place = 55;

    /// <summary>
    /// News of an event at least this interesting becomes a tale, told for
    /// generations (see <see cref="Tales"/>): today a monster slain, a
    /// settlement burned or one abandoned.
    /// </summary>
    public const int Tale = 85;

    /// <summary>How interesting <paramref name="historyEvent"/> is as news; 0 means nobody passes it on.</summary>
    public static int Of(HistoryEvent historyEvent, WorldState world)
    {
        ArgumentNullException.ThrowIfNull(historyEvent);
        ArgumentNullException.ThrowIfNull(world);
        return historyEvent switch
        {
            LairAttacked { Outcome: HuntOutcome.MonsterSlain } => 95,
            SettlementRaided { Outcome: RaidOutcome.RaiderSlain } => 90,
            LairAttacked => 60,
            SettlementAbandoned => 90,
            SettlementRaided { Outcome: RaidOutcome.Burned } => 85,
            SettlementRaided { Outcome: RaidOutcome.Looted } => 70,
            SettlementRaided => 50,
            FamineStruck => 60,
            BecameLeader => 50,
            SettlementFounded => 40,
            FigureDied died when WasLeader(world, died) => 40,
            FigureKilled => 40,
            TradeBegan => 20,
            FigureDied => 15,
            FigureMoved => 15,
            PartnersJoined => 10,
            FigureTraded => 10,
            FigureEmerged => 10,
            FigureBorn => 5,
            FriendshipFormed => 3,
            _ => 0,
        };
    }

    // A leader's death leaves the seat to be filled, with the dead leader as the former one.
    private static bool WasLeader(WorldState world, FigureDied died) =>
        died.Home is { } home && world.SiteById(home) is Settlement settlement && settlement.FormerLeaderId == died.Figure;
}
