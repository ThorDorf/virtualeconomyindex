using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

public sealed class RecordingStepHandler : IJobStepCompletedHandler
{
    private readonly List<JobStepCompletion> completions = [];

    public IReadOnlyList<JobStepCompletion> Completions
    {
        get
        {
            lock (completions)
            {
                return completions.ToList();
            }
        }
    }

    public Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        lock (completions)
        {
            completions.Add(completion);
        }

        return Task.CompletedTask;
    }
}
