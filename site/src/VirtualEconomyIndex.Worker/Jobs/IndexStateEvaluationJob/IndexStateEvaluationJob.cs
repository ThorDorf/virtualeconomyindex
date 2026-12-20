using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// Every <c>Jobs:IndexStateEvaluationJob:IntervalSeconds</c> (900; the first run starts at the first <c>/jobs/run</c> call after
/// deploy) gives every programmatic page a <c>page_index_states</c> row and recomputes its data-quality result and state as a pure
/// function of data, rules and cohort state (task ING-040, SEO-2, PROD-5). Runs the registered
/// <see cref="IIndexStateEvaluationStep"/>s in order, batch by batch, and checks <see cref="JobStepContext.DeadlineUtc"/> before
/// every batch after the first of the call (TECH-4), so every call makes progress. When the budget is spent it saves <c>{Order}|{Position}</c> and the next call resumes there. Every batch
/// is evaluated at the start time of the run, so a run that spans several calls is one consistent evaluation. A failure is thrown.
/// </summary>
public sealed partial class IndexStateEvaluationJob(
    IEnumerable<IIndexStateEvaluationStep> steps,
    TimeProvider timeProvider,
    ILogger<IndexStateEvaluationJob> logger) : IBackgroundJob
{
    public string Name => nameof(IndexStateEvaluationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var (resumeOrder, resumePosition) = ParseSavedState(context.SavedState);
        var ordered = steps.OrderBy(step => step.Order).ToList();
        var evaluatedAtUtc = context.RunStartedAtUtc;
        var changed = 0;
        var batches = 0;
        foreach (var step in ordered.Where(step => step.Order >= resumeOrder))
        {
            var position = step.Order == resumeOrder ? resumePosition : null;
            do
            {
                if (batches > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
                {
                    var savedState = FormatSavedState(step.Order, position);
                    return JobStepResult.Continue(
                        savedState,
                        changed,
                        0,
                        null,
                        string.Create(CultureInfo.InvariantCulture, $"Index states: {batches} batches, {changed} rows changed; resumes at {savedState}"));
                }

                var batch = await step.ExecuteBatchAsync(evaluatedAtUtc, position, cancellationToken).ConfigureAwait(false);
                changed += batch.ChangedCount;
                batches++;
                position = batch.NextPosition;
            }
            while (position is not null);
        }

        var summary = string.Create(CultureInfo.InvariantCulture, $"Index states: {batches} batches, {changed} rows changed; run complete");
        LogCompleted(logger, summary);
        return JobStepResult.Completed(changed, 0, summary);
    }

    /// <summary>Reads <c>{Order}|{Position}</c>; no saved state starts at the first step.</summary>
    internal static (int Order, string? Position) ParseSavedState(string? savedState)
    {
        if (string.IsNullOrEmpty(savedState))
        {
            return (int.MinValue, null);
        }

        var separator = savedState.IndexOf('|', StringComparison.Ordinal);
        var orderText = separator < 0 ? savedState : savedState[..separator];
        var position = separator < 0 || separator == savedState.Length - 1 ? null : savedState[(separator + 1)..];
        return int.TryParse(orderText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order)
            ? (order, position)
            : (int.MinValue, null);
    }

    internal static string FormatSavedState(int order, string? position) =>
        string.Create(CultureInfo.InvariantCulture, $"{order}|{position}");

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "{Summary}.")]
    private static partial void LogCompleted(ILogger logger, string summary);
}
