using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{key-price}}</c>: what the key of a case costs in the game, the key price the case valuation counts with
/// (<c>ContainerValuation:KeyPrice</c>).
/// </summary>
public sealed class KeyPriceShortCodeResolver(
    InlineValueHtml values,
    IDisplayFormatter formatter,
    IOptions<ContainerValuationJobOptions> valuationOptions) : InlineShortCodeResolver("key-price")
{
    protected override ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken) =>
        ValueTask.FromResult(HasArguments(invocation, 0) ? values.Text(formatter.FormatPrice(valuationOptions.Value.KeyPrice)) : null);
}
