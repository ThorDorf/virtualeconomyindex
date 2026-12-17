namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>One entry of a container's <c>contains</c> or <c>contains_rare</c> list.</summary>
/// <remarks>
/// ItemSourceKey: The source key of the skin or other item.<br/>
/// IsSpecialItem: True for entries of <c>contains_rare</c> (the rare special items).<br/>
/// </remarks>
public sealed record CatalogueContainerContent(
    string ItemSourceKey,
    string Name,
    string? RarityKey,
    string? RarityName,
    bool IsSpecialItem);
