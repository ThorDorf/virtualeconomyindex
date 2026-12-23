using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:marketplace-comparison:item}}</c>: the default variant of an item on each marketplace, in the order of the read
/// model (total buyer price). It has its own partial because it carries outbound links and the affiliate disclosure (decision MON-5).
/// </summary>
public sealed class MarketplaceComparisonShortCodeResolver(
    IItemPageQuery itemPageQuery,
    IMarketplaceComparisonQuery comparisonQuery,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    TableBlockFactory table) : IShortCodeResolver
{
    internal const string Key = "marketplace-comparison";
    private const string PartialPath = "~/Pages/EditorialBlocks/Tables/_MarketplaceComparisonBlock.cshtml";

    public bool CanResolve(ShortCodeInvocation invocation) => TableShortCodeResolver.IsTable(invocation, Key);

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if (invocation.Arguments.Count != 2 || string.IsNullOrWhiteSpace(invocation.Arguments[1]))
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(table.GameSlug(context), invocation.Arguments[1], cancellationToken);
        var variant = item?.Variants.FirstOrDefault(candidate => candidate.Identifier == item.DefaultVariantIdentifier);
        if (item is null || variant is null)
        {
            return null;
        }

        var comparison = await comparisonQuery.GetAsync(variant.Identifier, cancellationToken);
        var offers = (comparison?.Rows ?? [])
            .Take(table.Options.MaximumRowCount)
            .Select(row => Offer(row, $"{item.Game.Slug}/{item.Item.Slug}", variant.Slug))
            .ToList();
        return offers.Count == 0
            ? null
            : new BlockShortCodeResult(
                PartialPath,
                new MarketplaceComparisonBlockViewModel(
                    table.Text("ItemWithVariant", item.Item.Name, variant.Label), offers, table.Options.FeesMethodologyPath));
    }

    private MarketplaceOffer Offer(MarketplaceComparisonRowReadModel row, string itemSlug, string variantSlug)
    {
        var link = linkBuilder.Build(row.MarketplaceSlug, itemSlug, variantSlug, AffiliatePlacement.ComparisonTable);
        return new MarketplaceOffer(
            Name: row.MarketplaceName,
            ProfileUrl: null,
            LogoUrl: null,
            LowestAsk: row.ListedAsk.Amount,
            HighestBid: row.HighestBuyOrderPrice?.Amount,
            TotalBuyerPrice: row.TotalBuyerPrice?.Amount,
            Listings: row.Quantity,
            ObservedAt: new DateTimeOffset(DateTime.SpecifyKind(row.ListedAsk.ObservedAtUtc, DateTimeKind.Utc)),
            OutboundUrl: link.Url,
            IsAffiliate: link.IsAffiliate,
            IsSponsored: false);
    }
}
