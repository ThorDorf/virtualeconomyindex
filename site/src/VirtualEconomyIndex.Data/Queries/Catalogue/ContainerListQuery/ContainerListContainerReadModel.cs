using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One container. <see cref="ReferencePrice"/> and the changes are those of the item's default variant. The valuation members
/// come from the newest <c>container_valuation_daily</c> row and are <c>null</c> when the container has none.
/// </summary>
public sealed record ContainerListContainerReadModel(
    int ContainerIdentifier,
    ContainerType ContainerType,
    string ItemName,
    string Slug,
    string? ImageFileName,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn,
    ItemStatus Status,
    PriceReadModel? ReferencePrice,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    int TotalQuantity,
    decimal? ExpectedValue,
    decimal? OpeningCost,
    decimal? ReturnRatio,
    DateOnly? ValuationDate,
    IReadOnlyList<SparklinePointReadModel> Sparkline);
