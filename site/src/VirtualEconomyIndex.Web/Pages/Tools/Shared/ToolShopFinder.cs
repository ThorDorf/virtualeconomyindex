using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>Finds the marketplaces a visitor can buy an item on, in the order of what it costs there and never of who pays us.</summary>
public sealed class ToolShopFinder(
    IMarketplaceComparisonQuery comparisonQuery,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<ToolShared> text,
    IOptions<ToolsOptions> options)
{
    /// <summary>The cheapest marketplaces of a version; null when none has it, and in a game whose items are only traded inside the game.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="itemSlug">The item.</param>
    /// <param name="variantIdentifier">The version of it.</param>
    /// <param name="variantSlug">The version of it, as it stands in an address.</param>
    /// <param name="referencePrice">The usual price: an offer far away from it is a joke or a mistake and is left out.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    public async Task<ToolShops?> FindAsync(string gameSlug, string itemSlug, int variantIdentifier, string variantSlug, decimal? referencePrice, CancellationToken cancellationToken)
    {
        if (!formatter.PricesAreConvertible)
        {
            return null;
        }

        var furthest = 1m + (options.Value.MaximumAskDistancePercent / 100m);
        bool IsNear(decimal price) => referencePrice is not > 0m || Math.Max(price, referencePrice.Value) <= Math.Min(price, referencePrice.Value) * furthest;
        var comparison = await comparisonQuery.GetAsync(variantIdentifier, cancellationToken);
        var shops = (comparison?.Rows ?? [])
            .Select(row => (row.MarketplaceName, row.MarketplaceSlug, Price: (row.TotalBuyerPrice ?? row.ListedAsk).Amount))
            .Where(offer => IsNear(offer.Price))
            .OrderBy(offer => offer.Price)
            .Take(options.Value.OfferedShops)
            .Select(offer => LinkTo(offer.MarketplaceSlug, offer.MarketplaceName, offer.Price, gameSlug, itemSlug, variantSlug))
            .ToList();
        return shops.Count == 0 ? null : new ToolShops(text["ShopsLabel"].Value, shops);
    }

    /// <summary>The button to one marketplace.</summary>
    public ToolShop LinkTo(string marketplaceSlug, string name, decimal price, string gameSlug, string itemSlug, string variantSlug)
    {
        var link = linkBuilder.Build(marketplaceSlug, $"{gameSlug}/{itemSlug}", variantSlug, AffiliatePlacement.Tool);
        return new ToolShop(name, formatter.FormatPrice(price), link.Url, link.Rel, link.LabelText);
    }
}
