using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>
/// Every 5 minutes (task ING-048) runs every registered <see cref="IDataQualityCheck"/>: stale connectors, thinning price
/// coverage, unusual outlier and unmatched counts and repeatedly failing jobs. Each finding is logged at its severity with the
/// fields <c>CheckName</c> and <c>Subject</c> (warnings and above reach <c>application_log</c>, architecture section 9.7), and the
/// gauges <see cref="DataQualityMetrics"/> are updated by the checks. The job only reads: it writes nothing to the database, and a
/// finding never makes it throw. A check that throws is logged as an error and the other checks still run. The result carries
/// <c>ProcessedCount</c> = checks that ran and <c>FailedCount</c> = critical findings.
/// </summary>
public sealed partial class DataQualityMonitorJob(
    IEnumerable<IDataQualityCheck> checks,
    TimeProvider timeProvider,
    ILogger<DataQualityMonitorJob> logger) : IBackgroundJob
{
    private readonly IReadOnlyList<IDataQualityCheck> checks = [.. checks.OrderBy(check => check.CheckName, StringComparer.Ordinal)];

    public string Name => nameof(DataQualityMonitorJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var checksRun = 0;
        var checksThrown = 0;
        var warningCount = 0;
        var criticalCount = 0;

        foreach (var check in checks)
        {
            IReadOnlyList<DataQualityFinding> findings;
            try
            {
                findings = await check.RunAsync(nowUtc, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                checksThrown++;
                LogCheckFailed(logger, exception, check.CheckName);
                continue;
            }

            checksRun++;
            foreach (var finding in findings)
            {
                if (finding.Severity >= LogLevel.Critical)
                {
                    criticalCount++;
                }
                else
                {
                    warningCount++;
                }

                LogFinding(logger, finding.Severity, finding.CheckName, finding.Subject, finding.Message, finding.MeasuredValue);
            }
        }

        LogCompleted(logger, checksRun, checksThrown, warningCount, criticalCount);
        return JobStepResult.Completed(
            checksRun,
            criticalCount,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{checksRun} checks run, {checksThrown} could not run; {criticalCount} critical and {warningCount} warning findings."));
    }

    [LoggerMessage(EventId = 1, Message = "Data quality {CheckName} for {Subject}: {Message} (measured {MeasuredValue}).")]
    private static partial void LogFinding(
        ILogger logger,
        LogLevel level,
        string checkName,
        string subject,
        string message,
        decimal measuredValue);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "Data quality check {CheckName} could not run.")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception, string checkName);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Information,
        Message = "Data quality run: {CheckCount} checks run, {ThrownCount} could not run, {WarningCount} warnings, {CriticalCount} critical.")]
    private static partial void LogCompleted(ILogger logger, int checkCount, int thrownCount, int warningCount, int criticalCount);
}
