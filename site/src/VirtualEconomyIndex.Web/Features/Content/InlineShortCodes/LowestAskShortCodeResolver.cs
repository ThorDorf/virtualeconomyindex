using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{lowest-ask:item}}</c>: the lowest ask across marketplaces for the default variant (or <c>item/variant</c>), with the marketplace name.</summary>
public sealed class LowestAskShortCodeResolver(
    IItemPageQuery itemPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("lowest-ask")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1) || !ItemReference.TryParse(invocation.Arguments[0], out var reference))
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(GetGameSlug(context, options), reference.ItemSlug, cancellationToken);
        var current = priceFilter.KeepCurrent(item.FindVariant(reference.VariantSlug)?.LowestPrice);
        return current is null ? null : values.MoneyOnMarketplace(current);
    }
}
