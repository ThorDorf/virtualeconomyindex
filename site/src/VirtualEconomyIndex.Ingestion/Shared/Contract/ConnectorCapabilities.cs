namespace VirtualEconomyIndex.Ingestion.Shared;

public sealed record ConnectorCapabilities(bool ReturnsCompleteSnapshot, bool RequiresItemList);
