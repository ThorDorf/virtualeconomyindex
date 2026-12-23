namespace VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

/// <summary>What the exchange inside a game takes from the seller, for each item sold.</summary>
/// <param name="Percent">The share of the price, in percent.</param>
/// <param name="StartPrice">Below this price nothing is taken.</param>
/// <param name="Maximum">The most that is taken for one item, or null without a limit.</param>
/// <param name="IsRoundedDown">True when the game takes whole coins only.</param>
/// <param name="OrderFeePercent">What it costs to place an order, for the buyer and for the seller; a trade with a standing order has no such fee.</param>
public sealed record PlayerExchangeTax(decimal Percent, decimal StartPrice = 0m, decimal? Maximum = null, bool IsRoundedDown = false, decimal OrderFeePercent = 0m)
{
    public decimal On(decimal price)
    {
        if (price < StartPrice)
        {
            return 0m;
        }

        var tax = price * Percent / 100m;
        return Math.Min(Maximum ?? decimal.MaxValue, IsRoundedDown ? Math.Floor(tax) : tax);
    }

    /// <summary>What the seller keeps of the price.</summary>
    public decimal After(decimal price) => price - On(price);

    /// <summary>What is left when an item is bought by an order at the highest buy price and sold by an order at the lowest sell price.</summary>
    public decimal FlipProfit(decimal highestBuyPrice, decimal lowestSellPrice) => After(lowestSellPrice) - highestBuyPrice - (lowestSellPrice + highestBuyPrice) * OrderFeePercent / 100m;
}
