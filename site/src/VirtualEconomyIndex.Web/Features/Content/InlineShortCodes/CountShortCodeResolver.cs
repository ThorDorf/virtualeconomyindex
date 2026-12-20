using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{count:marketplaces|items|variants|cases|collections}}</c>. Only <c>marketplaces</c> has a source: <c>GameHubQuery</c> carries
/// no total of items, variants, cases or collections, so those four show the missing value (convention W10).
/// </summary>
public sealed class CountShortCodeResolver(IMarketplaceListQuery marketplaceListQuery, InlineValueHtml values) : InlineShortCodeResolver("count")
{
    internal const string Marketplaces = "marketplaces";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1) || !string.Equals(invocation.Arguments[0], Marketplaces, StringComparison.Ordinal))
        {
            return null;
        }

        var marketplaces = await marketplaceListQuery.GetAsync(cancellationToken);
        return marketplaces.Marketplaces.Count == 0 ? null : values.Count(marketplaces.Marketplaces.Count);
    }
}
