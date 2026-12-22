using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob.IndexBackcastJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexBackcastJob;

/// <summary><c>IndexBackcastJob</c> with an in-memory store. The index holds 2 units of variant 1 and 3 of variant 2.</summary>
public sealed class IndexBackcastJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly FirstDaily = new(2026, 12, 20);

    private readonly StubStore store = new();
    private readonly StubCacheWriter cacheWriter = new();

    [Fact]
    public async Task Every_day_before_the_first_daily_value_is_the_calculators_value_of_that_day()
    {
        store.Indexes.Add(new BackcastIndex(1, "test", 0.05m, 1000m, FirstDaily));
        store.AddConstituents(isCurrent: true);
        store.AddCloses(1, new DateOnly(2026, 12, 17), 10m, 11m, 12m, 99m);
        store.AddCloses(2, new DateOnly(2026, 12, 18), 10m, 10m, 99m);

        var result = await RunAsync();

        // Σ units × close ÷ 0.05. Variant 2 has no price on 17 December, so the history starts on the 18th.
        Assert.True(result.IsComplete);
        Assert.Equal(
            [(new DateOnly(2026, 12, 19), 1080m), (new DateOnly(2026, 12, 18), 1040m)],
            store.Written.Select(value => (value.Day, value.Value)));
        Assert.All(store.Written, value => Assert.Equal((100m, (short)2), (value.CoveragePercent, value.ConstituentCount)));
        Assert.Equal(["index:1"], cacheWriter.Tags);
    }

    [Fact]
    public async Task Without_a_daily_value_the_backcast_ends_on_the_day_of_the_constitution()
    {
        store.Indexes.Add(new BackcastIndex(1, "test", 0.05m, 1000m, null));
        store.AddConstituents(isCurrent: true);
        store.AddCloses(1, new DateOnly(2026, 12, 18), 10m, 10m, 10m);
        store.AddCloses(2, new DateOnly(2026, 12, 18), 10m, 10m, 10m);

        await RunAsync();

        Assert.Equal(new DateOnly(2026, 12, 19), store.Written.Max(value => value.Day));
    }

    [Fact]
    public async Task After_a_rebalance_the_first_constitution_is_restored_at_the_base_value()
    {
        // The divisor 7 belongs to later constituents; the first ones were worth 1000 at the closes of 19 December.
        store.Indexes.Add(new BackcastIndex(1, "test", 7m, 1000m, FirstDaily));
        store.AddConstituents(isCurrent: false);
        store.AddCloses(1, new DateOnly(2026, 12, 18), 5m, 10m);
        store.AddCloses(2, new DateOnly(2026, 12, 18), 10m, 10m);

        await RunAsync();

        Assert.Equal([1000m, 800m], store.Written.Select(value => value.Value));
    }

    [Fact]
    public async Task A_first_constitution_that_lost_constituents_is_not_backcast()
    {
        store.Indexes.Add(new BackcastIndex(1, "test", 7m, 1000m, FirstDaily));
        store.Constituents.Add(new FirstConstituent(1, FirstDaily, true, 2m, 1m));
        store.Constituents.Add(new FirstConstituent(2, FirstDaily, false, 3m, 0.6m));
        store.AddCloses(1, new DateOnly(2026, 12, 18), 5m, 10m);
        store.AddCloses(2, new DateOnly(2026, 12, 18), 10m, 10m);

        await RunAsync();

        Assert.Empty(store.Written);
        Assert.Empty(cacheWriter.Tags);
    }

    [Fact]
    public async Task An_index_without_constituents_is_passed_and_a_passed_deadline_continues_with_the_same_index()
    {
        store.Indexes.Add(new BackcastIndex(1, "test", 0.05m, 1000m, FirstDaily));
        Assert.True((await RunAsync()).IsComplete);
        Assert.Empty(store.Written);

        store.AddConstituents(isCurrent: true);
        store.AddCloses(1, new DateOnly(2026, 11, 1), [.. Enumerable.Repeat(10m, 49)]);
        store.AddCloses(2, new DateOnly(2026, 11, 1), [.. Enumerable.Repeat(10m, 49)]);

        var first = await RunAsync(secondsToDeadline: -1);

        Assert.False(first.IsComplete);
        Assert.Equal("1", first.SavedState);
        Assert.Equal(30, store.Written.Count);
        store.Indexes[0] = store.Indexes[0] with { FirstDailyDay = store.Written.Min(value => value.Day) };
        Assert.True((await RunAsync(first.SavedState)).IsComplete);
        Assert.Equal(49, store.Written.Count);
    }

    [Fact]
    public void The_fragment_holds_the_schedule_and_the_settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexBackcastJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "IndexBackcastJob");
        Assert.False(schedule.Enabled); // Off together with HistoryBackcastJob: its values are final and carry no history basis.
        Assert.Equal(3600, schedule.IntervalSeconds);
        Assert.Equal(365, configuration.GetSection(IndexBackcastJobOptions.SectionName).Get<IndexBackcastJobOptions>()!.MaximumDays);
    }

    private Task<JobStepResult> RunAsync(string? savedState = null, int secondsToDeadline = 45)
    {
        var job = new Job(
            store,
            cacheWriter,
            Options.Create(new IndexBackcastJobOptions { MaximumDays = 3650, DaysPerBatch = 30 }),
            Options.Create(new IndexCalculationJobOptions { MinimumCoveragePercent = 90, DecimalPlaces = 2, MaximumCarryForwardDays = 7 }),
            new FakeTimeProvider(new DateTimeOffset(Now)),
            NullLogger<Job>.Instance);
        return job.RunStepAsync(new JobStepContext(1, Now, Now.AddSeconds(secondsToDeadline), Now, null, savedState), CancellationToken.None);
    }

    private sealed class StubStore : IIndexBackcastStore
    {
        public List<BackcastIndex> Indexes { get; } = [];

        public List<FirstConstituent> Constituents { get; } = [];

        public List<VariantClose> Closes { get; } = [];

        public List<BackcastIndexValue> Written { get; } = [];

        public void AddConstituents(bool isCurrent) => Constituents.AddRange(
            [new FirstConstituent(1, FirstDaily, isCurrent, 2m, 0.4m), new FirstConstituent(2, FirstDaily, isCurrent, 3m, 0.6m)]);

        public void AddCloses(int variant, DateOnly from, params decimal[] prices) =>
            Closes.AddRange(prices.Select((price, offset) => new VariantClose(variant, from.AddDays(offset), price)));

        public Task<IReadOnlyList<BackcastIndex>> ReadIndexesAsync(short fromIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<BackcastIndex>>([.. Indexes.Where(index => index.Identifier >= fromIdentifier)]);

        public Task<IReadOnlyList<FirstConstituent>> ReadFirstConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FirstConstituent>>(Constituents);

        public Task<IReadOnlyList<VariantClose>> ReadClosesAsync(IReadOnlyList<int> variantIdentifiers, DateOnly fromDay, DateOnly toDay, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VariantClose>>([.. Closes.Where(close => close.PriceDate >= fromDay && close.PriceDate <= toDay)]);

        public Task InsertAsync(short indexIdentifier, IReadOnlyList<BackcastIndexValue> values, CancellationToken cancellationToken)
        {
            Written.AddRange(values);
            return Task.CompletedTask;
        }
    }

    private sealed class StubCacheWriter : ICacheInvalidationEventWriter
    {
        public List<string> Tags { get; } = [];

        public Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
        {
            Tags.AddRange(tags);
            return Task.CompletedTask;
        }
    }
}
