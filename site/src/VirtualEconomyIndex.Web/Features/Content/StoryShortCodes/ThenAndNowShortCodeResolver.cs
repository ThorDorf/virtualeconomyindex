using System.Globalization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{then-now:days:item}}</c>: what one item cost on the first day with a price among the last so many days, against now. For a
/// game whose economy starts again, that first day is the start of the season.
/// </summary>
public sealed class ThenAndNowShortCodeResolver(
    StoryPanelFactory panels,
    IPriceHistoryQuery historyQuery,
    IDisplayFormatter formatter,
    TimeProvider timeProvider) : IShortCodeResolver
{
    private const int MaximumDays = 366;

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "then-now", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        if (invocation.Arguments is not [var length, var argument]
            || !int.TryParse(length, NumberStyles.None, CultureInfo.InvariantCulture, out var days)
            || days is < 2 or > MaximumDays
            || context.GameSlug is not { Length: > 0 } gameSlug
            || await panels.CreateAsync(gameSlug, argument, cancellationToken) is not { Panel: var panel }
            || await panels.FindVariantIdentifierAsync(gameSlug, argument, cancellationToken) is not { } variantIdentifier)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var history = await historyQuery.GetAsync(variantIdentifier, null, now.AddDays(-days), now, PriceHistoryGranularity.Daily, cancellationToken);
        if (history is not { Points: [var first, _, ..] })
        {
            return null;
        }

        var firstDay = formatter.FormatDate(new DateTimeOffset(DateTime.SpecifyKind(first.PeriodStartUtc, DateTimeKind.Utc)));
        return new BlockShortCodeResult(
            ItemStoryShortCodeResolver.PanelsPartialPath,
            StoryPanelFactory.Pair(
                panel with { Kind = firstDay, Number = panels.Money(first.Close) },
                panel with { Kind = panels.Text("Now") }));
    }
}
