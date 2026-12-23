namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One row of the list. The numbers are those of the item's default variant; without a reference price they are 0 or <c>null</c>.</summary>
public sealed record ItemListItemReadModel(
    string Name,
    string Slug,
    string? ImageFileName,
    string? ImageSourceUrl,
    string? RarityName,
    string? RarityColourHex,
    PriceReadModel? ReferencePrice,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    int MarketplaceCount,
    int TotalQuantity,
    decimal ListedValue,
    IReadOnlyList<SparklinePointReadModel> Sparkline)
{
    /// <summary>The game-specific JSON column of the item, read only for trading card games, whose cards are drawn from it.</summary>
    public string? AttributesJson { get; init; }

    /// <summary>The label of the variant whose price this is, such as <c>Field-Tested</c>.</summary>
    public string? VariantLabel { get; init; }
}
