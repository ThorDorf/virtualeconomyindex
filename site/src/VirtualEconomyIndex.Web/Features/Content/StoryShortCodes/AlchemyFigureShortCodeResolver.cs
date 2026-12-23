using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary><c>{{alchemy-figure:profit|hour}}</c>: what the best item for High Level Alchemy earns with one cast, or with an hour of casting.</summary>
public sealed class AlchemyFigureShortCodeResolver(HighAlchemyRanking ranking, StoryPanelFactory panels, InlineValueHtml values, IOptions<InlineShortCodeOptions> options)
    : InlineShortCodeResolver("alchemy-figure")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1)
            || await ranking.GetAsync(GetGameSlug(context, options), cancellationToken) is not { Entries: [{ Item: var best }, ..] } result)
        {
            return null;
        }

        return invocation.Arguments[0] switch
        {
            "profit" => values.Text(panels.Money(best.ProfitPerCast)),
            "hour" => values.Text(panels.Money(best.ProfitPerCast * result.Rules.CastsPerHour)),
            _ => null,
        };
    }
}
