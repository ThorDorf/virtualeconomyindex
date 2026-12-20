using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{case-price:case}}</c>: the reference price of the case.</summary>
public sealed class CasePriceShortCodeResolver(
    IContainerPageQuery containerPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("case-price")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var container = await containerPageQuery.GetAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken);
        var current = priceFilter.KeepCurrent(container?.ReferencePrice);
        return current is null ? null : values.Money(current);
    }
}
