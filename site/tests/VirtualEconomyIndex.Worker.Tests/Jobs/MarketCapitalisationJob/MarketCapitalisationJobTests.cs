using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.DailyRollupJob;
using Job = VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob.MarketCapitalisationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketCapitalisationJob;

/// <summary>The steps of <c>MarketCapitalisationJob</c> on a fake store (ING-033).</summary>
public sealed class MarketCapitalisationJobTests
{
    [Fact]
    public async Task The_hourly_row_is_stamped_with_the_start_of_the_hour_and_valued_from_the_current_prices_and_the_last_seven_days()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 12, 34, 56, DateTimeKind.Utc));
        harness.Store.GamesWithDailyClose.Add(1);

        var result = await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.All(harness.Store.HourlyRows, row =>
        {
            Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), row.SnapshotAtUtc);
            Assert.False(row.IsDailyClose);
        });
        Assert.Equal(160.00m, Assert.Single(harness.Store.HourlyRows, row => row.ScopeType == CapitalisationScopeType.Game).ListedValue);
        Assert.Equal([(new DateOnly(2026, 12, 26), new DateOnly(2027, 1, 1))], harness.Store.ListingTotalRanges);
        Assert.Empty(harness.Store.DailyCloseRows);
        Assert.Empty(harness.Rollups.RollUps);
        Assert.Contains("hourly rows", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_first_run_after_midnight_recomputes_yesterday_and_writes_the_daily_close_from_yesterdays_closes()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 20, 0, DateTimeKind.Utc));

        var result = await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal([(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31))], harness.Rollups.RollUps);
        Assert.Equal([new DateOnly(2026, 12, 31)], harness.Store.DailyCloseReadDates);
        Assert.Equal([(new DateOnly(2026, 12, 25), new DateOnly(2026, 12, 31))], harness.Store.ListingTotalRanges);
        Assert.All(harness.Store.DailyCloseRows, row =>
        {
            Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), row.SnapshotAtUtc);
            Assert.True(row.IsDailyClose);
        });
        Assert.Equal(CapitalisationScopeType.Game, harness.Store.DailyCloseRows[^1].ScopeType);
        Assert.DoesNotContain("current prices of game 1", harness.Store.CallLog);
    }

    [Fact]
    public async Task The_hour_of_the_daily_close_has_no_separate_hourly_row_because_both_share_one_primary_key()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 59, 0, DateTimeKind.Utc));

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.NotEmpty(harness.Store.DailyCloseRows);
        Assert.Empty(harness.Store.HourlyRows);
    }

    [Fact]
    public async Task A_run_later_in_the_day_writes_a_missing_daily_close_and_then_the_hourly_row()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 14, 5, 0, DateTimeKind.Utc));

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.NotEmpty(harness.Store.DailyCloseRows);
        Assert.NotEmpty(harness.Store.HourlyRows);
        Assert.Equal(
            [
                "daily closes of game 1 on 2026-12-31",
                "daily close upsert",
                "current prices of game 1",
                "hourly upsert",
            ],
            harness.Store.CallLog);
    }

    [Fact]
    public async Task An_existing_daily_close_is_not_written_again_and_yesterday_is_not_recomputed()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 20, 0, DateTimeKind.Utc));
        harness.Store.GamesWithDailyClose.Add(1);

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Empty(harness.Store.DailyCloseRows);
        Assert.Empty(harness.Rollups.RollUps);
        Assert.Empty(harness.Store.DailyCloseReadDates);
    }

    [Fact]
    public async Task The_daily_close_is_valued_from_yesterdays_closes_not_from_the_current_prices()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 20, 0, DateTimeKind.Utc));
        harness.Store.YesterdayCloses[1] = new CapitalisationPrice(100.00m, 2);
        harness.Store.YesterdayCloses.Remove(2);

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        // v1: 100.00 x median(4, 6, 8) = 600.00; v2 has no close yesterday.
        Assert.Equal(600.00m, Assert.Single(harness.Store.DailyCloseRows, row => row.ScopeType == CapitalisationScopeType.Game).ListedValue);
    }

    [Fact]
    public async Task A_step_that_reaches_its_deadline_stores_one_game_and_returns_the_state_to_continue_from()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 14, 5, 0, DateTimeKind.Utc), secondGame: true);
        harness.Store.GamesWithDailyClose.Add(1);
        harness.Store.GamesWithDailyClose.Add(2);

        var first = await harness.Job.RunStepAsync(harness.Context(deadline: harness.Now), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal(1, first.ProcessedCount);
        Assert.Equal(1, first.RemainingCount);
        Assert.Equal([1], harness.Store.HourlyRows.Where(row => row.ScopeType == CapitalisationScopeType.Game).Select(row => row.ScopeIdentifier));
    }

    [Fact]
    public async Task A_resumed_step_continues_after_the_last_game_and_keeps_the_hour_of_the_run_even_when_the_clock_moved_on()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 14, 59, 0, DateTimeKind.Utc), secondGame: true);
        harness.Store.GamesWithDailyClose.Add(1);
        harness.Store.GamesWithDailyClose.Add(2);
        var first = await harness.Job.RunStepAsync(harness.Context(deadline: harness.Now), CancellationToken.None);
        harness.Time.Advance(TimeSpan.FromMinutes(5));

        var second = await harness.Job.RunStepAsync(harness.Context(savedState: first.SavedState), CancellationToken.None);

        Assert.True(second.IsComplete);
        var gameRows = harness.Store.HourlyRows.Where(row => row.ScopeType == CapitalisationScopeType.Game).ToList();
        Assert.Equal([1, 2], gameRows.Select(row => row.ScopeIdentifier));
        Assert.All(harness.Store.HourlyRows, row => Assert.Equal(new DateTime(2027, 1, 1, 14, 0, 0, DateTimeKind.Utc), row.SnapshotAtUtc));
        Assert.Contains("2 games", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Recompute_daily_close_and_hourly_row_get_a_step_each_when_time_is_short()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 14, 5, 0, DateTimeKind.Utc));
        string? savedState = null;

        for (var step = 0; step < 2; step++)
        {
            var result = await harness.Job.RunStepAsync(harness.Context(savedState, harness.Now.AddTicks(-1)), CancellationToken.None);
            Assert.False(result.IsComplete);
            Assert.Equal(step == 0, harness.Store.DailyCloseRows.Count == 0);
            Assert.Empty(harness.Store.HourlyRows);
            savedState = result.SavedState;
        }

        harness.Store.GamesWithDailyClose.Add(1);
        var last = await harness.Job.RunStepAsync(harness.Context(savedState, harness.Now.AddTicks(-1)), CancellationToken.None);

        Assert.True(last.IsComplete);
        Assert.Single(harness.Rollups.RollUps);
        Assert.NotEmpty(harness.Store.HourlyRows);
        Assert.Contains("1 games", last.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Yesterday_is_recomputed_once_per_run_however_many_games_need_a_close()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 20, 0, DateTimeKind.Utc), secondGame: true);

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Single(harness.Rollups.RollUps);
        Assert.Equal(2, harness.Store.DailyCloseRows.Count(row => row.ScopeType == CapitalisationScopeType.Game));
    }

    [Fact]
    public async Task Rows_are_written_in_batches_of_at_most_the_configured_size_and_the_game_row_is_in_the_last_close_batch()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 0, 20, 0, DateTimeKind.Utc), batchSize: 2);

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Equal(2, harness.Store.CallLog.Count(entry => entry == "daily close upsert"));
        Assert.Equal(CapitalisationScopeType.Game, harness.Store.DailyCloseRows[^1].ScopeType);
    }

    [Fact]
    public async Task A_failure_of_the_store_is_thrown_so_the_runner_records_it()
    {
        var harness = new Harness(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        harness.Store.Catalogues.Clear();
        harness.Store.Catalogues[1] = null!;
        harness.Store.GamesWithDailyClose.Add(1);

        await Assert.ThrowsAnyAsync<Exception>(() => harness.Job.RunStepAsync(harness.Context(), CancellationToken.None));
    }

    [Fact]
    public void The_fragment_sets_the_interval_of_3600_seconds_and_the_two_thresholds()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MarketCapitalisationJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "MarketCapitalisationJob");
        var options = configuration.GetSection(MarketCapitalisationJobOptions.SectionName).Get<MarketCapitalisationJobOptions>()!;

        Assert.True(schedule.Enabled);
        Assert.Equal(3600, schedule.IntervalSeconds);
        Assert.Null(configuration["Jobs:MarketCapitalisationJob:DailyAtUtc"]);
        Assert.Equal(7, options.SupplyMedianDays);
        Assert.Equal(2, options.MinimumMarketplaces);
        Assert.Equal(1000, options.BatchSize);
        Assert.Equal(5000, options.VariantsPerStatement);
    }

    [Fact]
    public void The_module_registers_the_job_the_store_and_the_recomputer()
    {
        var services = new ServiceCollection();

        new MarketCapitalisationJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IMarketCapitalisationStore));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(DailyRollupRecomputer));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(VirtualEconomyIndex.Worker.Jobs.DailyRollupJob.DailyRollupJob));
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class Harness
    {
        public Harness(DateTime now, bool secondGame = false, int batchSize = 1000)
        {
            Now = now;
            Time = new FakeTimeProvider(now);
            Rollups = new FakeDailyRollupWriter(CallLog);
            var recomputer = new DailyRollupRecomputer(Rollups, new FakeReferencePriceDailyWriter(CallLog), Time, NullLogger<DailyRollupRecomputer>.Instance);

            Store.Catalogues[1] = Catalogue(1);
            if (secondGame)
            {
                Store.Catalogues[2] = Catalogue(2);
            }

            Store.CurrentPrices[1] = new CapitalisationPrice(10.00m, 3);
            Store.CurrentPrices[2] = new CapitalisationPrice(20.00m, 2);
            Store.YesterdayCloses[1] = new CapitalisationPrice(10.00m, 3);
            Store.YesterdayCloses[2] = new CapitalisationPrice(20.00m, 2);
            Store.ListingTotals[1] = [4, 6, 8];
            Store.ListingTotals[2] = [5, 5];

            Job = new Job(
                Store,
                recomputer,
                Options.Create(new MarketCapitalisationJobOptions { BatchSize = batchSize }),
                Time,
                NullLogger<Job>.Instance);
        }

        public DateTime Now { get; }

        public FakeTimeProvider Time { get; }

        public List<string> CallLog { get; } = [];

        public FakeDailyRollupWriter Rollups { get; }

        public FakeMarketCapitalisationStore Store { get; } = new();

        public Job Job { get; }

        public JobStepContext Context(string? savedState = null, DateTime? deadline = null) =>
            new(1, Now, deadline ?? Now.AddMinutes(10), Now, null, savedState);

        /// <summary>One item class 10 and one category 100 with two variants; game 2 has its own variant identifiers.</summary>
        private static CapitalisationCatalogue Catalogue(short game) => new(
            game,
            [10],
            [new CapitalisationCategoryRow(100, null)],
            [
                new CapitalisationVariantRow(game == 1 ? 1 : 1001, 10, 100, null),
                new CapitalisationVariantRow(game == 1 ? 2 : 1002, 10, 100, null),
            ]);
    }
}
