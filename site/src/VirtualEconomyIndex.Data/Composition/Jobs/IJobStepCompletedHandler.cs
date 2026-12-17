namespace VirtualEconomyIndex.Data.Composition.Jobs;

/// <summary>
/// A hook the job runner calls after every job step, successful or not, and once more at the end of every
/// <c>/jobs/run</c> call even when no step ran (architecture section 4.1 step 6). The cache invalidation listener is one
/// (architecture section 3.4). A handler that throws is logged at <c>Warning</c> and ignored.
/// Register implementations from the feature's own module. Never add to a central list.
/// </summary>
public interface IJobStepCompletedHandler
{
    Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken);
}
