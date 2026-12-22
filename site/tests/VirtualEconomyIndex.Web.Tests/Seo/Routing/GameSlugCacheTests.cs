using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Seo.Routing;

public sealed class GameSlugCacheTests
{
    [Fact]
    public void A_released_game_slug_is_a_hit_and_an_unknown_slug_is_a_miss()
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var cache = GameSlugCacheFactory.Create(query, new FakeTimeProvider());

        Assert.True(cache.Contains("cs2"));
        Assert.False(cache.Contains("dota2"));
    }

    [Fact]
    public void The_default_cache_age_is_600_seconds()
    {
        Assert.Equal(600, new RoutingOptions().GameSlugCacheSeconds);
    }

    [Fact]
    public void The_set_is_reloaded_only_after_the_configured_age()
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var timeProvider = new FakeTimeProvider();
        var cache = GameSlugCacheFactory.Create(query, timeProvider);
        Assert.True(cache.Contains("cs2"));

        query.Slugs.Add("valorant");
        timeProvider.Advance(TimeSpan.FromSeconds(599));
        Assert.False(cache.Contains("valorant"));
        Assert.Equal(1, query.CallCount);

        timeProvider.Advance(TimeSpan.FromSeconds(1));
        Assert.True(cache.Contains("valorant"));
        Assert.Equal(2, query.CallCount);
    }

    [Fact]
    public void The_configured_cache_age_replaces_the_default()
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var timeProvider = new FakeTimeProvider();
        var cache = GameSlugCacheFactory.Create(query, timeProvider, new RoutingOptions { GameSlugCacheSeconds = 60 });
        Assert.True(cache.Contains("cs2"));

        query.Slugs.Add("valorant");
        timeProvider.Advance(TimeSpan.FromSeconds(60));
        Assert.True(cache.Contains("valorant"));
    }

    [Fact]
    public void A_failed_reload_keeps_the_previous_set()
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var timeProvider = new FakeTimeProvider();
        var cache = GameSlugCacheFactory.Create(query, timeProvider);
        Assert.True(cache.Contains("cs2"));

        query.Fails = true;
        timeProvider.Advance(TimeSpan.FromSeconds(600));

        Assert.True(cache.Contains("cs2"));
        Assert.Equal(2, query.CallCount);
    }

    [Fact]
    public async Task A_request_during_the_first_load_waits_for_the_slugs()
    {
        using var loadStarted = new ManualResetEventSlim();
        using var loadMayFinish = new ManualResetEventSlim();
        var query = new FakeGameListQuery
        {
            BeforeAnswer = () =>
            {
                loadStarted.Set();
                loadMayFinish.Wait(TimeSpan.FromSeconds(10));
            },
        };
        query.Slugs.Add("cs2");
        var cache = GameSlugCacheFactory.Create(query, new FakeTimeProvider());

        var first = Task.Run(() => cache.Contains("cs2"));
        Assert.True(loadStarted.Wait(TimeSpan.FromSeconds(10)));
        var second = Task.Run(() => cache.Contains("cs2"));
        await Task.WhenAny(second, Task.Delay(TimeSpan.FromMilliseconds(200)));
        loadMayFinish.Set();

        Assert.True(await first);
        Assert.True(await second);
        Assert.Equal(1, query.CallCount);
    }

    [Fact]
    public void A_failed_first_load_lets_every_slug_through()
    {
        var query = new FakeGameListQuery { Fails = true };
        var timeProvider = new FakeTimeProvider();
        var cache = GameSlugCacheFactory.Create(query, timeProvider);

        Assert.True(cache.Contains("cs2"));

        query.Fails = false;
        query.Slugs.Add("cs2");
        timeProvider.Advance(TimeSpan.FromSeconds(600));

        Assert.True(cache.Contains("cs2"));
        Assert.False(cache.Contains("unknown"));
    }
}
