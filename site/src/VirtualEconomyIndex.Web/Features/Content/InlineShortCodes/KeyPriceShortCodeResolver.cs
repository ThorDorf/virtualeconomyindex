using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{key-price}}</c>: the reference price of the key of the case named by <c>KeyPriceContainerSlug</c>.</summary>
public sealed class KeyPriceShortCodeResolver(
    IContainerPageQuery containerPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("key-price")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var containerSlug = options.Value.KeyPriceContainerSlug;
        if (!HasArguments(invocation, 0) || string.IsNullOrWhiteSpace(containerSlug))
        {
            return null;
        }

        var container = await containerPageQuery.GetAsync(GetGameSlug(context, options), containerSlug, cancellationToken);
        var current = priceFilter.KeepCurrent(container?.Key?.ReferencePrice);
        return current is null ? null : values.Money(current);
    }
}
