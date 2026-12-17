namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>One record of the files that need no variants: stickers, agents, charms, keys, patches, music kits and graffiti.</summary>
/// <remarks>
/// ItemClassKey: One of <see cref="CatalogueItemClassKeys"/>.<br/>
/// </remarks>
public sealed record CatalogueSimpleItem(
    string ItemClassKey,
    string SourceKey,
    string Name,
    string? MarketHashName,
    string? RarityKey,
    string? RarityName,
    string? ImageUrl,
    IReadOnlyList<string> CollectionSourceKeys,
    IReadOnlyList<string> ContainerSourceKeys);
