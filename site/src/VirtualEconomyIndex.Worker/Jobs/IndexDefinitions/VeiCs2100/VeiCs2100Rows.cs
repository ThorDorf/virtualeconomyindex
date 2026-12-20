namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>A variant of a candidate class with the columns the rule filters on.</summary>
/// <param name="VariantIdentifier">The variant.</param>
/// <param name="ItemIdentifier">The item it belongs to.</param>
/// <param name="AttributesJson"><c>item_variants.attributes</c>, which holds <c>isSouvenir</c> for Counter-Strike 2.</param>
/// <param name="LiquidityScore"><c>reference_prices.liquidity_score</c>; null when not yet scored.</param>
public sealed record VeiCs2100Variant(int VariantIdentifier, int ItemIdentifier, string? AttributesJson, int? LiquidityScore);

/// <summary>One <c>reference_price_daily</c> row of the window.</summary>
public sealed record VeiCs2100Day(int VariantIdentifier, DateOnly PriceDate, int MarketplaceCount, decimal? ClosePrice, int TotalQuantity);
