using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// Jobs whose newest <c>DataQuality:JobFailureWarningCount</c> (critical: <c>JobFailureCriticalCount</c>) finished
/// <c>job_runs</c> rows are all <c>Failed</c>. A row still <c>Running</c> is not counted.
/// </summary>
public sealed class JobFailureCheck(IDataQualityStore store, IOptions<DataQualityMonitorJobOptions> options) : IDataQualityCheck
{
    public const string Name = nameof(JobFailureCheck);

    public string CheckName => Name;

    public async Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var jobs = await store
            .ReadNewestJobRunStatusesAsync(Math.Max(settings.JobFailureWarningCount, settings.JobFailureCriticalCount), cancellationToken)
            .ConfigureAwait(false);

        var findings = new List<DataQualityFinding>();
        foreach (var job in jobs)
        {
            var consecutiveFailures = job.NewestStatuses.TakeWhile(status => status == JobRunStatus.Failed).Count();
            var severity = consecutiveFailures >= settings.JobFailureCriticalCount
                ? LogLevel.Critical
                : consecutiveFailures >= settings.JobFailureWarningCount ? LogLevel.Warning : (LogLevel?)null;
            if (severity is { } level)
            {
                findings.Add(new DataQualityFinding(
                    Name,
                    job.JobName,
                    level,
                    string.Create(CultureInfo.InvariantCulture, $"Job {job.JobName} failed in its newest {consecutiveFailures} runs."),
                    consecutiveFailures));
            }
        }

        return findings;
    }
}
