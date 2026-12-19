namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// An item of the collection. <see cref="AttributesJson"/> is the item's JSON column (the float range), returned as its
/// string. Price, change and quantity are those of the item's default variant and are <c>null</c> when it has no price.
/// </summary>
public sealed record CollectionPageItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName,
    string? AttributesJson,
    PriceReadModel? ReferencePrice,
    decimal? ChangePercent30Days,
    int? TotalQuantity);
