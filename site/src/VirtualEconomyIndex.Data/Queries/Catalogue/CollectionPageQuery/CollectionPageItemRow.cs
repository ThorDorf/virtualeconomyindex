namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item of the collection with its rarity and the reference price of its default variant.</summary>
internal sealed class CollectionPageItemRow
{
    public int ItemIdentifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    public string? AttributesJson { get; init; }

    public short? RarityIdentifier { get; init; }

    public string? RarityKey { get; init; }

    public string? RarityName { get; init; }

    public string? RarityColourHex { get; init; }

    public short? RaritySortOrder { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? ChangePercent30Days { get; init; }

    public int? TotalQuantity { get; init; }
}
