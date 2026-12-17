using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// Every job of the application: all <see cref="IBackgroundJob"/> services plus the jobs of every
/// <see cref="IBackgroundJobSource"/> (architecture section 2.3). The names are read once, in their own scope; a job is
/// resolved for each step in the step's own scope. Two jobs with the same name, or a job named
/// <see cref="JobStateRecord.JobRunEndpointName"/>, throw <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class JobRegistry
{
    private readonly Lazy<IReadOnlyList<string>> jobNames;

    public JobRegistry(IServiceScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);

        jobNames = new Lazy<IReadOnlyList<string>>(() =>
        {
            using var scope = scopeFactory.CreateScope();
            return CollectJobs(scope.ServiceProvider)
                .Select(job => job.Name)
                .Order(StringComparer.Ordinal)
                .ToList();
        });
    }

    /// <summary>Every job name, in ordinal order.</summary>
    public IReadOnlyList<string> JobNames => jobNames.Value;

    public bool Contains(string jobName)
    {
        return JobNames.Contains(jobName, StringComparer.Ordinal);
    }

    /// <summary>Creates the job named <paramref name="jobName"/> from <paramref name="scopedServices"/>, the step's own scope.</summary>
    public static IBackgroundJob Resolve(IServiceProvider scopedServices, string jobName)
    {
        ArgumentNullException.ThrowIfNull(scopedServices);

        return CollectJobs(scopedServices).FirstOrDefault(job => string.Equals(job.Name, jobName, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"No background job is named '{jobName}'.");
    }

    private static List<IBackgroundJob> CollectJobs(IServiceProvider services)
    {
        var jobs = services.GetServices<IBackgroundJob>().ToList();
        foreach (var source in services.GetServices<IBackgroundJobSource>())
        {
            jobs.AddRange(source.CreateJobs());
        }

        var reserved = jobs.FirstOrDefault(job => string.Equals(job.Name, JobStateRecord.JobRunEndpointName, StringComparison.Ordinal));
        if (reserved is not null)
        {
            throw new InvalidOperationException(
                $"The job {reserved.GetType().FullName} uses the reserved name '{JobStateRecord.JobRunEndpointName}', which holds the last call of /jobs/run.");
        }

        var duplicates = jobs
            .GroupBy(job => job.Name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => $"'{group.Key}' ({string.Join(", ", group.Select(job => job.GetType().FullName))})")
            .ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(
                $"Two or more background jobs share a name: {string.Join("; ", duplicates)}. Every job name must be unique.");
        }

        return jobs;
    }
}
