using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{key-price}}</c>: the reference price of the key of the case named by <c>KeyPriceContainerSlug</c>, else the key
/// price the case valuation counts with (<c>ContainerValuation:DefaultKeyPrice</c>): most keys cannot be traded and have no market price.
/// </summary>
public sealed class KeyPriceShortCodeResolver(
    IContainerPageQuery containerPageQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    IDisplayFormatter formatter,
    IOptions<InlineShortCodeOptions> options,
    IOptions<ContainerValuationJobOptions> valuationOptions) : InlineShortCodeResolver("key-price")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 0))
        {
            return null;
        }

        var containerSlug = options.Value.KeyPriceContainerSlug;
        var container = string.IsNullOrWhiteSpace(containerSlug)
            ? null
            : await containerPageQuery.GetAsync(GetGameSlug(context, options), containerSlug, cancellationToken);
        var current = priceFilter.KeepCurrent(container?.Key?.ReferencePrice);
        return current is null ? values.Text(formatter.FormatPrice(valuationOptions.Value.DefaultKeyPrice)) : values.Money(current);
    }
}
