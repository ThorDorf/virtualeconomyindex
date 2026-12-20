using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;


/// <summary>
/// <c>{{marketplace-link:marketplace}}</c>: the marketplace name as a link. Address, <c>rel</c> and label come from
/// <see cref="IOutboundMarketplaceLinkBuilder"/> (decision MON-5); a marketplace that is not displayed gives the missing value.
/// </summary>
public sealed class MarketplaceLinkShortCodeResolver(
    IMarketplacePageQuery marketplacePageQuery,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values) : InlineShortCodeResolver("marketplace-link")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var marketplace = await marketplacePageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        if (marketplace is null)
        {
            return null;
        }

        var link = linkBuilder.Build(marketplace.Marketplace.Slug, null, null, AffiliatePlacement.ItemSummary);
        return values.MarketplaceLink(marketplace.Marketplace.Name, link);
    }
}
