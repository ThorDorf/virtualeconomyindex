namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The closing price of one day, in United States dollars.</summary>
public sealed record DailyClose(DateOnly Date, decimal Close);
