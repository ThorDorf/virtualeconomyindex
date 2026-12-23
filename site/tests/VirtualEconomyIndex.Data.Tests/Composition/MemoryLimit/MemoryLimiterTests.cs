using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition.MemoryLimit;

namespace VirtualEconomyIndex.Data.Tests.Composition.MemoryLimit;

public sealed class MemoryLimiterTests : IDisposable
{
    private const long Megabyte = 1024 * 1024;

    private readonly MemoryCache cache = new(new MemoryCacheOptions());
    private readonly FakeTimeProvider time = new();
    private readonly FakeHeap heap = new();
    private readonly MemoryLimiter limiter;

    public MemoryLimiterTests()
    {
        limiter = new MemoryLimiter(
            heap,
            cache,
            Options.Create(new MemoryLimitOptions { CollectAboveMegabytes = 200, KeepAtMostMegabytes = 100, MinimumSecondsBetween = 20, DroppedAnswersPercent = 50 }),
            time,
            NullLogger<MemoryLimiter>.Instance);
        for (var number = 0; number < 10; number++)
        {
            cache.Set(number, "answer");
        }
    }

    public void Dispose() => cache.Dispose();

    [Fact]
    public void NothingHappensBelowTheLimit()
    {
        heap.UsedBytes = 200 * Megabyte;

        limiter.ClearUpWhenNeeded();

        Assert.Equal(0, heap.CollectionCount);
        Assert.Equal(10, cache.Count);
    }

    [Fact]
    public void WhatIsNoLongerUsedGoesFirstAndTheAnswersStay()
    {
        heap.UsedBytes = 201 * Megabyte;
        heap.UsedAfterCollection = 90 * Megabyte;

        limiter.ClearUpWhenNeeded();

        Assert.Equal(1, heap.CollectionCount);
        Assert.Equal(10, cache.Count);
    }

    [Fact]
    public void AnswersAreDroppedWhenTooMuchIsStillInUse()
    {
        heap.UsedBytes = 201 * Megabyte;
        heap.UsedAfterCollection = 150 * Megabyte;

        limiter.ClearUpWhenNeeded();

        Assert.Equal(2, heap.CollectionCount);
        Assert.Equal(5, cache.Count);
    }

    [Fact]
    public void ItWaitsBetweenTwoTimes()
    {
        heap.UsedBytes = 201 * Megabyte;
        heap.UsedAfterCollection = 90 * Megabyte;
        limiter.ClearUpWhenNeeded();
        heap.UsedBytes = 201 * Megabyte;

        time.Advance(TimeSpan.FromSeconds(19));
        limiter.ClearUpWhenNeeded();
        Assert.Equal(1, heap.CollectionCount);

        time.Advance(TimeSpan.FromSeconds(1));
        limiter.ClearUpWhenNeeded();
        Assert.Equal(2, heap.CollectionCount);
    }

    private sealed class FakeHeap : IManagedHeap
    {
        public long UsedBytes { get; set; }

        public long UsedAfterCollection { get; set; }

        public int CollectionCount { get; private set; }

        public void Collect()
        {
            CollectionCount++;
            UsedBytes = UsedAfterCollection;
        }
    }
}
