using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.PipelineProof;

/// <summary>
/// A complete-snapshot connector of the pipeline proof. It returns one observation per entry of <see cref="Prices"/>, stamped
/// with the poll start, then the names in <see cref="UnmatchedNames"/>. It never touches the network.
/// </summary>
internal sealed class ProofConnector(string connectorName) : IMarketplaceConnector
{
    public string ConnectorName { get; } = connectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    /// <summary>Lowest price and quantity per market hash name; a name that is removed is no longer listed.</summary>
    public Dictionary<string, (decimal Price, int Quantity)> Prices { get; } = new(StringComparer.Ordinal);

    /// <summary>Names the catalogue does not know.</summary>
    public List<string> UnmatchedNames { get; } = [];

    public int FetchCallCount { get; private set; }

    public IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        FetchCallCount++;
        return EnumerateAsync(context.PollStartedAtUtc, cancellationToken);
    }

    private async IAsyncEnumerable<MarketplaceObservation> EnumerateAsync(DateTime observedAtUtc, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var rows = Prices.Select(entry => (Name: entry.Key, Price: (decimal?)entry.Value.Price, Quantity: entry.Value.Quantity))
            .Concat(UnmatchedNames.Select(name => (Name: name, Price: (decimal?)1m, Quantity: 1)))
            .ToList();
        foreach (var row in rows)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new MarketplaceObservation(row.Name, null, row.Price, "USD", row.Quantity, null, null, null, null, observedAtUtc, null);
        }
    }
}
