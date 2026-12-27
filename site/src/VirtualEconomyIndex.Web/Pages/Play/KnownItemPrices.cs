using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play;

/// <summary>Which items of a game can be asked about with their price.</summary>
/// <param name="GameSlug">The game.</param>
/// <param name="SaleSourceName">The source of its sales in <c>source_price_daily</c>.</param>
/// <param name="MinimumPrice">In the currency of the game.</param>
/// <param name="MinimumMarketplaceCount">The number of marketplaces that must sell the item.</param>
/// <param name="MaximumItemCount">The number of items whose sales are looked at, those with the highest value for sale first.</param>
/// <param name="KnownItemCount">The number of items that are returned.</param>
/// <param name="MaximumNameLength">The longest name that fits.</param>
/// <param name="CalculatedSinceUtc">The oldest price that counts as fresh.</param>
/// <param name="FirstSaleDate">The first day whose sales count.</param>
/// <param name="LastSaleDate">The last one.</param>
/// <param name="MaximumDistanceFromSales">How many times higher or lower than its average sale a price may be.</param>
public sealed record KnownItemPricesRequest(
    string GameSlug,
    string SaleSourceName,
    decimal MinimumPrice,
    int MinimumMarketplaceCount,
    int MaximumItemCount,
    int KnownItemCount,
    int MaximumNameLength,
    DateTime CalculatedSinceUtc,
    DateOnly FirstSaleDate,
    DateOnly LastSaleDate,
    decimal MaximumDistanceFromSales);

/// <summary>
/// The items of a game that players spent the most on, with a fresh price near what buyers really paid: a price far from the
/// sales is a wish of the seller, not true.
/// </summary>
public sealed class KnownItemPrices(ISaleCountsQuery saleCountsQuery)
{
    /// <summary>The variants with their prices, the best known first.</summary>
    public async Task<IReadOnlyList<(int VariantIdentifier, decimal Price)>> GetAsync(KnownItemPricesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var prices = await saleCountsQuery.GetPricesAsync(request.GameSlug, request.MinimumPrice, request.MinimumMarketplaceCount, request.MaximumItemCount, request.CalculatedSinceUtc, request.MaximumNameLength, cancellationToken);
        var soldValues = await saleCountsQuery.GetSoldValuesAsync([.. prices.Keys], request.SaleSourceName, request.FirstSaleDate, request.LastSaleDate, cancellationToken);
        return
        [
            .. soldValues
                .Where(sold => IsTrue(prices[sold.Key], sold.Value.AveragePrice, request.MaximumDistanceFromSales))
                .OrderByDescending(sold => sold.Value.TotalValue)
                .ThenBy(sold => sold.Key)
                .Take(request.KnownItemCount)
                .Select(sold => (sold.Key, prices[sold.Key])),
        ];
    }

    private static bool IsTrue(decimal price, decimal averageSale, decimal maximumDistance) =>
        price <= averageSale * maximumDistance && averageSale <= price * maximumDistance;
}
