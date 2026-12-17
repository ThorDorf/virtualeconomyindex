using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// Reads the schedule of every job of <see cref="JobRegistry"/> with <see cref="JobScheduleReader"/> and says which jobs
/// are due, in order (architecture section 4.1 step 5). Not a hosted service: nothing runs on a timer (decision TECH-4).
/// </summary>
public sealed class JobScheduler(JobRegistry registry, IConfiguration configuration)
{
    /// <summary>The schedule of every job. Throws <see cref="JobConfigurationException"/> naming the first job without a valid schedule.</summary>
    public IReadOnlyList<JobScheduleOptions> ReadSchedules()
    {
        return registry.JobNames.Select(ReadSchedule).ToList();
    }

    /// <summary>The schedule of one job; throws <see cref="JobConfigurationException"/> when it is missing or invalid.</summary>
    public JobScheduleOptions ReadSchedule(string jobName)
    {
        return JobScheduleReader.Read(configuration, jobName);
    }

    /// <summary>
    /// The due jobs ordered by the time they became due, oldest first, then by name (ordinal). A job without a snapshot
    /// counts as first seen at <paramref name="nowUtc"/>.
    /// </summary>
    public IReadOnlyList<DueJob> GetDueJobs(IReadOnlyDictionary<string, JobProgressSnapshot> snapshots, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        var dueJobs = new List<DueJob>();
        foreach (var schedule in ReadSchedules())
        {
            var snapshot = snapshots.TryGetValue(schedule.Name, out var found)
                ? found
                : new JobProgressSnapshot(false, null, null, nowUtc);
            if (JobScheduleReader.GetDueSinceUtc(schedule, snapshot, nowUtc) is { } dueSinceUtc)
            {
                dueJobs.Add(new DueJob(schedule.Name, dueSinceUtc));
            }
        }

        return dueJobs
            .OrderBy(job => job.DueSinceUtc)
            .ThenBy(job => job.JobName, StringComparer.Ordinal)
            .ToList();
    }
}
