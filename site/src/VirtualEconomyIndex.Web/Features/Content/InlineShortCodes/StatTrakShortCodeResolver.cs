using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{stattrak:typical-premium|cheaper-share|compared}}</c>: one figure of the comparison of StatTrak with normal prices.</summary>
public sealed class StatTrakShortCodeResolver(
    IStatTrakPriceQuery query,
    InlineValueHtml values,
    IOptions<InlineShortCodeOptions> options,
    IOptions<TableShortCodeOptions> tableOptions) : InlineShortCodeResolver("stattrak")
{
    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var gameSlug = GetGameSlug(context, options);
        var pairs = await query.GetAsync(gameSlug, tableOptions.Value.MinimumMarketplaceCount(gameSlug), cancellationToken);
        return pairs.Count < tableOptions.Value.MinimumStatTrakPairs
            ? null
            : invocation.Arguments[0] switch
            {
                "typical-premium" => values.ChangePercent(StatTrakStatistics.TypicalPremiumPercent(pairs)),
                "cheaper-share" => values.SharePercent(StatTrakStatistics.CheaperSharePercent(pairs)),
                "compared" => values.Count(pairs.Count),
                _ => null,
            };
    }
}
