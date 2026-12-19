namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The newest <c>container_valuation_daily</c> row; the amounts are in United States dollars.</summary>
public sealed record ContainerPageValuationReadModel(
    decimal ExpectedValue,
    decimal OpeningCost,
    decimal ReturnRatio,
    decimal PricedContentShare,
    DateTime CalculatedAtUtc);
