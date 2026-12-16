using RpgSim.World.History;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.History;

public sealed class EventLogTests
{
    [Fact]
    public void Events_are_kept_in_order_and_found_by_id()
    {
        var log = new EventLog();

        var first = log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(0), [], new SiteId(0)));
        var second = log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(5), [first.Id], new SiteId(1)));

        Assert.Equal([first, second], log.All);
        Assert.Equal(second, log[new EventId(1)]);
        Assert.Equal(new EventId(2), log.NextId);
    }

    [Fact]
    public void An_event_with_the_wrong_id_is_rejected()
    {
        var log = new EventLog();

        Assert.Throws<ArgumentException>(() =>
            log.Add(new SettlementAbandoned(new EventId(3), GameDate.FromMonths(0), [], new SiteId(0))));
    }

    [Fact]
    public void An_event_dated_before_the_last_one_is_rejected()
    {
        var log = new EventLog();
        log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(10), [], new SiteId(0)));

        Assert.Throws<ArgumentException>(() =>
            log.Add(new SettlementAbandoned(log.NextId, GameDate.FromMonths(9), [], new SiteId(0))));
    }

    [Fact]
    public void Events_list_the_sites_they_involve()
    {
        var founded = new SettlementFounded(new EventId(0), GameDate.Start, [], new SiteId(4), new SiteId(2), 30);
        var firstSettlement = new SettlementFounded(new EventId(1), GameDate.Start, [], new SiteId(5), null, 30);

        Assert.Equal([new SiteId(4), new SiteId(2)], founded.Sites);
        Assert.Equal([new SiteId(5)], firstSettlement.Sites);
    }
}
