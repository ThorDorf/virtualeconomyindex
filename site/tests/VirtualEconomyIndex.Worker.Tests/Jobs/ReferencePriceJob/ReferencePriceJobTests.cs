using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob.Evidence;
using Job = VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob;

/// <summary>The selection, calculation, batching, step and invalidation rules of <c>ReferencePriceJob</c> on a fake store (ING-030).</summary>
public sealed class ReferencePriceJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 30, DateTimeKind.Utc);
    private static readonly DateTime SeenAt = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);
    private static readonly ReferencePriceRule Rule = new(TimeSpan.FromMinutes(360), 2.0m, 3.0m, 1);

    [Fact]
    public void A_run_without_a_previous_success_is_full()
    {
        Assert.True(Job.IsFullRun(Now, null, 30));
    }

    [Fact]
    public void A_run_in_the_same_window_as_the_previous_success_is_not_full_and_one_in_a_new_window_is()
    {
        Assert.False(Job.IsFullRun(Now, new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), 30));
        Assert.True(Job.IsFullRun(Now, new DateTime(2027, 1, 1, 11, 59, 59, DateTimeKind.Utc), 30));
        Assert.False(Job.IsFullRun(new DateTime(2027, 1, 1, 12, 29, 59, DateTimeKind.Utc), Now, 30));
        Assert.True(Job.IsFullRun(new DateTime(2027, 1, 1, 12, 30, 0, DateTimeKind.Utc), new DateTime(2027, 1, 1, 12, 25, 0, DateTimeKind.Utc), 30));
    }

    [Fact]
    public async Task The_first_run_is_full_and_reads_every_variant()
    {
        var harness = new Harness();
        harness.Store.Variants[1] = SeenAt.AddDays(-3);
        harness.Store.Variants[2] = SeenAt;

        var result = await harness.Job.RunStepAsync(harness.Context(previousSuccess: null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.All(harness.Store.ChangedSinceArguments, argument => Assert.Null(argument));
        Assert.Equal([1, 2], harness.Store.Upserts.Single().Select(row => row.VariantIdentifier));
        Assert.Contains("Recomputed 2 variants (full run)", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_later_run_reads_only_variants_changed_or_seen_since_the_previous_success_minus_60_seconds()
    {
        var harness = new Harness();
        var previousSuccess = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        harness.Store.Variants[1] = previousSuccess.AddSeconds(-61);
        harness.Store.Variants[2] = previousSuccess.AddSeconds(-60);
        harness.Store.Variants[3] = previousSuccess.AddMinutes(2);

        var result = await harness.Job.RunStepAsync(harness.Context(previousSuccess), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.All(harness.Store.ChangedSinceArguments, argument => Assert.Equal(previousSuccess.AddSeconds(-60), argument));
        Assert.Equal([2, 3], harness.Store.Upserts.Single().Select(row => row.VariantIdentifier));
        Assert.Contains("(changed run)", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Asks_older_than_the_maximum_age_are_not_read()
    {
        var harness = new Harness();
        harness.Store.Variants[1] = SeenAt;

        await harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None);

        Assert.Equal(new DateTime(2027, 1, 1, 6, 0, 30, DateTimeKind.Utc), harness.Store.OldestSeenArguments.Single());
    }

    [Fact]
    public void The_pinned_asks_give_the_median_range_counts_listed_value_and_spread_through_the_calculators()
    {
        var row = Job.Calculate(7, PinnedAsks(), Rule, Now, null);

        Assert.Equal(new ReferencePriceRow(7, 31.65m, 30.85m, 35.40m, 2, 4, 4.3760m, 165, 5741.45m, Now), row);
    }

    [Fact]
    public void Without_a_bid_the_spread_is_null()
    {
        var asks = PinnedAsks().Take(3).ToList();

        var row = Job.Calculate(7, asks, Rule, Now, null);

        Assert.Equal(31.20m, row.Price);
        Assert.Equal(3, row.MarketplaceCount);
        Assert.Null(row.SpreadPercent);
    }

    [Fact]
    public void An_ask_two_and_a_half_times_the_median_is_excluded_and_not_counted()
    {
        var asks = new List<ReferencePriceAskRow>
        {
            Ask(1, 31.20m, 12),
            Ask(2, 30.85m, 5),
            Ask(3, 32.10m, 8),
            Ask(4, 78.00m, 140),
        };

        var row = Job.Calculate(7, asks, Rule, Now, null);

        Assert.Equal(31.20m, row.Price);
        Assert.Equal(3, row.MarketplaceCount);
        Assert.Equal(32.10m, row.HighestPrice);
        Assert.Equal(25, row.TotalQuantity);
    }

    [Fact]
    public void No_asks_give_a_null_price_and_zero_counts()
    {
        var row = Job.Calculate(7, [], Rule, Now, null);

        Assert.Equal(new ReferencePriceRow(7, null, null, null, null, 0, null, 0, 0m, Now), row);
    }

    [Fact]
    public void A_null_quantity_is_eligible_and_counts_as_one_listing()
    {
        var row = Job.Calculate(7, [Ask(1, 10.00m, null)], Rule, Now, null);

        Assert.Equal(10.00m, row.Price);
        Assert.Equal(1, row.MarketplaceCount);
        Assert.Equal(1, row.TotalQuantity);
        Assert.Equal(10.00m, row.ListedValue);
    }

    [Fact]
    public void With_one_ask_the_previous_daily_close_judges_it()
    {
        var asks = new List<ReferencePriceAskRow> { Ask(1, 30.00m, 1) };

        Assert.Null(Job.Calculate(7, asks, Rule, Now, 10.00m).Price);
        Assert.Equal(30.00m, Job.Calculate(7, asks, Rule, Now, null).Price);
    }

    [Fact]
    public async Task A_step_that_reaches_its_deadline_saves_its_position_and_the_next_step_resumes_after_it()
    {
        var harness = new Harness(batchSize: 2);
        foreach (var variant in new[] { 1, 2, 3, 4, 5 })
        {
            harness.Store.Variants[variant] = SeenAt;
        }

        var first = await harness.Job.RunStepAsync(harness.Context(null, deadline: Now), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal(2, first.ProcessedCount);
        var state = JsonSerializer.Deserialize<ReferencePriceJobState>(first.SavedState!)!;
        Assert.Equal(2, state.LastVariantIdentifier);
        Assert.True(state.IsFullRun);

        var second = await harness.Job.RunStepAsync(harness.Context(null, savedState: first.SavedState), CancellationToken.None);

        Assert.True(second.IsComplete);
        Assert.Equal(3, second.ProcessedCount);
        Assert.Equal(["upsert 1,2", "upsert 3,4", "upsert 5"], harness.CallLog);
        Assert.Contains("Recomputed 5 variants", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Registered_steps_run_in_order_after_each_batch_write()
    {
        var harness = new Harness(batchSize: 2, stepOrders: [200, 100]);
        foreach (var variant in new[] { 1, 2, 3 })
        {
            harness.Store.Variants[variant] = SeenAt;
        }

        await harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None);

        Assert.Equal(
            ["upsert 1,2", "step 100 1,2 full=True", "step 200 1,2 full=True", "upsert 3", "step 100 3 full=True", "step 200 3 full=True"],
            harness.CallLog);
    }

    [Fact]
    public async Task No_changed_price_writes_no_event()
    {
        var harness = new Harness();
        harness.Store.Variants[1] = SeenAt;

        await harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None);

        Assert.Empty(harness.CacheWriter.Calls);
    }

    [Fact]
    public async Task At_most_the_maximum_changed_items_write_one_item_tag_each_without_an_edge_purge()
    {
        var harness = new Harness(maximumItemTags: 2);
        harness.Store.ChangedItems.Add(new ReferencePriceChangedItem(10, 1));
        harness.Store.ChangedItems.Add(new ReferencePriceChangedItem(11, 1));

        await harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None);

        var call = Assert.Single(harness.CacheWriter.Calls);
        Assert.Equal(["item:10", "item:11"], call.Tags);
        Assert.False(call.PurgesEdge);
    }

    [Fact]
    public async Task More_than_the_maximum_changed_items_write_one_prices_tag_per_game()
    {
        var harness = new Harness(maximumItemTags: 2);
        harness.Store.ChangedItems.Add(new ReferencePriceChangedItem(10, 1));
        harness.Store.ChangedItems.Add(new ReferencePriceChangedItem(11, 1));
        harness.Store.ChangedItems.Add(new ReferencePriceChangedItem(12, 2));

        await harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None);

        var call = Assert.Single(harness.CacheWriter.Calls);
        Assert.Equal(["prices:1", "prices:2"], call.Tags);
        Assert.False(call.PurgesEdge);
    }

    [Fact]
    public async Task A_failed_write_is_thrown_so_the_runner_records_it()
    {
        var harness = new Harness();
        harness.Store.Variants[1] = SeenAt;
        harness.Store.UpsertFailure = new InvalidOperationException("The database is unavailable.");

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Job.RunStepAsync(harness.Context(null), CancellationToken.None));
        Assert.Empty(harness.CacheWriter.Calls);
    }

    [Fact]
    public void The_fragment_sets_the_interval_of_300_seconds_and_the_documented_defaults()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ReferencePriceJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "ReferencePriceJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(300, schedule.IntervalSeconds);
        Assert.Null(configuration["Jobs:ReferencePriceJob:DailyAtUtc"]);
        var options = configuration.GetSection(ReferencePriceJobOptions.SectionName).Get<ReferencePriceJobOptions>()!;
        Assert.Equal(360, options.MaximumAgeMinutes);
        Assert.Equal(1, options.MinimumMarketplaces);
        Assert.Equal(2.0m, options.OutlierFactor);
        Assert.Equal(3.0m, options.TwoAskFactor);
        Assert.Equal(30, options.FullRecalculationMinutes);
        Assert.Equal(1000, options.BatchSize);
        Assert.Equal("500", configuration["Caching:MaximumItemTagsPerRun"]);
    }

    [Fact]
    public void The_module_registers_the_job_and_its_store()
    {
        var services = new ServiceCollection();

        new ReferencePriceJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IReferencePriceStore));
        Assert.IsAssignableFrom<IFeatureModule>(new ReferencePriceJobModule());
    }

    private static List<ReferencePriceAskRow> PinnedAsks() =>
    [
        Ask(1, 31.20m, 12),
        Ask(2, 30.85m, 5),
        Ask(3, 32.10m, 8),
        Ask(4, 35.40m, 140, 29.50m),
    ];

    private static ReferencePriceAskRow Ask(short marketplace, decimal price, int? quantity, decimal? bid = null) =>
        new(7, marketplace, price, quantity, bid, SeenAt);

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class Harness
    {
        private readonly DateTime now = Now;

        public Harness(int batchSize = 1000, int maximumItemTags = 500, int[]? stepOrders = null)
        {
            Store = new FakeReferencePriceStore(CallLog);
            var steps = (stepOrders ?? []).Select(order => new RecordingReferencePriceStep(order, CallLog)).ToList();
            Job = new Job(
                Store,
                new PriceEvidenceFilter(new FakePriceEvidenceStore(), Options.Create(new PriceEvidenceOptions())),
                CacheWriter,
                steps,
                Options.Create(new ReferencePriceJobOptions { BatchSize = batchSize }),
                Options.Create(new ReferencePriceJobCachingOptions { MaximumItemTagsPerRun = maximumItemTags }),
                new FakeTimeProvider(now),
                NullLogger<Job>.Instance);
        }

        public List<string> CallLog { get; } = [];

        public FakeReferencePriceStore Store { get; }

        public RecordingCacheInvalidationEventWriter CacheWriter { get; } = new();

        public Job Job { get; }

        public JobStepContext Context(DateTime? previousSuccess, DateTime? deadline = null, string? savedState = null) =>
            new(1, now, deadline ?? now.AddMinutes(1), now, previousSuccess, savedState);
    }
}
