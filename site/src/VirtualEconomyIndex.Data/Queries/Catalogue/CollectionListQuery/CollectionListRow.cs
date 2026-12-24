namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// A collection with its item count and total value, read in one statement. Dates are read as numbers because the provider
/// cannot read a <c>DATE</c> into <see cref="DateOnly"/> in a projection.
/// </summary>
internal sealed class CollectionListRow
{
    public int CollectionIdentifier { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public int? ReleasedOnYear { get; init; }

    public int? ReleasedOnMonth { get; init; }

    public int? ReleasedOnDay { get; init; }

    public int ItemCount { get; init; }

    public decimal? TotalValue { get; init; }

    public DateTime? NewestPriceAtUtc { get; init; }

    public string? DearestItemImageSourceUrl { get; init; }
}
