namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// One step of <see cref="IndexStateEvaluationJob"/>. The job runs every registered step in <see cref="Order"/>: 100 page rows,
/// 200 data quality, 900 states (task ING-040); later tasks add their own steps between them. A step works in bounded batches
/// (TECH-4): each call does one batch from <c>position</c> (null at the start of the step) and returns where the next batch
/// starts, or null when the step is finished. The job checks the call deadline between batches and saves the position in
/// <c>job_state</c>, so a run resumes in the next <c>/jobs/run</c> call. Every batch is idempotent.
/// </summary>
public interface IIndexStateEvaluationStep
{
    int Order { get; }

    Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken);
}

/// <summary>The outcome of one batch: rows inserted or changed, and the position of the next batch (null when the step is finished).</summary>
public sealed record IndexStateStepBatch(int ChangedCount, string? NextPosition);
