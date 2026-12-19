using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>
/// Deletes rows past their retention period, one <see cref="IRetentionRule"/> after the other, in batches of
/// <c>Retention:DeleteBatchSize</c> rows (architecture section 4.2, data model section 3). A step stops at the step deadline and
/// saves the rule it was working on; the next <c>/jobs/run</c> call continues there until every rule has no expired row left.
/// A rule that throws is logged and counted in <c>FailedCount</c>; the other rules still run.
/// </summary>
public sealed partial class DataRetentionJob(
    IEnumerable<IRetentionRule> retentionRules,
    IOptions<DataRetentionJobOptions> options,
    TimeProvider timeProvider,
    ILogger<DataRetentionJob> logger) : IBackgroundJob
{
    public string Name => nameof(DataRetentionJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var rules = retentionRules.OrderBy(rule => rule.TableName, StringComparer.Ordinal).ToList();
        var batchSize = options.Value.DeleteBatchSize;
        var state = DataRetentionJobState.Parse(context.SavedState);
        var startIndex = FindStartIndex(rules, state);
        var deletedInStep = 0;
        var failedInStep = 0;

        for (var ruleIndex = startIndex; ruleIndex < rules.Count; ruleIndex++)
        {
            var rule = rules[ruleIndex];
            var isStopped = false;
            while (true)
            {
                int deleted;
                try
                {
                    deleted = await rule.DeleteBatchAsync(timeProvider.GetUtcNow().UtcDateTime, batchSize, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
#pragma warning disable CA1031 // A failing rule must not stop the other rules (task ING-026).
                catch (Exception exception)
#pragma warning restore CA1031
                {
                    LogRuleFailed(logger, exception, rule.TableName);
                    failedInStep++;
                    state.FailedTables.Add(rule.TableName);
                    break;
                }

                deletedInStep += deleted;
                state.DeletedCounts[rule.TableName] = state.DeletedCounts.GetValueOrDefault(rule.TableName) + deleted;

                if (deleted < batchSize)
                {
                    break;
                }

                if (timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
                {
                    isStopped = true;
                    break;
                }
            }

            if (isStopped)
            {
                state.RuleIndex = ruleIndex;
                state.TableName = rule.TableName;
                return JobStepResult.Continue(
                    state.Serialize(),
                    deletedInStep,
                    failedInStep,
                    rules.Count - ruleIndex,
                    $"Deleted {deletedInStep} rows in this step; continuing with {rule.TableName}.");
            }

            var tableDeletedCount = state.DeletedCounts.GetValueOrDefault(rule.TableName);
            LogTableFinished(logger, rule.TableName, tableDeletedCount);

            if (ruleIndex + 1 < rules.Count && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                state.RuleIndex = ruleIndex + 1;
                state.TableName = rules[ruleIndex + 1].TableName;
                return JobStepResult.Continue(
                    state.Serialize(),
                    deletedInStep,
                    failedInStep,
                    rules.Count - ruleIndex - 1,
                    $"Deleted {deletedInStep} rows in this step; continuing with {state.TableName}.");
            }
        }

        var totalDeleted = state.DeletedCounts.Values.Sum();
        var summary = $"Deleted {totalDeleted} rows from {state.DeletedCounts.Count} tables"
            + (state.FailedTables.Count > 0 ? $"; failed rules: {string.Join(", ", state.FailedTables)}." : ".");
        LogRunFinished(logger, totalDeleted, state.DeletedCounts.Count, state.FailedTables.Count);
        return JobStepResult.Completed(deletedInStep, failedInStep, summary);
    }

    private static int FindStartIndex(List<IRetentionRule> rules, DataRetentionJobState state)
    {
        if (state.TableName is null)
        {
            return 0;
        }

        var index = rules.FindIndex(rule => string.Equals(rule.TableName, state.TableName, StringComparison.Ordinal));
        return index >= 0 ? index : 0;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Retention deleted {DeletedCount} rows of {TableName}.")]
    private static partial void LogTableFinished(ILogger logger, string tableName, int deletedCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "The retention rule of {TableName} failed; the other rules continue.")]
    private static partial void LogRuleFailed(ILogger logger, Exception exception, string tableName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Retention finished: {DeletedCount} rows deleted from {TableCount} tables, {FailedRuleCount} rules failed.")]
    private static partial void LogRunFinished(ILogger logger, int deletedCount, int tableCount, int failedRuleCount);
}
