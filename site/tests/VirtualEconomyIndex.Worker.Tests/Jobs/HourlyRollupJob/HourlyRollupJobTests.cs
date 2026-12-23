using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob.HourlyRollupJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HourlyRollupJob;

/// <summary>The range and step rules of <c>HourlyRollupJob</c> and <c>HourlyRollupRecomputer</c> on a fake writer (ING-024).</summary>
public sealed class HourlyRollupJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 34, 56, DateTimeKind.Utc);
    private static readonly DateTime CurrentHour = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task The_first_run_starts_at_now_minus_the_raw_retention_floored_to_the_hour()
    {
        var harness = new Harness();

        var result = await harness.RunAsync(previousSuccessStartedAtUtc: null);

        Assert.True(result.IsComplete);
        Assert.Equal(CurrentHour.AddDays(-14), harness.Writer.RollUps[0].FromHourUtc);
        Assert.Equal(CurrentHour, harness.Writer.RollUps[^1].FromHourUtc);
        Assert.Equal(14 * 24 + 1, harness.Writer.RollUps.Count);
        Assert.Equal(14 * 24 + 1, result.ProcessedCount);
    }

    [Fact]
    public async Task A_later_run_starts_one_hour_before_the_previous_success_floored_to_the_hour()
    {
        var harness = new Harness();

        await harness.RunAsync(previousSuccessStartedAtUtc: new DateTime(2027, 1, 1, 11, 45, 0, DateTimeKind.Utc));

        Assert.Equal(
            [CurrentHour.AddHours(-2), CurrentHour.AddHours(-1), CurrentHour],
            harness.Writer.RollUps.Select(rollUp => rollUp.FromHourUtc).ToArray());
        Assert.All(harness.Writer.RollUps, rollUp => Assert.Equal(rollUp.FromHourUtc.AddHours(1), rollUp.ToHourExclusiveUtc));
    }

    [Fact]
    public async Task A_run_after_a_downtime_longer_than_the_raw_retention_starts_at_the_oldest_possible_hour()
    {
        var harness = new Harness(rawObservationDays: 2);

        await harness.RunAsync(previousSuccessStartedAtUtc: Now.AddDays(-60));

        Assert.Equal(CurrentHour.AddDays(-2), harness.Writer.RollUps[0].FromHourUtc);
    }

    [Fact]
    public async Task The_reference_prices_of_the_same_hours_are_written_in_one_call()
    {
        var harness = new Harness();

        var result = await harness.RunAsync(previousSuccessStartedAtUtc: Now.AddHours(-5));

        Assert.Equal([(CurrentHour.AddHours(-6), CurrentHour.AddHours(1))], harness.Writer.Snapshots);
        Assert.Contains("3 reference price rows", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_step_that_runs_out_of_time_saves_its_place_and_the_last_step_writes_the_snapshot_once()
    {
        var harness = new Harness();
        var previousSuccess = Now.AddHours(-3);

        // A deadline that has already passed: each step recomputes exactly one bucket.
        var first = await harness.RunAsync(previousSuccess, savedState: null, deadlineUtc: Now);
        Assert.False(first.IsComplete);
        Assert.NotNull(first.SavedState);
        Assert.Empty(harness.Writer.Snapshots);

        var step = first;
        var steps = 1;
        while (!step.IsComplete)
        {
            step = await harness.RunAsync(previousSuccess, step.SavedState, deadlineUtc: Now);
            steps++;
        }

        Assert.Equal(5, steps);
        Assert.Equal(CurrentHour.AddHours(-4), harness.Writer.RollUps[0].FromHourUtc);
        Assert.Equal(5, harness.Writer.RollUps.Select(rollUp => rollUp.FromHourUtc).Distinct().Count());
        Assert.Equal([(CurrentHour.AddHours(-4), CurrentHour.AddHours(1))], harness.Writer.Snapshots);
        Assert.Equal(5, step.ProcessedCount);
    }

    [Fact]
    public async Task A_failure_of_the_writer_is_thrown_so_the_runner_records_it()
    {
        var harness = new Harness(writer: new ThrowingWriter());

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.RunAsync(previousSuccessStartedAtUtc: null));
    }

    [Fact]
    public async Task The_recomputer_calls_the_writer_once_for_every_bucket_of_the_range_and_sums_the_rows()
    {
        var writer = new FakeHourlyRollupWriter { RowsPerRollUp = 5 };
        var recomputer = new HourlyRollupRecomputer(writer, new FakeTimeProvider(Now), NullLogger<HourlyRollupRecomputer>.Instance);

        var rowCount = await recomputer.RecomputeAsync(CurrentHour.AddHours(-3), CurrentHour, CancellationToken.None);

        Assert.Equal(20, rowCount);
        Assert.Equal(4, writer.RollUps.Count);
        Assert.Empty(writer.Snapshots);
    }

    [Fact]
    public async Task The_recomputer_does_nothing_for_a_range_that_ends_before_it_starts()
    {
        var writer = new FakeHourlyRollupWriter();
        var recomputer = new HourlyRollupRecomputer(writer, new FakeTimeProvider(Now), NullLogger<HourlyRollupRecomputer>.Instance);

        var rowCount = await recomputer.RecomputeAsync(CurrentHour, CurrentHour.AddHours(-1), CancellationToken.None);

        Assert.Equal(0, rowCount);
        Assert.Empty(writer.RollUps);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public async Task The_recomputer_rejects_times_that_are_not_whole_hours(int fromMinutes, int toMinutes)
    {
        var recomputer = new HourlyRollupRecomputer(
            new FakeHourlyRollupWriter(),
            new FakeTimeProvider(Now),
            NullLogger<HourlyRollupRecomputer>.Instance);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => recomputer.RecomputeAsync(CurrentHour.AddMinutes(fromMinutes), CurrentHour.AddHours(1).AddMinutes(toMinutes), CancellationToken.None));
    }

    [Fact]
    public void The_fragment_sets_the_interval_of_600_seconds_and_no_other_schedule_key()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HourlyRollupJob.json"), optional: false)
            .Build();

        var section = configuration.GetSection("Jobs:HourlyRollupJob");

        Assert.True(JobScheduleReader.Read(configuration, "HourlyRollupJob").Enabled);
        Assert.Equal("600", section["IntervalSeconds"]);
        Assert.Null(section["DailyAtUtc"]);
        Assert.Equal(600, JobScheduleReader.Read(configuration, "HourlyRollupJob").IntervalSeconds);
    }

    [Fact]
    public void The_module_registers_the_job_and_the_recomputer_and_the_default_retention_is_14_days()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        new HourlyRollupJobModule().Register(services, configuration, new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(HourlyRollupRecomputer));
        using var provider = services.BuildServiceProvider();
        Assert.Equal(14, provider.GetRequiredService<IOptions<HourlyRollupJobOptions>>().Value.RawObservationDays);
        Assert.IsAssignableFrom<IFeatureModule>(new HourlyRollupJobModule());
    }

    private sealed class ThrowingWriter : VirtualEconomyIndex.Data.Writers.IHourlyRollupWriter
    {
        public Task<int> RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken)
            => throw new InvalidOperationException("The database is unavailable.");

        public Task<int> SnapshotReferencePricesAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken)
            => throw new InvalidOperationException("The database is unavailable.");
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
        private readonly Job job;

        public Harness(int rawObservationDays = 14, VirtualEconomyIndex.Data.Writers.IHourlyRollupWriter? writer = null)
        {
            Writer = writer as FakeHourlyRollupWriter ?? new FakeHourlyRollupWriter();
            var timeProvider = new FakeTimeProvider(Now);
            var recomputer = new HourlyRollupRecomputer(
                writer ?? Writer,
                timeProvider,
                NullLogger<HourlyRollupRecomputer>.Instance);
            job = new Job(
                recomputer,
                writer ?? Writer,
                Options.Create(new HourlyRollupJobOptions { RawObservationDays = rawObservationDays }),
                timeProvider,
                NullLogger<Job>.Instance);
        }

        public FakeHourlyRollupWriter Writer { get; }

        public Task<JobStepResult> RunAsync(DateTime? previousSuccessStartedAtUtc, string? savedState = null, DateTime? deadlineUtc = null)
        {
            var context = new JobStepContext(1, Now, deadlineUtc ?? Now.AddHours(1), Now, previousSuccessStartedAtUtc, savedState);
            return job.RunStepAsync(context, CancellationToken.None);
        }
    }
}
