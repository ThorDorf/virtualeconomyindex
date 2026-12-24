using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{training-figure:cost|units|hours:way}}</c>: one number about a way to train, which is written as in <see cref="TrainingStory"/>:
/// what it costs, how many of the item it takes, or the whole hours it takes at least.
/// </summary>
public sealed class TrainingFigureShortCodeResolver(TrainingStory story, StoryPanelFactory panels, InlineValueHtml values, IOptions<InlineShortCodeOptions> options)
    : InlineShortCodeResolver("training-figure")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 2)
            || await story.FindAsync(GetGameSlug(context, options), invocation.Arguments[1], cancellationToken) is not { } way)
        {
            return null;
        }

        return invocation.Arguments[0] switch
        {
            "cost" => values.Text(panels.Money(way.Cost)),
            "units" => values.Text(way.Units.ToString("#,0", CultureInfo.InvariantCulture)),
            "hours" when way.Hours is { } hours => values.Text(hours.ToString("#,0", CultureInfo.InvariantCulture)),
            _ => null,
        };
    }
}
