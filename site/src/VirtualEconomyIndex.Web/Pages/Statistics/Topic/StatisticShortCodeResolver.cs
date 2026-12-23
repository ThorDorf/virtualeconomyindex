using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>
/// <c>{{statistic:cs2-case-prices.median-case-price}}</c>: one figure of a statistics page. The key names its topic, so an
/// article or a press note can quote the same figure.
/// </summary>
public sealed class StatisticShortCodeResolver(IStatisticsQuery statisticsQuery, StatisticFigureText figureText, InlineValueHtml values) : InlineShortCodeResolver("statistic")
{
    private const char TopicSeparator = '.';

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1) || invocation.Arguments[0].IndexOf(TopicSeparator, StringComparison.Ordinal) is not (> 0 and var separator))
        {
            return null;
        }

        var key = invocation.Arguments[0];
        var statistics = await statisticsQuery.GetAsync(key[..separator], cancellationToken);
        var figure = statistics?.Figures.FirstOrDefault(candidate => string.Equals(candidate.Key, key, StringComparison.Ordinal));
        if (figure is null || figureText.Format(figure) is not { } text)
        {
            return null;
        }

        // Money keeps its amount and time in the markup, so the visitor's currency applies to it.
        return figure is { Unit: StatisticsFigureUnit.Money, Value: { } amount, ObservedAtUtc: { } observedAtUtc }
            ? values.Money(amount, CurrencyCode.UnitedStatesDollar.Value, values.ReferencePriceSource, observedAtUtc)
            : values.Text(text);
    }
}
