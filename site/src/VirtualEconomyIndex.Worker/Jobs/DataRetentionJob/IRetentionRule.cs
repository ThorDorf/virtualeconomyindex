namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>
/// One table's retention rule. <c>DataRetentionJob</c> runs every registered rule, so another workstream adds a rule by
/// registering an implementation (for example <c>services.AddScoped&lt;IRetentionRule, MyRule&gt;()</c>) without editing the job.
/// </summary>
public interface IRetentionRule
{
    /// <summary>The table the rule prunes; used for the saved state and the per-table log line.</summary>
    string TableName { get; }

    /// <summary>
    /// Deletes at most <paramref name="batchSize"/> expired rows in one short transaction (one <c>DELETE ... LIMIT</c>) and returns
    /// the number of rows deleted. A result below <paramref name="batchSize"/> means no expired row is left.
    /// </summary>
    Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken);
}
