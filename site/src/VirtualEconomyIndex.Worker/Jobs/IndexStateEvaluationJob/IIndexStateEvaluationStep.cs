namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// One step of <see cref="IndexStateEvaluationJob"/>. The job runs every registered step in <see cref="Order"/>: 100 page rows,
/// 200 data quality, 900 states (task ING-040); later tasks add their own steps between them. A step is set-based, idempotent
/// and finishes within one call budget.
/// </summary>
public interface IIndexStateEvaluationStep
{
    int Order { get; }

    /// <summary>Does the step and returns the number of rows it inserted or changed.</summary>
    Task<int> ExecuteAsync(DateTime nowUtc, CancellationToken cancellationToken);
}
