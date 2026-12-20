using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{change:item:24h|7d|30d}}</c>: the percent change of the default variant (or <c>item/variant</c>) over the period.</summary>
public sealed class ChangeShortCodeResolver(
    IItemPageQuery itemPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("change")
{
    internal const string Window24Hours = "24h";
    internal const string Window7Days = "7d";
    internal const string Window30Days = "30d";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 2) || !ItemReference.TryParse(invocation.Arguments[0], out var reference))
        {
            return null;
        }

        var window = invocation.Arguments[1];
        if (window is not (Window24Hours or Window7Days or Window30Days))
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(GetGameSlug(context, options), reference.ItemSlug, cancellationToken);
        var variant = item.FindVariant(reference.VariantSlug);

        // A change of a stale price is a stale number: derived metrics use current prices only (specification 2.3).
        if (variant is null || priceFilter.KeepCurrent(variant.ReferencePrice) is null)
        {
            return null;
        }

        decimal? change = window switch
        {
            Window24Hours => variant.ChangePercent24Hours,
            Window7Days => variant.ChangePercent7Days,
            _ => variant.ChangePercent30Days,
        };
        return change is null ? null : values.ChangePercent(change);
    }
}
