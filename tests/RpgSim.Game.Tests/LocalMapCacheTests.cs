using RpgSim.World.Local;

namespace RpgSim.Game.Tests;

public sealed class LocalMapCacheTests
{
    [Fact]
    public void The_three_by_three_maps_around_the_character_are_loaded()
    {
        var cache = new LocalMapCache(AdventureTests.IslandField());

        cache.KeepAround(new SubRegionPosition(12, 12));

        Assert.Equal(9, cache.Loaded.Count);
        Assert.Contains(new SubRegionPosition(11, 11), cache.Loaded.Keys);
        Assert.Contains(new SubRegionPosition(13, 13), cache.Loaded.Keys);
    }

    [Fact]
    public void Moving_on_drops_the_maps_left_behind_and_keeps_the_shared_ones()
    {
        var cache = new LocalMapCache(AdventureTests.IslandField());
        cache.KeepAround(new SubRegionPosition(12, 12));
        var shared = cache.Loaded[new SubRegionPosition(13, 12)];

        cache.KeepAround(new SubRegionPosition(13, 12));

        Assert.Equal(9, cache.Loaded.Count);
        Assert.DoesNotContain(new SubRegionPosition(11, 12), cache.Loaded.Keys);
        Assert.Same(shared, cache.Loaded[new SubRegionPosition(13, 12)]);
    }
}
