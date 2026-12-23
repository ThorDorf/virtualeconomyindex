namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>
/// One row of the top items table: an item with the reference price of its default variant. <see cref="VersionLabel"/> names
/// that variant, and is null for an item with one variant.
/// </summary>
public sealed record HomePageTopItemReadModel(
    int Rank,
    string GameSlug,
    string ItemName,
    string ItemSlug,
    string? ImageFileName,
    string? ImageSourceUrl,
    PriceReadModel ReferencePrice,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    decimal ListedValue,
    int VariantIdentifier,
    string? VersionLabel = null);
