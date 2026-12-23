namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The orders of one item in one station, added up while the pages arrive.</summary>
internal sealed class EveHubMarket
{
    public decimal? LowestSellPrice { get; private set; }

    public decimal? HighestBuyPrice { get; private set; }

    /// <summary>The units on sale.</summary>
    public long UnitsOnSale { get; private set; }

    public void Add(EveMarketOrder order)
    {
        if (order.IsBuyOrder)
        {
            HighestBuyPrice = Math.Max(HighestBuyPrice ?? 0m, order.Price);
            return;
        }

        LowestSellPrice = Math.Min(LowestSellPrice ?? decimal.MaxValue, order.Price);
        UnitsOnSale += order.UnitsLeft;
    }
}

/// <summary>One market order.</summary>
internal readonly record struct EveMarketOrder(int TypeIdentifier, long StationIdentifier, bool IsBuyOrder, decimal Price, long UnitsLeft);
