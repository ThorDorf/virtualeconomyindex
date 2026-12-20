using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// Daily (<c>Jobs:IndexStateEvaluationJob:DailyAtUtc</c>, and at once after the first deploy through <c>RunAtStartup</c>) gives
/// every programmatic page a <c>page_index_states</c> row and recomputes its data-quality result and state as a pure function of
/// data, rules and cohort state (task ING-040, SEO-2, PROD-5). Runs the registered <see cref="IIndexStateEvaluationStep"/>s in
/// order; after each step it checks <see cref="JobStepContext.DeadlineUtc"/> and, when the budget is spent, saves the order of the
/// last finished step so that the next <c>/jobs/run</c> call resumes after it. Every step is idempotent. A failure is thrown.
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

        var lastFinishedOrder = ParseSavedState(context.SavedState);
        var ordered = steps.OrderBy(step => step.Order).ToList();
        var processed = 0;
        var parts = new List<string>();
        foreach (var step in ordered.Where(step => step.Order > lastFinishedOrder))
        {
            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
            if (nowUtc >= context.DeadlineUtc)
            {
                var remaining = ordered.Count(candidate => candidate.Order > lastFinishedOrder);
                return JobStepResult.Continue(
                    lastFinishedOrder.ToString(CultureInfo.InvariantCulture),
                    processed,
                    0,
                    remaining,
                    Describe(parts) + $"; resumes after step {lastFinishedOrder}");
            }

            var count = await step.ExecuteAsync(nowUtc, cancellationToken).ConfigureAwait(false);
            processed += count;
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"step {step.Order} {StepName(step)} {count} rows"));
            lastFinishedOrder = step.Order;
        }

        var summary = Describe(parts);
        LogCompleted(logger, summary);
        return JobStepResult.Completed(processed, 0, summary);
    }

    internal static int ParseSavedState(string? savedState) =>
        int.TryParse(savedState, NumberStyles.Integer, CultureInfo.InvariantCulture, out var order) ? order : int.MinValue;

    private static string StepName(IIndexStateEvaluationStep step) => step.GetType().Name;

    private static string Describe(List<string> parts) =>
        parts.Count == 0 ? "Index states: nothing to do" : "Index states: " + string.Join(", ", parts);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "{Summary}.")]
    private static partial void LogCompleted(ILogger logger, string summary);
}
