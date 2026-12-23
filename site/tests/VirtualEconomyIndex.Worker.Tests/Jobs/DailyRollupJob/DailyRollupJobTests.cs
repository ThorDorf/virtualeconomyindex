using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.DailyRollupJob.DailyRollupJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DailyRollupJob;

/// <summary>The range and order rules of <c>DailyRollupJob</c> and <c>DailyRollupRecomputer</c> on fake writers (ING-025).</summary>
public sealed class DailyRollupJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 0, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public async Task The_job_recomputes_yesterday_and_today_oldest_first_and_completes_in_one_step()
    {
        var harness = new Harness();

        var result = await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(2, result.ProcessedCount);
        Assert.Equal(
            ["rollup 2026-12-31", "reference 2026-12-31", "rollup 2027-01-01", "reference 2027-01-01"],
            harness.CallLog);
        Assert.Contains("10 rows", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Today_waits_for_the_next_step_when_there_is_no_time_left_after_yesterday()
    {
        var harness = new Harness();

        var first = await harness.Job.RunStepAsync(harness.Context() with { DeadlineUtc = Now.AddSeconds(-1) }, CancellationToken.None);
        var second = await harness.Job.RunStepAsync(harness.Context() with { SavedState = first.SavedState }, CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.True(second.IsComplete);
        Assert.Equal(
            ["rollup 2026-12-31", "reference 2026-12-31", "rollup 2027-01-01", "reference 2027-01-01"],
            harness.CallLog);
    }

    [Fact]
    public async Task Only_the_current_day_is_marked_as_today_so_listed_value_of_yesterday_is_not_overwritten()
    {
        var harness = new Harness();

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Equal([(new DateOnly(2026, 12, 31), false), (Today, true)], harness.ReferenceWriter.Upserts);
    }

    [Fact]
    public async Task The_day_is_the_utc_day_even_just_before_midnight()
    {
        var harness = new Harness(new DateTime(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc));

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Equal([new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 31)], harness.RollupWriter.RollUps.Select(rollUp => rollUp.FromDate));
        Assert.Equal(new DateOnly(2026, 12, 31), harness.ReferenceWriter.Upserts[^1].Date);
        Assert.True(harness.ReferenceWriter.Upserts[^1].IsToday);
    }

    [Fact]
    public async Task The_recomputer_calls_both_writers_once_per_day_and_sums_the_rows()
    {
        var harness = new Harness();

        var rowCount = await harness.Recomputer.RecomputeAsync(Today.AddDays(-3), Today, CancellationToken.None);

        Assert.Equal(4 * (2 + 3), rowCount);
        Assert.All(harness.RollupWriter.RollUps, rollUp => Assert.Equal(rollUp.FromDate, rollUp.ToDateInclusive));
        Assert.Equal(4, harness.RollupWriter.RollUps.Count);
        Assert.Equal(4, harness.ReferenceWriter.Upserts.Count);
    }

    [Fact]
    public async Task The_recomputer_does_nothing_for_a_range_that_ends_before_it_starts()
    {
        var harness = new Harness();

        var rowCount = await harness.Recomputer.RecomputeAsync(Today, Today.AddDays(-1), CancellationToken.None);

        Assert.Equal(0, rowCount);
        Assert.Empty(harness.CallLog);
    }

    [Fact]
    public async Task A_failure_of_a_writer_is_thrown_so_the_runner_records_it()
    {
        var harness = new Harness(referenceWriterFailure: new InvalidOperationException("The database is unavailable."));

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Job.RunStepAsync(harness.Context(), CancellationToken.None));
    }

    [Fact]
    public void The_fragment_sets_the_interval_of_3600_seconds_and_no_other_schedule_key()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.DailyRollupJob.json"), optional: false)
            .Build();

        var section = configuration.GetSection("Jobs:DailyRollupJob");

        var schedule = JobScheduleReader.Read(configuration, "DailyRollupJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(3600, schedule.IntervalSeconds);
        Assert.Equal("3600", section["IntervalSeconds"]);
        Assert.Null(section["DailyAtUtc"]);
    }

    [Fact]
    public void The_module_registers_the_job_and_the_recomputer()
    {
        var services = new ServiceCollection();

        new DailyRollupJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(DailyRollupRecomputer));
        Assert.IsAssignableFrom<IFeatureModule>(new DailyRollupJobModule());
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class ThrowingReferenceWriter(Exception failure) : IReferencePriceDailyWriter
    {
        public Task<int> UpsertAsync(DateOnly priceDate, bool isToday, CancellationToken cancellationToken) => throw failure;
    }

    private sealed class Harness
    {
        private readonly DateTime now;

        public Harness(DateTime? now = null, Exception? referenceWriterFailure = null)
        {
            this.now = now ?? Now;
            RollupWriter = new FakeDailyRollupWriter(CallLog);
            ReferenceWriter = new FakeReferencePriceDailyWriter(CallLog);
            var timeProvider = new FakeTimeProvider(this.now);
            Recomputer = new DailyRollupRecomputer(
                RollupWriter,
                referenceWriterFailure is null ? ReferenceWriter : new ThrowingReferenceWriter(referenceWriterFailure),
                timeProvider,
                NullLogger<DailyRollupRecomputer>.Instance);
            Job = new Job(Recomputer, timeProvider, NullLogger<Job>.Instance);
        }

        public List<string> CallLog { get; } = [];

        public FakeDailyRollupWriter RollupWriter { get; }

        public FakeReferencePriceDailyWriter ReferenceWriter { get; }

        public DailyRollupRecomputer Recomputer { get; }

        public Job Job { get; }

        public JobStepContext Context() => new(1, now, now.AddMinutes(1), now, null, null);
    }
}
