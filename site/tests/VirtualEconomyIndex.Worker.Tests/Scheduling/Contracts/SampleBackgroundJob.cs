using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class SampleBackgroundJob : IBackgroundJob
{
    public string Name => nameof(SampleBackgroundJob);

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        return Task.FromResult(JobStepResult.Completed(1, 0, "sample"));
    }
}
