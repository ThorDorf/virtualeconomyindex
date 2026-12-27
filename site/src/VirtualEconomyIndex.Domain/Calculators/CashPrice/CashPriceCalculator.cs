namespace VirtualEconomyIndex.Domain.Calculators.CashPrice;

/// <summary>What is left of one piece when it is sold for real money.</summary>
public static class CashPriceCalculator
{
    /// <summary>
    /// The best marketplace for the seller and what is left there after its fee; null when no fee is known. An offer above
    /// <paramref name="cheapestPrice"/> counts only up to it: nobody pays more where the same item is cheaper elsewhere.
    /// The fee is rounded up to the cent, as marketplaces do, so a piece that costs a cent brings nothing.
    /// </summary>
    /// <param name="cheapestPrice">The cheapest offer of the item on any marketplace.</param>
    /// <param name="offers">The cheapest offer of each marketplace with the highest fee it takes from a seller, or null when that is not known.</param>
    public static CashPriceResult? Best(decimal cheapestPrice, IEnumerable<CashPriceOffer> offers)
    {
        ArgumentNullException.ThrowIfNull(offers);
        return offers
            .Where(offer => offer.SellerFeePercent is not null)
            .Select(offer => new CashPriceResult(offer.MarketplaceName, Left(Math.Min(cheapestPrice, offer.Price), offer.SellerFeePercent!.Value)))
            .OrderByDescending(result => result.Amount)
            .ThenBy(result => result.MarketplaceName, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private static decimal Left(decimal price, decimal feePercent)
    {
        var cents = Math.Floor(price * 100m);
        return Math.Max(0m, cents - Math.Ceiling(cents * feePercent / 100m)) / 100m;
    }
}

/// <summary>An offer and the fee of its marketplace.</summary>
public sealed record CashPriceOffer(string MarketplaceName, decimal Price, decimal? SellerFeePercent);

/// <summary>Where to sell and what is left.</summary>
public sealed record CashPriceResult(string MarketplaceName, decimal Amount);
