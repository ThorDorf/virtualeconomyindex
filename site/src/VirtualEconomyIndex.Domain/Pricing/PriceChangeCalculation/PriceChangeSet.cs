namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The three change percentages of a price. A change is <c>null</c> when its earlier value is missing.</summary>
public sealed record PriceChangeSet(PercentageChange? Change24Hours, PercentageChange? Change7Days, PercentageChange? Change30Days);
