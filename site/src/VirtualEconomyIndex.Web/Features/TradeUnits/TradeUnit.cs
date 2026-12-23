using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Features.TradeUnits;

/// <summary>Reads the price of the item once per request; the game is the one in the route.</summary>
public sealed class TradeUnit(
    IHttpContextAccessor httpContextAccessor,
    IItemPageQuery itemPageQuery,
    IStringLocalizer<TradeUnit> text,
    IOptions<TradeUnitOptions> options) : ITradeUnit
{
    private const string GameSlugRouteValue = "gameSlug";
    private const decimal WholeNumbersFrom = 100m;
    private Task<decimal?>? unitPrice;

    public async Task<string?> CountAsync(decimal? amount, CancellationToken cancellationToken)
    {
        if (amount is null
            || httpContextAccessor.HttpContext?.Request.RouteValues[GameSlugRouteValue] is not string gameSlug
            || !options.Value.ItemSlugs.TryGetValue(gameSlug, out var itemSlug))
        {
            return null;
        }

        var price = await (unitPrice ??= ReadPriceAsync(gameSlug, itemSlug, cancellationToken));
        if (price is not > 0m || price == amount)
        {
            return null;
        }

        var units = amount.Value / price.Value;
        if (units < options.Value.MinimumUnits)
        {
            return null;
        }

        var count = units.ToString(units >= WholeNumbersFrom ? "#,##0" : "0.#", CultureInfo.InvariantCulture);
        return count == "1" ? text["One." + gameSlug].Value : text["Many." + gameSlug, count].Value;
    }

    private async Task<decimal?> ReadPriceAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken);
        return item?.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier)?.ReferencePrice?.Amount;
    }
}
