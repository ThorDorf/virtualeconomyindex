namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// The matched observations of one poll of one game at one marketplace (architecture section 5.2). <see cref="IsCompleteSnapshot"/> is
/// true only when the connector returns a complete snapshot and the enumeration ended without error; then every listed
/// variant of the game absent from <see cref="Observations"/> is marked as delisted at <see cref="PollStartedAtUtc"/>.
/// <see cref="RequiresReferencePrice"/> is <c>Connectors:&lt;Name&gt;:RequiresReferencePrice</c>.
/// </summary>
public sealed record PollBatch(
    short MarketplaceIdentifier,
    short GameIdentifier,
    string ConnectorName,
    IReadOnlyList<MatchedObservation> Observations,
    bool IsCompleteSnapshot,
    DateTime PollStartedAtUtc,
    bool RequiresReferencePrice = false);
