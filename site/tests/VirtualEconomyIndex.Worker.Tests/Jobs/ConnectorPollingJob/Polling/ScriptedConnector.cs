using System.Runtime.CompilerServices;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// A fake connector that returns its <see cref="Observations"/> in order, optionally moving a fake clock before each one,
/// and then throws <see cref="Failure"/> when it is set. It never touches the network.
/// </summary>
public sealed class ScriptedConnector(string connectorName, ConnectorCapabilities capabilities) : IMarketplaceConnector
{
    private int fetchCallCount;

    public string ConnectorName { get; } = connectorName;

    public ConnectorCapabilities Capabilities { get; } = capabilities;

    public List<MarketplaceObservation> Observations { get; } = [];

    /// <summary>Thrown after the observations have been returned.</summary>
    public Exception? Failure { get; set; }

    public FakeTimeProvider? Clock { get; set; }

    public TimeSpan AdvancePerObservation { get; set; }

    public int FetchCallCount => fetchCallCount;

    public ConnectorFetchContext? LastContext { get; private set; }

    public IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref fetchCallCount);
        LastContext = context;
        return EnumerateAsync(cancellationToken);
    }

    private async IAsyncEnumerable<MarketplaceObservation> EnumerateAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var observation in Observations)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            Clock?.Advance(AdvancePerObservation);
            yield return observation;
        }

        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
