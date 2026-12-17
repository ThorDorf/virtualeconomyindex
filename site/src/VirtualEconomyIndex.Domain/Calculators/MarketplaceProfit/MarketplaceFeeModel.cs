namespace VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

/// <summary>How a marketplace charges its fees.</summary>
public enum MarketplaceFeeModel
{
    /// <summary>Plain percentages of the price, each rounded half up to the cent.</summary>
    Percentage,

    /// <summary>The Steam Community Market rule of product specification section 5.1.</summary>
    SteamExact,
}
