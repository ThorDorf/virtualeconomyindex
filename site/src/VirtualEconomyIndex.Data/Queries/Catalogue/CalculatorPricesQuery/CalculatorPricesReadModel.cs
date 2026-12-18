using VirtualEconomyIndex.Data.Fees;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Current prices of the requested variants (ordered by identifier), the fee settings of every displayed marketplace (ordered by name) and the requested market hash names that match no variant.</summary>
public sealed record CalculatorPricesReadModel(
    IReadOnlyList<CalculatorPricesVariantReadModel> Variants,
    IReadOnlyList<MarketplaceFeeSettings> Fees,
    IReadOnlyList<string> UnmatchedMarketHashNames);
