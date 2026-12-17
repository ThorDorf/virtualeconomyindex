using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

public sealed class ThrowingStepHandler : IJobStepCompletedHandler
{
    public Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("the handler broke");
    }
}
