using VirtualEconomyIndex.Data.Composition.Migration;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

public sealed class OrderProbeStepGamma(PostMigrationStepRecorder recorder) : IPostMigrationStep
{
    public int Order => 1;

    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        recorder.ExecutedStepNames.Enqueue(nameof(OrderProbeStepGamma));
        return Task.CompletedTask;
    }
}
