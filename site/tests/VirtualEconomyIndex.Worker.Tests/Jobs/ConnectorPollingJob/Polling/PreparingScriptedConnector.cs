using System.Runtime.CompilerServices;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// A fake connector that prepares its snapshot in steps: each call of <see cref="PrepareSnapshotAsync"/> takes the next
/// answer of <see cref="Preparations"/> (an exception in the queue is thrown), and <see cref="FetchAsync"/> returns
/// <see cref="Observations"/>, optionally moving a fake clock before each one. It never touches the network.
/// </summary>
public sealed class PreparingScriptedConnector(string connectorName, ConnectorCapabilities capabilities) : ISnapshotPreparingConnector
{
    public string ConnectorName { get; } = connectorName;

    public ConnectorCapabilities Capabilities { get; } = capabilities;

    /// <summary>The answers of the next preparation calls: a <see cref="SnapshotPreparation"/> or an <see cref="Exception"/> to throw.</summary>
    public Queue<object> Preparations { get; } = new();

    public List<MarketplaceObservation> Observations { get; } = [];

    public FakeTimeProvider? Clock { get; set; }

    public TimeSpan AdvancePerObservation { get; set; }

    /// <summary>The context and deadline of every preparation call, in order.</summary>
    public List<(ConnectorFetchContext Context, DateTime DeadlineUtc)> PreparationCalls { get; } = [];

    public int FetchCallCount { get; private set; }

    public ConnectorFetchContext? LastFetchContext { get; private set; }

    public Task<SnapshotPreparation> PrepareSnapshotAsync(ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        PreparationCalls.Add((context, deadlineUtc));
        return Preparations.Dequeue() switch
        {
            SnapshotPreparation preparation => Task.FromResult(preparation),
            Exception exception => Task.FromException<SnapshotPreparation>(exception),
            var other => throw new InvalidOperationException($"Unexpected scripted answer {other}."),
        };
    }

    public IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken)
    {
        FetchCallCount++;
        LastFetchContext = context;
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
    }
}
