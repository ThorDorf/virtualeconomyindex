using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>An observation of one poll that the variant matcher (ING-016) matched to a catalogue variant.</summary>
public sealed record MatchedObservation(int VariantIdentifier, MarketplaceObservation Observation);
