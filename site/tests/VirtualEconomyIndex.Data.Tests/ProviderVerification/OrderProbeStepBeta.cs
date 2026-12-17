using VirtualEconomyIndex.Data.Composition.Migration;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

public sealed class OrderProbeStepBeta(PostMigrationStepRecorder recorder) : IPostMigrationStep
{
    public int Order => 5;

    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        recorder.ExecutedStepNames.Enqueue(nameof(OrderProbeStepBeta));
        return Task.CompletedTask;
    }
}
