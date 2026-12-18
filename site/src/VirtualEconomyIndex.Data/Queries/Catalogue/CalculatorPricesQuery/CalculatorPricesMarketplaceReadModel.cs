namespace VirtualEconomyIndex.Data.Queries;

/// <summary>The lowest ask of a variant on one marketplace.</summary>
public sealed record CalculatorPricesMarketplaceReadModel(
    string MarketplaceName,
    string MarketplaceSlug,
    string ConnectorName,
    PriceReadModel LowestAsk,
    int? Quantity);
