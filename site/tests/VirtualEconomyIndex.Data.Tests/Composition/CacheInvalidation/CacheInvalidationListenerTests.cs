using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Composition.CacheInvalidation;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>FND-026 step 5: the listener with a fake event table, the real in-memory <c>HybridCache</c> and a recording output cache store.</summary>
public sealed class CacheInvalidationListenerTests
{
    [Fact]
    public async Task EventsBeforeTheFirstCallAreIgnored()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        harness.Reader.Insert("content", "home");

        await harness.CallAsync();
        await harness.CallAsync();

        Assert.Empty(harness.OutputCacheStore.EvictedTags);
        Assert.Equal(2, harness.Listener.LastSeenIdentifier);
    }

    [Fact]
    public async Task TwoEventsWithOneTagEvictOnce()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        await harness.CallAsync();
        harness.Reader.Insert("content", "content", "home");

        await harness.CallAsync();

        Assert.Equal(["content", "home"], harness.OutputCacheStore.EvictedTags);
        Assert.Equal(3, harness.Listener.LastSeenIdentifier);
    }

    [Fact]
    public async Task HandledEventsAreNotEvictedAgain()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        await harness.CallAsync();
        harness.Reader.Insert("content");
        await harness.CallAsync();

        await harness.CallAsync();

        Assert.Equal(["content"], harness.OutputCacheStore.EvictedTags);
    }

    [Fact]
    public async Task ACachedHybridCacheEntryIsRecomputedAfterItsTagsEvent()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        await harness.CallAsync();
        var computeCount = 0;
        async Task<int> ReadAsync() => await harness.HybridCache.GetOrCreateAsync(
            "glossary",
            _ => ValueTask.FromResult(++computeCount),
            tags: ["content"]);

        Assert.Equal(1, await ReadAsync());
        Assert.Equal(1, await ReadAsync());
        harness.Reader.Insert("prices:1");
        await harness.CallAsync();
        Assert.Equal(1, await ReadAsync());

        harness.Reader.Insert("content");
        await harness.CallAsync();

        Assert.Equal(2, await ReadAsync());
        Assert.Equal(2, computeCount);
    }

    [Fact]
    public async Task MoreEventsThanMaximumEventsPerCallAreAllHandledInOneCall()
    {
        await using var harness = new CacheInvalidationListenerHarness(maximumEventsPerCall: 2);
        await harness.CallAsync();
        harness.Reader.Insert("item:1", "item:2", "item:3", "item:4", "item:5");

        await harness.CallAsync();

        Assert.Equal(["item:1", "item:2", "item:3", "item:4", "item:5"], harness.OutputCacheStore.EvictedTags);
        Assert.Equal(5, harness.Listener.LastSeenIdentifier);
        Assert.Equal(3, harness.Reader.PageReadCount);
    }

    [Fact]
    public async Task AFailingReaderDoesNotThrowAndTheEventsAreHandledAtTheNextCall()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        await harness.CallAsync();
        harness.Reader.Insert("content");
        harness.Reader.Fails = true;

        await harness.CallAsync();

        Assert.Empty(harness.OutputCacheStore.EvictedTags);
        Assert.Equal(0, harness.Listener.LastSeenIdentifier);
        Assert.Equal([LogLevel.Warning], harness.Log.Levels);

        harness.Reader.Fails = false;
        await harness.CallAsync();

        Assert.Equal(["content"], harness.OutputCacheStore.EvictedTags);
        Assert.Equal(1, harness.Listener.LastSeenIdentifier);
    }

    [Fact]
    public async Task AFailingFirstCallIsRetriedAtTheNextCall()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        harness.Reader.Insert("content");
        harness.Reader.Fails = true;

        await harness.CallAsync();
        Assert.Null(harness.Listener.LastSeenIdentifier);

        harness.Reader.Fails = false;
        await harness.CallAsync();

        Assert.Equal(1, harness.Listener.LastSeenIdentifier);
        Assert.Empty(harness.OutputCacheStore.EvictedTags);
    }

    [Fact]
    public async Task FiveFailuresInARowLogOneError()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        harness.Reader.Fails = true;

        for (var call = 0; call < CacheInvalidationListener.ErrorAfterConsecutiveFailureCount + 1; call++)
        {
            await harness.CallAsync();
        }

        Assert.Equal(
            [LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Error, LogLevel.Warning],
            harness.Log.Levels);
    }

    [Fact]
    public async Task ASuccessResetsTheFailureCount()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        harness.Reader.Fails = true;
        for (var call = 0; call < CacheInvalidationListener.ErrorAfterConsecutiveFailureCount - 1; call++)
        {
            await harness.CallAsync();
        }

        harness.Reader.Fails = false;
        await harness.CallAsync();
        harness.Reader.Fails = true;
        await harness.CallAsync();

        Assert.DoesNotContain(LogLevel.Error, harness.Log.Levels);
    }

    [Fact]
    public async Task WithoutAnOutputCacheStoreOnlyTheHybridCacheIsEvicted()
    {
        await using var harness = new CacheInvalidationListenerHarness(withOutputCacheStore: false);
        await harness.CallAsync();
        harness.Reader.Insert("content");

        await harness.CallAsync();

        Assert.Equal(1, harness.Listener.LastSeenIdentifier);
        Assert.Empty(harness.Log.Levels);
    }

    [Fact]
    public async Task ACancelledCallDoesNotThrow()
    {
        await using var harness = new CacheInvalidationListenerHarness();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await harness.Listener.OnStepCompletedAsync(
            new(null, null, new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            cancellation.Token);

        Assert.Null(harness.Listener.LastSeenIdentifier);
    }
}
