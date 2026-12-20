using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob.IndexDailyCloseJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDailyCloseJob;

/// <summary>The job shape, fragment, registration and step handling of <c>IndexDailyCloseJob</c> (ING-036, rule 3).</summary>
public sealed class IndexDailyCloseJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 0, 12, 0, DateTimeKind.Utc);

    [Fact]
    public async Task A_step_closes_yesterday_for_every_live_and_draft_index_and_completes()
    {
        var harness = TwoIndexHarness();
        harness.AddIndex(3, "cs2-retired", 1m, status: "Retired");
        var job = new Job(harness.Create(), new FakeTimeProvider(Now), NullLogger<Job>.Instance);

        var result = await job.RunStepAsync(Context(null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(2, result.ProcessedCount);
        Assert.Equal(
            "Close of 2026-12-31: cs2-first Final 1000 change none gate passed (priced 100%, 4 marketplaces); cs2-second Final 500 change none gate passed (priced 100%, 4 marketplaces)",
            result.Summary);
        Assert.Equal([new DateOnly(2026, 12, 31)], harness.DailyWriters.RolledUpDays);
        Assert.Equal("IndexDailyCloseJob", job.Name);
    }

    [Fact]
    public async Task A_failing_index_does_not_stop_the_others_and_the_run_fails()
    {
        var harness = TwoIndexHarness();
        harness.Store.ClosePrices.Remove(101);
        var job = new Job(harness.Create(), new FakeTimeProvider(Now), NullLogger<Job>.Instance);

        var exception = await Assert.ThrowsAsync<IndexDailyCloseException>(() => job.RunStepAsync(Context(null), CancellationToken.None));

        Assert.Contains("failed for the indexes 1", exception.Message, StringComparison.Ordinal);
        Assert.Contains("cs2-second Final 500", exception.Message, StringComparison.Ordinal);
        Assert.Single(harness.Store.DailyWrites);
    }

    [Fact]
    public async Task A_step_past_its_deadline_saves_its_place_and_the_next_step_continues()
    {
        var harness = TwoIndexHarness();
        var job = new Job(harness.Create(), new FakeTimeProvider(Now), NullLogger<Job>.Instance);

        var first = await job.RunStepAsync(new JobStepContext(1, Now, Now, Now, null, null), CancellationToken.None);
        var second = await new Job(harness.Create(), new FakeTimeProvider(Now.AddMinutes(5)), NullLogger<Job>.Instance)
            .RunStepAsync(Context(first.SavedState), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal(1, first.RemainingCount);
        Assert.True(second.IsComplete);
        Assert.Equal("Close of 2026-12-31: cs2-second Final 500 change none gate passed (priced 100%, 4 marketplaces)", second.Summary);
        Assert.Equal(2, harness.Store.DailyWrites.Count);
        Assert.All(harness.Store.DailyWrites, write => Assert.Equal(new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc), write.PeriodStartUtc));
    }

    [Fact]
    public void The_fragment_runs_the_job_daily_at_ten_past_midnight_with_the_documented_gate()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexDailyCloseJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "IndexDailyCloseJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(new TimeOnly(0, 10), schedule.DailyAtUtc);
        Assert.Null(schedule.IntervalSeconds);
        var gate = configuration.GetSection(IndexDailyCloseJobOptions.SectionName).Get<IndexDailyCloseJobOptions>()!;
        Assert.Equal(90, gate.MinimumPricedConstituentPercent);
        Assert.Equal(3, gate.MinimumLiveMarketplaces);
        Assert.Equal(8, gate.MaximumAbsoluteDailyChangePercent);
    }

    [Fact]
    public void The_module_registers_the_job_and_the_public_scoped_calculator()
    {
        var services = new ServiceCollection();

        new IndexDailyCloseJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(Job) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IndexDailyCloseCalculator) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.True(typeof(IndexDailyCloseCalculator).IsPublic);
        Assert.IsAssignableFrom<IFeatureModule>(new IndexDailyCloseJobModule());
    }

    private static JobStepContext Context(string? savedState) => new(1, Now, Now.AddSeconds(45), Now, null, savedState);

    private static CloseHarness TwoIndexHarness()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-first", 0.01m);
        harness.AddConstituent(1, 101, 1m, 1m, 10m);
        harness.AddIndex(2, "cs2-second", 0.1m);
        harness.AddConstituent(2, 102, 1m, 1m, 50m);
        return harness;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
