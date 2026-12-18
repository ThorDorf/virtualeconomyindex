namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A newly released container. <paramref name="ReturnRatio"/> is that of the latest daily valuation, null when there is none.</summary>
public sealed record GameHubContainerReadModel(
    int ItemIdentifier,
    string Name,
    string Slug,
    string ContainerType,
    string? ImageFileName,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn,
    PriceReadModel? ReferencePrice,
    decimal? ReturnRatio);
