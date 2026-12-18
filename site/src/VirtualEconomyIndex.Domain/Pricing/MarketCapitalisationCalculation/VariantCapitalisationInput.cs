namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The inputs of one variant for the listed market capitalisation.
/// <paramref name="DailyListingTotals"/> holds the total listed quantity of each of the last 7 days that has one.
/// </summary>
public sealed record VariantCapitalisationInput(
    int VariantIdentifier,
    decimal? ReferencePrice,
    int MarketplaceCount,
    IReadOnlyList<int> DailyListingTotals,
    long? EstimatedSupply);
