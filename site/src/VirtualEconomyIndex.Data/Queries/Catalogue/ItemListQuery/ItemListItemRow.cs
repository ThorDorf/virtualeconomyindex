namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item with the reference price of its default variant, read in one statement.</summary>
internal sealed class ItemListItemRow
{
    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? ImageSourceUrl { get; init; }

    public string? RarityName { get; init; }

    public string? RarityColourHex { get; init; }

    public string? AttributesJson { get; init; }

    public string? VariantLabel { get; init; }

    public int? DefaultVariantIdentifier { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? ChangePercent24Hours { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public int? MarketplaceCount { get; init; }

    public int? TotalQuantity { get; init; }

    public decimal? ListedValue { get; init; }

    public int? CategorySortOrder { get; init; }
}
