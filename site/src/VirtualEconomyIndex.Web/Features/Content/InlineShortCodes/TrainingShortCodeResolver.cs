using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{training:list:cost|method:lowest|highest}}</c>: the cheapest or the most expensive method of a training price list, or what
/// the highest level costs with it.
/// </summary>
public sealed class TrainingShortCodeResolver(
    ItemPriceListMethodComparer comparer,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("training")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 3)
            || await comparer.CompareAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken) is not { Bars.Count: > 0 } comparison)
        {
            return null;
        }

        var bar = invocation.Arguments[2] switch { "lowest" => comparison.Bars[0], "highest" => comparison.Bars[^1], _ => null };
        return (bar, invocation.Arguments[1]) switch
        {
            ({ } shown, "cost") => values.Text(shown.CostText),
            ({ } shown, "method") => values.Text(shown.Name),
            _ => null,
        };
    }
}
