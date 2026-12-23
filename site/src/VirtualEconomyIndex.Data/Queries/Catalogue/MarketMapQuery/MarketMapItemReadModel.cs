namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One item of the market map. Price, changes and listed value belong to the default variant of the item, as on the item
/// lists. A change is null when there is no price from that long ago. <see cref="PagePath"/> is the served page: the case
/// page for a case, otherwise the item page. <see cref="ListedValue"/> is the sum of price times quantity of the current
/// listings, in United States dollars. <see cref="CategoryPath"/> is that of the category, such as "rifles/ak-47". <see cref="VersionLabel"/> names the default variant, and is null for an item with one variant.
/// </summary>
public sealed record MarketMapItemReadModel(
    string Name,
    string PagePath,
    string? ImageFileName,
    string? ImageSourceUrl,
    string? CategoryName,
    string? RarityColourHex,
    PriceReadModel Price,
    decimal ListedValue,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    decimal? ChangePercent90Days,
    decimal? ChangePercent365Days,
    string? CategoryPath = null,
    string? VersionLabel = null);
