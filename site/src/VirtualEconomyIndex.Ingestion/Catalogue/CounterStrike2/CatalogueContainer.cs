namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>One record of <c>crates.json</c>.</summary>
/// <remarks>
/// SourceType: The <c>type</c> field as the source gives it; null on some records.<br/>
/// KeySourceKey: The source key of the key item that opens the container, taken from <c>keys.json</c>; null when none is named.<br/>
/// </remarks>
public sealed record CatalogueContainer(
    string SourceKey,
    string Name,
    string? SourceType,
    CatalogueContainerType ContainerType,
    string? MarketHashName,
    string? KeySourceKey,
    string? RarityKey,
    string? FirstSaleDate,
    string? ImageUrl,
    IReadOnlyList<CatalogueContainerContent> Contents);
