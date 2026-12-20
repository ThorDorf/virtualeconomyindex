using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// <c>{{index-change:index:7d|30d|1y}}</c>: the percent change of the index over the period. The index read model has no 24 hour
/// change, so <c>24h</c> shows the missing value (convention W10).
/// </summary>
public sealed class IndexChangeShortCodeResolver(IIndexPageQuery indexPageQuery, InlineValueHtml values) : InlineShortCodeResolver("index-change")
{
    internal const string Window24Hours = "24h";
    internal const string Window7Days = "7d";
    internal const string Window30Days = "30d";
    internal const string Window1Year = "1y";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 2) || invocation.Arguments[1] is not (Window24Hours or Window7Days or Window30Days or Window1Year))
        {
            return null;
        }

        var index = await indexPageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        if (index is null)
        {
            return null;
        }

        decimal? change = invocation.Arguments[1] switch
        {
            Window7Days => index.Statistics.ChangePercent7Days,
            Window30Days => index.Statistics.ChangePercent30Days,
            Window1Year => index.Statistics.ChangePercent1Year,
            _ => null,
        };
        return change is null ? null : values.ChangePercent(change);
    }
}
