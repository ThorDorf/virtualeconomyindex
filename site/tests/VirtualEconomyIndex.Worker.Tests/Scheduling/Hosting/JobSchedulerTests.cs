using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Scheduling.Running;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

public sealed class JobSchedulerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    private static JobScheduler CreateScheduler(IReadOnlyDictionary<string, string?> settings, params string[] jobNames)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource(jobNames.Select(name => (IBackgroundJob)ScriptedJob.Completing(name)).ToList()));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        services.AddOptions<JobRunnerOptions>().Bind(configuration.GetSection(JobRunnerOptions.SectionName));
        var provider = services.BuildServiceProvider();
        return new JobScheduler(new JobRegistry(provider.GetRequiredService<IServiceScopeFactory>()), configuration, provider.GetRequiredService<IOptionsMonitor<JobRunnerOptions>>());
    }

    [Fact]
    public void Due_jobs_are_ordered_by_due_time_then_by_name()
    {
        var scheduler = CreateScheduler(
            new Dictionary<string, string?>
            {
                ["Jobs:AlphaJob:IntervalSeconds"] = "60",
                ["Jobs:BravoJob:IntervalSeconds"] = "60",
                ["Jobs:CharlieJob:IntervalSeconds"] = "60",
                ["Jobs:DeltaJob:IntervalSeconds"] = "60",
                ["Jobs:EchoJob:DailyAtUtc"] = "11:00",
            },
            "DeltaJob", "CharlieJob", "BravoJob", "AlphaJob", "EchoJob");
        var snapshots = new Dictionary<string, JobProgressSnapshot>
        {
            ["AlphaJob"] = new(false, null, NowUtc.AddSeconds(-100), NowUtc.AddDays(-1)),
            ["BravoJob"] = new(true, NowUtc.AddSeconds(-300), NowUtc.AddSeconds(-10), NowUtc.AddDays(-1)),
            ["CharlieJob"] = new(false, null, NowUtc.AddSeconds(-10), NowUtc.AddDays(-1)),
            ["DeltaJob"] = new(false, null, NowUtc.AddSeconds(-100), NowUtc.AddDays(-1)),
            ["EchoJob"] = new(false, null, NowUtc.AddDays(-1), NowUtc.AddDays(-2)),
        };

        var due = scheduler.GetDueJobs(snapshots, NowUtc);

        Assert.Equal(["EchoJob", "BravoJob", "AlphaJob", "DeltaJob"], due.Select(job => job.JobName));
        Assert.Equal(NowUtc.AddHours(-1), due[0].DueSinceUtc);
    }

    [Fact]
    public void First_jobs_go_before_the_others_and_last_jobs_after_them()
    {
        var scheduler = CreateScheduler(
            new Dictionary<string, string?>
            {
                ["Jobs:FirstJobs:0"] = "ConnectorPollingJob:*",
                ["Jobs:FirstJobs:1"] = "ReferencePriceJob",
                ["Jobs:LastJobs:0"] = "*HistoryImportJob",
                ["Jobs:LastJobs:1"] = "ConnectorPollingJob:Slow",
                ["Jobs:LastJobMaximumWaitSeconds"] = "900",
                ["Jobs:CardHistoryImportJob:IntervalSeconds"] = "60",
                ["Jobs:OtherJob:IntervalSeconds"] = "60",
                ["Jobs:ReferencePriceJob:IntervalSeconds"] = "60",
                ["Jobs:ConnectorPollingJob:Shop:IntervalSeconds"] = "60",
                ["Jobs:ConnectorPollingJob:Slow:IntervalSeconds"] = "60",
            },
            "CardHistoryImportJob", "OtherJob", "ReferencePriceJob", "ConnectorPollingJob:Shop", "ConnectorPollingJob:Slow");
        var snapshots = new Dictionary<string, JobProgressSnapshot>
        {
            ["CardHistoryImportJob"] = new(true, NowUtc.AddSeconds(-900), null, NowUtc.AddDays(-1)),
            ["OtherJob"] = new(true, NowUtc.AddSeconds(-2000), null, NowUtc.AddDays(-1)),
            ["ReferencePriceJob"] = new(true, NowUtc.AddSeconds(-20), null, NowUtc.AddDays(-1)),
            ["ConnectorPollingJob:Shop"] = new(true, NowUtc.AddSeconds(-10), null, NowUtc.AddDays(-1)),
            ["ConnectorPollingJob:Slow"] = new(true, NowUtc.AddSeconds(-800), null, NowUtc.AddDays(-1)),
        };

        var due = scheduler.GetDueJobs(snapshots, NowUtc);

        Assert.Equal(
            ["ConnectorPollingJob:Shop", "ReferencePriceJob", "OtherJob", "CardHistoryImportJob", "ConnectorPollingJob:Slow"],
            due.Select(job => job.JobName));
        Assert.DoesNotContain(due, job => job.IsOverdue);
    }

    [Fact]
    public void The_last_job_that_waited_too_long_goes_first_and_only_one_in_a_call()
    {
        var scheduler = CreateScheduler(
            new Dictionary<string, string?>
            {
                ["Jobs:FirstJobs:0"] = "PriceJob",
                ["Jobs:LastJobs:0"] = "*HistoryImportJob",
                ["Jobs:LastJobMaximumWaitSeconds"] = "900",
                ["Jobs:PriceJob:IntervalSeconds"] = "60",
                ["Jobs:AlphaHistoryImportJob:IntervalSeconds"] = "60",
                ["Jobs:BravoHistoryImportJob:IntervalSeconds"] = "60",
            },
            "PriceJob", "AlphaHistoryImportJob", "BravoHistoryImportJob");
        var snapshots = new Dictionary<string, JobProgressSnapshot>
        {
            ["PriceJob"] = new(true, NowUtc.AddSeconds(-10), null, NowUtc.AddDays(-1)),
            ["AlphaHistoryImportJob"] = new(true, NowUtc.AddSeconds(-1000), null, NowUtc.AddDays(-1)),
            ["BravoHistoryImportJob"] = new(true, NowUtc.AddSeconds(-2000), null, NowUtc.AddDays(-1)),
        };

        var due = scheduler.GetDueJobs(snapshots, NowUtc);

        Assert.Equal(["BravoHistoryImportJob", "PriceJob", "AlphaHistoryImportJob"], due.Select(job => job.JobName));
        Assert.Equal("BravoHistoryImportJob", Assert.Single(due, job => job.IsOverdue).JobName);
    }

    [Theory]
    [InlineData(-60, "BravoJob")]
    [InlineData(-901, "AlphaJob")]
    public void A_failed_job_steps_back_for_a_while_and_then_gets_its_turn_again(int failedSeconds, string firstJobName)
    {
        var scheduler = CreateScheduler(
            new Dictionary<string, string?> { ["Jobs:AlphaJob:IntervalSeconds"] = "60", ["Jobs:BravoJob:IntervalSeconds"] = "60" },
            "AlphaJob",
            "BravoJob");
        var snapshots = new Dictionary<string, JobProgressSnapshot>
        {
            ["AlphaJob"] = new(false, NowUtc.AddSeconds(failedSeconds), null, NowUtc.AddDays(-1), HasFailed: true),
            ["BravoJob"] = new(false, null, NowUtc.AddSeconds(-90), NowUtc.AddDays(-1)),
        };

        Assert.Equal(firstJobName, scheduler.GetDueJobs(snapshots, NowUtc)[0].JobName);
    }

    [Theory]
    [InlineData(-180, true)]
    [InlineData(-179, false)]
    public void An_interval_job_starts_a_little_early_so_that_it_does_not_miss_every_second_call(int lastStartSeconds, bool isDue)
    {
        var scheduler = CreateScheduler(
            new Dictionary<string, string?> { ["Jobs:EarlyStartSeconds"] = "120", ["Jobs:AlphaJob:IntervalSeconds"] = "300" },
            "AlphaJob");
        var snapshots = new Dictionary<string, JobProgressSnapshot>
        {
            ["AlphaJob"] = new(false, null, NowUtc.AddSeconds(lastStartSeconds), NowUtc.AddDays(-1)),
        };

        Assert.Equal(isDue, scheduler.GetDueJobs(snapshots, NowUtc).Count == 1);
    }

    [Fact]
    public void A_job_without_a_snapshot_counts_as_first_seen_now()
    {
        var scheduler = CreateScheduler(new Dictionary<string, string?> { ["Jobs:AlphaJob:IntervalSeconds"] = "60" }, "AlphaJob");

        var due = scheduler.GetDueJobs(new Dictionary<string, JobProgressSnapshot>(), NowUtc);

        Assert.Equal(NowUtc, Assert.Single(due).DueSinceUtc);
    }

    [Fact]
    public void A_job_without_a_schedule_throws_with_its_name()
    {
        var scheduler = CreateScheduler(new Dictionary<string, string?>(), "UnscheduledJob");

        var exception = Assert.Throws<JobConfigurationException>(() => scheduler.ReadSchedules());

        Assert.Equal("UnscheduledJob", exception.JobName);
    }
}
