using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{times:dear-item:cheap-item}}</c>: how many of the second item the first one buys, as a whole number with two or three
/// leading figures. The items are written as in <see cref="ItemStoryShortCodeResolver"/>. A sentence whose first item is not dearer is left out.
/// </summary>
public sealed class TimesShortCodeResolver(StoryPanelFactory panels, InlineValueHtml values, IOptions<InlineShortCodeOptions> options)
    : InlineShortCodeResolver("times")
{
    private const decimal Million = 1_000_000m;

    /// <summary>Below this many times the half is printed too: "2.5 times" and not "3 times".</summary>
    private const decimal WholeNumberStart = 10m;

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 2)
            || await panels.CreateAsync(GetGameSlug(context, options), invocation.Arguments[0], cancellationToken) is not { } dear
            || await panels.CreateAsync(GetGameSlug(context, options), invocation.Arguments[1], cancellationToken) is not { Price: > 0m } cheap
            || dear.Price < cheap.Price * 1.1m)
        {
            return null;
        }

        var times = dear.Price / cheap.Price;
        return values.Text(times switch
        {
            >= Million => (times / Million).ToString("0.#", CultureInfo.InvariantCulture) + " million",
            >= WholeNumberStart => times.ToString("#,0", CultureInfo.InvariantCulture),
            _ => times.ToString("0.#", CultureInfo.InvariantCulture),
        });
    }
}
