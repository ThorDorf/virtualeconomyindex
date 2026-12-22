namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One item of the contents. <see cref="ItemProbability"/> is <c>drop_probability</c> when it is set, otherwise the tier
/// probability divided by the number of items in the tier (10 decimals), and <c>null</c> when neither is known.
/// The lowest and highest variant prices are the lowest and highest reference prices among the item's variants.
/// <see cref="AttributesJson"/> is the game-specific JSON column of the item, returned as its string (its float range, for example).
/// </summary>
public sealed record ContainerPageItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName,
    bool IsSpecialItem,
    decimal? ItemProbability,
    PriceReadModel? LowestVariantPrice,
    PriceReadModel? HighestVariantPrice,
    IReadOnlyList<ContainerPageVariantReadModel> Variants,
    string? AttributesJson = null);
