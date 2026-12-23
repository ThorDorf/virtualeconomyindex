using System.IO.Enumeration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// Reads the schedule of every job of <see cref="JobRegistry"/> with <see cref="JobScheduleReader"/> and says which jobs
/// are due, in order (architecture section 4.1 step 5). Not a hosted service: nothing runs on a timer (decision TECH-4).
/// </summary>
public sealed class JobScheduler(JobRegistry registry, IConfiguration configuration, IOptionsMonitor<JobRunnerOptions> options)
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
    /// The due jobs ordered by their place in the call (<see cref="JobRunnerOptions.FirstJobs"/>, the others,
    /// <see cref="JobRunnerOptions.LastJobs"/>), then those that did not fail last time, then by the time they became due, oldest first,
    /// then by name (ordinal). A job that never completed is due since it was first seen, so without the failures it would be
    /// first in every call and could use up all of them.
    /// A job without a snapshot counts as first seen at <paramref name="nowUtc"/>.
    /// </summary>
    public IReadOnlyList<DueJob> GetDueJobs(IReadOnlyDictionary<string, JobProgressSnapshot> snapshots, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        var settings = options.CurrentValue;
        var dueJobs = new List<DueJob>();
        foreach (var schedule in ReadSchedules())
        {
            var snapshot = snapshots.TryGetValue(schedule.Name, out var found)
                ? found
                : new JobProgressSnapshot(false, null, null, nowUtc);
            var dueBeforeUtc = nowUtc.AddSeconds(Math.Min(settings.EarlyStartSeconds, (schedule.IntervalSeconds ?? 0) / 2));
            if (JobScheduleReader.GetDueSinceUtc(schedule, snapshot, dueBeforeUtc) is { } dueSinceUtc)
            {
                var isLast = settings.LastJobs.Any(pattern => Matches(pattern, schedule.Name));
                dueJobs.Add(new DueJob(
                    schedule.Name,
                    dueSinceUtc,
                    isLast ? settings.FirstJobs.Count + 1 : GetPosition(settings, schedule.Name),
                    isLast && !snapshot.HasFailed && nowUtc - dueSinceUtc > TimeSpan.FromSeconds(settings.LastJobMaximumWaitSeconds),
                    snapshot.HasFailed));
            }
        }

        // One in a call: several long steps before the prices would make the prices late.
        var overdueJob = dueJobs.Where(job => job.IsOverdue).MinBy(job => job.DueSinceUtc);
        return dueJobs
            .Select(job => job with { IsOverdue = job == overdueJob })
            .OrderByDescending(job => job.IsOverdue)
            .ThenBy(job => job.Position)
            .ThenBy(job => job.HasFailed)
            .ThenBy(job => job.DueSinceUtc)
            .ThenBy(job => job.JobName, StringComparer.Ordinal)
            .ToList();
    }

    private static int GetPosition(JobRunnerOptions settings, string jobName)
    {
        for (var position = 0; position < settings.FirstJobs.Count; position++)
        {
            if (Matches(settings.FirstJobs[position], jobName))
            {
                return position;
            }
        }

        return settings.FirstJobs.Count;
    }

    private static bool Matches(string pattern, string jobName) =>
        FileSystemName.MatchesSimpleExpression(pattern, jobName, ignoreCase: false);
}
