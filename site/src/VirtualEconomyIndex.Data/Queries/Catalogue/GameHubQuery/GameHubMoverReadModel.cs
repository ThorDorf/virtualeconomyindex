namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One entry of the gainers or losers list. <paramref name="Price"/> is a reference price (no marketplace).</summary>
public sealed record GameHubMoverReadModel(
    int Position,
    int ItemIdentifier,
    string ItemName,
    string ItemSlug,
    string VariantSlug,
    string VariantLabel,
    string? ImageFileName,
    string? ImageSourceUrl,
    PriceReadModel Price,
    decimal PreviousPrice,
    decimal ChangePercent);
