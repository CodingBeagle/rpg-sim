using RpgSim.World.History;
using RpgSim.World.Knowledge;
using RpgSim.World.Regions;
using RpgSim.World.Sites;

namespace RpgSim.World.Tests.Knowledge;

public sealed class KnowledgeStoreTests
{
    [Fact]
    public void When_full_the_least_interesting_fact_is_forgotten_but_pinned_ones_never_are()
    {
        var store = new KnowledgeStore(capacity: 2);
        store.LearnPinned(Place(site: 9, asOf: 0));
        store.Learn(News(id: 1, salience: 50));
        store.Learn(News(id: 2, salience: 10));

        bool kept = store.Learn(News(id: 3, salience: 30));

        Assert.True(kept);
        Assert.False(store.Knows(FactSubject.Of(new EventId(2))));
        Assert.True(store.Knows(FactSubject.Of(new SiteId(9))));
        Assert.Equal([new EventId(1), new EventId(3)], store.MostInteresting().OfType<EventFact>().Select(f => f.Event));
    }

    [Fact]
    public void Old_news_cannot_push_out_newer_news_of_the_same_interest()
    {
        var store = new KnowledgeStore(capacity: 1);
        store.Learn(News(id: 2, salience: 50, happened: 24));

        Assert.False(store.Learn(News(id: 1, salience: 50, happened: 12)));
        Assert.True(store.Knows(FactSubject.Of(new EventId(2))));
    }

    [Fact]
    public void Fresher_news_of_a_place_replaces_staler_news()
    {
        var store = new KnowledgeStore(capacity: 5);
        store.Learn(Place(site: 4, asOf: 10));

        Assert.False(store.WouldLearnFrom(Place(site: 4, asOf: 5)));
        Assert.True(store.Learn(Place(site: 4, asOf: 20)));
        Assert.Equal(GameDate.FromMonths(20), Assert.IsType<PlaceFact>(Assert.Single(store.Facts)).AsOf);
    }

    private static EventFact News(int id, int salience, int happened = 0) =>
        new(GameDate.FromMonths(happened), FactSource.FirstHand, 0, salience, new EventId(id), GameDate.FromMonths(happened));

    private static PlaceFact Place(int site, int asOf) =>
        new(GameDate.FromMonths(asOf), FactSource.FirstHand, 0, 25, new SiteId(site), new RegionPosition(site, 0), 100, 50.0, GameDate.FromMonths(asOf));
}
