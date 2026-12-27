namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A variant with its item, rarity, collection and reference price, as both statements of the query read it.</summary>
internal sealed class TradeUpContractRow
{
    public int VariantIdentifier { get; init; }

    public string? MarketHashName { get; init; }

    public string VariantLabel { get; init; } = string.Empty;

    public string VariantSlug { get; init; } = string.Empty;

    public string? VariantAttributesJson { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public string ItemSlug { get; init; } = string.Empty;

    public string? ItemImageSourceUrl { get; init; }

    public string? ItemAttributesJson { get; init; }

    public short ItemClassIdentifier { get; init; }

    public int CollectionIdentifier { get; init; }

    public string CollectionName { get; init; } = string.Empty;

    public string RarityName { get; init; } = string.Empty;

    public short RarityRank { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public int? MarketplaceCount { get; init; }

    public decimal? LowestPrice { get; init; }

    public decimal? HighestPrice { get; init; }
}
