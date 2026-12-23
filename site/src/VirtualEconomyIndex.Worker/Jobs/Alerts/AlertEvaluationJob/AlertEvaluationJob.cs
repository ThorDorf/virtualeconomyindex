using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>
/// Compares every active price alert with the current prices at each scheduled call and queues the emails of those that fire
/// (tasks ACC-022 to ACC-024). Its saved state is the last alert it finished, so a long list continues in the next step.
/// </summary>
internal sealed partial class AlertEvaluationJob(
    VirtualEconomyIndexDbContext context,
    AlertMarketReader marketReader,
    AlertTriggerProcessor processor,
    IConfiguration configuration,
    IOptions<AlertEvaluationJobOptions> options,
    TimeProvider timeProvider,
    ILogger<AlertEvaluationJob> logger) : IBackgroundJob
{
    /// <summary>No new batch is started this close to the deadline.</summary>
    private static readonly TimeSpan DeadlineMargin = TimeSpan.FromSeconds(10);

    public string Name => nameof(AlertEvaluationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext step, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (!configuration.GetValue<bool>(AlertEvaluationJobOptions.FeatureKey))
        {
            return JobStepResult.Completed(0, 0, "Alerts are switched off");
        }

        var settings = options.Value;
        var last = step.SavedState is null ? 0L : long.Parse(step.SavedState, CultureInfo.InvariantCulture);
        var (evaluated, fired, failed) = (0, 0, 0);
        while (true)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            if (now >= step.DeadlineUtc - DeadlineMargin)
            {
                return JobStepResult.Continue(last.ToString(CultureInfo.InvariantCulture), evaluated, failed, null, Summary());
            }

            var alerts = await context.Set<Alert>()
                .Include(alert => alert.NotificationChannels)
                .ThenInclude(link => link.NotificationChannel)
                .Where(alert => alert.Identifier > last
                    && alert.IsEnabled
                    && alert.VariantIdentifier != null
                    && (alert.State == AlertState.Active || alert.State == AlertState.CoolingDown))
                .OrderBy(alert => alert.Identifier)
                .Take(settings.BatchSize)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            if (alerts.Count == 0)
            {
                LogEvaluated(logger, evaluated, fired, failed);
                return JobStepResult.Completed(evaluated, failed, Summary());
            }

            last = alerts[^1].Identifier;
            var markets = await marketReader
                .ReadAsync(alerts.Select(alert => alert.VariantIdentifier!.Value).Distinct().ToList(), now.AddMinutes(-settings.MaximumAskAgeMinutes), cancellationToken)
                .ConfigureAwait(false);
            foreach (var alert in alerts)
            {
                if (!markets.TryGetValue(alert.VariantIdentifier!.Value, out var market))
                {
                    continue;
                }

                try
                {
                    evaluated++;
                    fired += await processor.ProcessAsync(alert, market, now, cancellationToken).ConfigureAwait(false) ? 1 : 0;
                }
                catch (DbUpdateException exception)
                {
                    // Deleted or changed by its owner meanwhile. The rest of the batch is read again without it.
                    LogNotSaved(logger, alert.Identifier, exception.GetType().Name);
                    failed++;
                    last = alert.Identifier;
                    break;
                }
            }

            context.ChangeTracker.Clear();
        }

        string Summary() => $"Alerts: {evaluated} evaluated, {fired} fired, {failed} not saved";
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Alerts: {EvaluatedCount} evaluated, {FiredCount} fired, {FailedCount} not saved.")]
    private static partial void LogEvaluated(ILogger logger, int evaluatedCount, int firedCount, int failedCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Alert {Identifier} could not be saved ({Reason}); it is evaluated again at the next call.")]
    private static partial void LogNotSaved(ILogger logger, long identifier, string reason);
}
