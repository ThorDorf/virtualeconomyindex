using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// At the first call after 00:10 (<c>Jobs:IndexDailyCloseJob:DailyAtUtc</c>) closes yesterday for every <c>Live</c> index, and lets
/// every <c>Draft</c> index be constituted, through <see cref="IndexDailyCloseCalculator"/> (architecture section 4.2; PROD-3). The
/// indexes are done one after another; when the step deadline has passed the run continues at the next call from the saved state.
/// A failure of one index is logged at <c>Critical</c> and the other indexes still run; the run then throws, so the runner records
/// <c>Failed</c>, the job stays due and the next call retries it (the owner can rerun it with
/// <c>/jobs/run?key=…&amp;job=IndexDailyCloseJob</c>). Logs close, change and gate result per index.
/// </summary>
public sealed partial class IndexDailyCloseJob(
    IndexDailyCloseCalculator calculator,
    TimeProvider timeProvider,
    ILogger<IndexDailyCloseJob> logger) : IBackgroundJob
{
    public string Name => nameof(IndexDailyCloseJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var state = IndexDailyCloseJobState.Read(context.SavedState);
        var day = state?.Day ?? DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var failedIndexes = new List<string>(state?.FailedIndexes ?? []);
        var closedCount = state?.ClosedCount ?? 0;
        var descriptions = new List<string>();

        var identifiers = (await calculator.ReadIndexIdentifiersToCloseAsync(cancellationToken).ConfigureAwait(false))
            .Where(identifier => state is null || identifier > state.LastIndexIdentifier)
            .ToList();
        for (var position = 0; position < identifiers.Count; position++)
        {
            var identifier = identifiers[position];
            try
            {
                var result = await calculator.CloseDayAsync(identifier, day, cancellationToken).ConfigureAwait(false);
                descriptions.Add(result.Describe());
                if (result.Kind is IndexCloseKind.Final or IndexCloseKind.Provisional)
                {
                    closedCount++;
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogIndexFailed(logger, identifier, day, exception);
                failedIndexes.Add(identifier.ToString(CultureInfo.InvariantCulture));
                descriptions.Add(string.Create(CultureInfo.InvariantCulture, $"index {identifier} failed: {exception.Message}"));
            }

            var remaining = identifiers.Count - position - 1;
            if (remaining > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                var saved = new IndexDailyCloseJobState(day, identifier, failedIndexes, closedCount);
                return JobStepResult.Continue(saved.Serialize(), position + 1, 0, remaining, Describe(day, descriptions));
            }
        }

        var summary = Describe(day, descriptions);
        if (failedIndexes.Count > 0)
        {
            throw new IndexDailyCloseException(string.Create(
                CultureInfo.InvariantCulture,
                $"The close of {day:yyyy-MM-dd} failed for the indexes {string.Join(", ", failedIndexes)}. {summary}"));
        }

        LogCompleted(logger, day, closedCount);
        return JobStepResult.Completed(identifiers.Count, 0, summary);
    }

    private static string Describe(DateOnly day, IReadOnlyList<string> descriptions) =>
        string.Create(CultureInfo.InvariantCulture, $"Close of {day:yyyy-MM-dd}: {string.Join("; ", descriptions)}");

    [LoggerMessage(EventId = 1, Level = LogLevel.Critical, Message = "The daily close of {Day:yyyy-MM-dd} failed for the index {IndexIdentifier}; the job will run again at the next call.")]
    private static partial void LogIndexFailed(ILogger logger, short indexIdentifier, DateOnly day, Exception exception);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "The daily close of {Day:yyyy-MM-dd} is complete: {ClosedCount} closes written.")]
    private static partial void LogCompleted(ILogger logger, DateOnly day, int closedCount);
}
