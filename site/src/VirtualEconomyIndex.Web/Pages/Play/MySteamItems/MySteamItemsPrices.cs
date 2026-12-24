using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.CashPrice;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Puts names and prices to the lines of an inventory.</summary>
public sealed class MySteamItemsPrices(
    IOwnedItemsQuery query,
    IMarketplaceFeeScheduleProvider fees,
    IOptions<MySteamItemsOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>The year that is summed up: this one, and all through January still the last one.</summary>
    public int Year => MySteamItemsCard.YearOf(Today);

    public DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    public async Task<IReadOnlyList<MySteamItemsItem>> GetAsync(string gameSlug, IReadOnlyList<(string Name, int Quantity)> lines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var start = new DateOnly(Year, 1, 1);
        var known = await query.GetAsync(gameSlug, [.. lines.Select(line => line.Name)], start, start.AddDays(options.Value.StartDays - 1), cancellationToken);
        var cashFees = GetCashFees().ToDictionary(fee => fee.ConnectorName, fee => fee.HighestSellerFeePercent, StringComparer.Ordinal);
        var items = new List<MySteamItemsItem>();
        foreach (var (marketName, quantity) in lines)
        {
            if (quantity > 0 && known.TryGetValue(marketName, out var item))
            {
                var name = HigherOrLowerItemName.Of(item.ItemName, item.VariantLabel, item.CategoryPath);
                var best = CashPriceCalculator.Best(
                    item.CheapestPrice,
                    item.Offers.Select(offer => new CashPriceOffer(offer.MarketplaceName, offer.Price, cashFees.GetValueOrDefault(offer.ConnectorName))));
                items.Add(new MySteamItemsItem(
                    item.VariantIdentifier, name.Title, name.Kind, item.ImageSourceUrl, item.PagePath, quantity, item.Price, item.StartPrice, best?.Amount, best?.MarketplaceName, item.VariantPath));
            }
        }

        return items;
    }

    /// <summary>The marketplaces that pay out real money and say what they take from a seller. What is sold on Steam stays on Steam.</summary>
    public IReadOnlyList<MarketplaceFeeSettings> GetCashFees() =>
        [.. fees.GetAll().Where(fee => fee.HighestSellerFeePercent is not null && fee.Schedule.FeeModel == MarketplaceFeeModel.Percentage)];
}
