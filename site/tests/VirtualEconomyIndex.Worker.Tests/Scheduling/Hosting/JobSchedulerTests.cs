using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

public sealed class JobSchedulerTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    private static JobScheduler CreateScheduler(IReadOnlyDictionary<string, string?> settings, params string[] jobNames)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource(jobNames.Select(name => (IBackgroundJob)ScriptedJob.Completing(name)).ToList()));
        var provider = services.BuildServiceProvider();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new JobScheduler(new JobRegistry(provider.GetRequiredService<IServiceScopeFactory>()), configuration);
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
