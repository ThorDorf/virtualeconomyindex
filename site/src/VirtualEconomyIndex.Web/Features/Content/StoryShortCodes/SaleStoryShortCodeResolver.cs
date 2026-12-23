using System.Globalization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Fees;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// Blocks about selling one item: <c>{{sale:offers:item}}</c>, the lowest offer on the cheapest marketplace against the lowest offer
/// on the dearest one; <c>{{sale:keep:marketplace:marketplace:item}}</c>, what is left of its price after the seller fee of each.
/// </summary>
public sealed class SaleStoryShortCodeResolver(
    StoryPanelFactory panels,
    IItemPageQuery itemPageQuery,
    IMarketplaceComparisonQuery comparisonQuery,
    IMarketplaceListQuery marketplaceListQuery) : IShortCodeResolver
{
    private const decimal CentsPerUnit = 100m;

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "sale", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        if (context.GameSlug is not { Length: > 0 } gameSlug)
        {
            return null;
        }

        var pair = invocation.Arguments switch
        {
            ["offers", var item] => await OffersAsync(gameSlug, item, cancellationToken),
            ["keep", var first, var second, var item] => await KeepAsync(gameSlug, first, second, item, cancellationToken),
            _ => null,
        };
        return pair is null ? null : new BlockShortCodeResult(ItemStoryShortCodeResolver.PanelsPartialPath, pair);
    }

    private async Task<StoryPanelsViewModel?> OffersAsync(string gameSlug, string argument, CancellationToken cancellationToken)
    {
        if (!ItemReference.TryParse(argument, out var reference)
            || await panels.CreateAsync(gameSlug, argument, cancellationToken) is not { Panel: var panel }
            || (await itemPageQuery.GetAsync(gameSlug, reference.ItemSlug, cancellationToken))?.FindVariant(reference.VariantSlug) is not { } variant
            || await comparisonQuery.GetAsync(variant.Identifier, cancellationToken) is not { Rows.Count: >= 2 } comparison)
        {
            return null;
        }

        var offers = comparison.Rows.Where(row => row.TotalBuyerPrice is not null || row.BuyerFeePercent is null).OrderBy(row => row.ListedAsk.Amount).ToList();
        return offers.Count < 2 ? null : StoryPanelFactory.Pair(Offer(offers[0]), Offer(offers[^1]));

        StoryPanel Offer(MarketplaceComparisonRowReadModel row) =>
            panel with { Kind = panels.Text("SaleOffer", row.MarketplaceName), Number = panels.Money(row.ListedAsk.Amount) };
    }

    private async Task<StoryPanelsViewModel?> KeepAsync(string gameSlug, string firstSlug, string secondSlug, string argument, CancellationToken cancellationToken)
    {
        if (await panels.CreateAsync(gameSlug, argument, cancellationToken) is not { } item)
        {
            return null;
        }

        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces;
        return Keep(firstSlug) is { } first && Keep(secondSlug) is { } second ? StoryPanelFactory.Pair(first, second) : null;

        StoryPanel? Keep(string slug)
        {
            if (marketplaces.FirstOrDefault(entry => string.Equals(entry.Slug, slug, StringComparison.Ordinal)) is not { Fees.IsConfirmed: true } marketplace
                || SellerProceedsCalculator.SellerProceedsCents(
                    (long)Math.Round(item.Price * CentsPerUnit, 0, MidpointRounding.AwayFromZero), marketplace.Fees.Schedule, SteamMarketFeeRates.Default) is not { } cents)
            {
                return null;
            }

            return item.Panel with
            {
                Kind = panels.Text("SaleKeep", marketplace.Name),
                Number = panels.Money(cents / CentsPerUnit),
                Url = string.Create(CultureInfo.InvariantCulture, $"/marketplaces/{marketplace.Slug}/"),
            };
        }
    }
}
