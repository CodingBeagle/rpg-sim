using RpgSim.World.Decisions;
using RpgSim.World.Figures;
using RpgSim.World.History;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Decisions;

public sealed class DecisionLogTests
{
    private static readonly FigureId _figure = new(0);

    [Fact]
    public void The_same_choice_month_after_month_is_one_entry_with_a_span()
    {
        var log = new DecisionLog();

        var first = log.Record(StayHome(month: 3));
        var again = log.Record(StayHome(month: 4, score: 0.61));
        log.Record(StayHome(month: 5));

        var entry = Assert.Single(log.Entries);
        Assert.Equal(GameDate.FromMonths(3), entry.From);
        Assert.Equal(GameDate.FromMonths(5), entry.Until);
        Assert.True(entry.IsSpan);
        Assert.Equal(first, again);
        Assert.Same(entry, log[first]);
    }

    [Fact]
    public void A_new_reason_or_a_gap_starts_a_new_entry()
    {
        var log = new DecisionLog();

        log.Record(StayHome(month: 3));
        log.Record(StayHome(month: 4, reason: "survive (always)"));
        var afterGap = log.Record(StayHome(month: 6, reason: "survive (always)"));

        Assert.Equal(3, log.Entries.Count);
        Assert.Equal(new DecisionRef(_figure, 2), afterGap);
        Assert.False(log.Entries[0].IsSpan);
    }

    [Fact]
    public void Decisions_must_be_recorded_in_date_order()
    {
        var log = new DecisionLog();
        log.Record(StayHome(month: 3));

        Assert.Throws<ArgumentException>(() => log.Record(StayHome(month: 3)));
    }

    private static StayedHome StayHome(int month, double score = 0.6, string reason = "protect home (loyalty 82)") =>
        new(_figure, GameDate.FromMonths(month), score, [], [reason], new SiteId(0));
}
