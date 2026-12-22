namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One collection. <see cref="ItemCount"/> counts every item of the collection. <see cref="TotalValue"/> is the sum of the
/// reference prices of the items' default variants, and <c>null</c> when none of the items is priced.
/// <see cref="NewestPriceAtUtc"/> is when the newest of those prices was calculated.
/// <see cref="DearestItemImageSourceUrl"/> is the picture of the item with the highest such price, among those with a picture.
/// </summary>
public sealed record CollectionListCollectionReadModel(
    int CollectionIdentifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn,
    int ItemCount,
    decimal? TotalValue,
    DateTime? NewestPriceAtUtc = null,
    string? DearestItemImageSourceUrl = null);
