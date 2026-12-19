using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>A matcher that matches nothing and counts its calls.</summary>
public sealed class EmptyVariantMatcher : IVariantMatcher
{
    public int LoadCount { get; private set; }

    public Task<VariantMatchIndex> LoadAsync(short gameIdentifier, short marketplaceIdentifier, CancellationToken cancellationToken)
    {
        LoadCount++;
        return Task.FromResult(new VariantMatchIndex([], []));
    }
}
