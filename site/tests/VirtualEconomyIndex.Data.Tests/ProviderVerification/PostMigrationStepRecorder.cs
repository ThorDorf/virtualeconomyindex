using System.Collections.Concurrent;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

public sealed class PostMigrationStepRecorder
{
    public ConcurrentQueue<string> ExecutedStepNames { get; } = new();
}
