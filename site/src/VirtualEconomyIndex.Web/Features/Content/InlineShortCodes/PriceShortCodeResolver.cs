using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{price:item}}</c> and <c>{{price:item/variant}}</c>: the reference price of the default or the named variant, in the currency of the game of the page.</summary>
public sealed class PriceShortCodeResolver(
    IItemPageQuery itemPageQuery,
    IVariantPageQuery variantPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IGameSlugCache gameSlugCache,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("price")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1) || !ItemReference.TryParse(invocation.Arguments[0], out var reference))
        {
            return null;
        }

        var gameSlug = GetGameSlug(context, options);
        var price = reference.VariantSlug is null
            ? (await itemPageQuery.GetAsync(gameSlug, reference.ItemSlug, cancellationToken)).FindVariant(null)?.ReferencePrice
            : (await variantPageQuery.GetAsync(gameSlug, reference.ItemSlug, reference.VariantSlug, cancellationToken))?.ReferencePrice;
        var current = priceFilter.KeepCurrent(price);

        // The prices of a game with its own exchange are in its own currency, although the read model names dollars.
        return current is null ? null : values.Money(current with { CurrencyCode = gameSlugCache.GetCurrencyCode(gameSlug) ?? current.CurrencyCode });
    }
}
