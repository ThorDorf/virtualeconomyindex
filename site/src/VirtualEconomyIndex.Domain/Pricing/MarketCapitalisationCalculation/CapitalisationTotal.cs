namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The listed market capitalisation of a scope (game, item class or category).</summary>
public sealed record CapitalisationTotal(
    decimal ListedValue,
    decimal? EstimatedCapitalisation,
    int VariantCount,
    int PricedVariantCount);
