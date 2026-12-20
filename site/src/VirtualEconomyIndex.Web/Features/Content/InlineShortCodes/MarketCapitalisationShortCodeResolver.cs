using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;


/// <summary><c>{{market-capitalisation:game}}</c>: the listed market capitalisation of the game at its newest current snapshot.</summary>
public sealed class MarketCapitalisationShortCodeResolver(
    IGameHubQuery gameHubQuery,
    IMarketCapitalisationQuery marketCapitalisationQuery,
    CurrentPriceFilter priceFilter,
    InlineValueHtml values,
    TimeProvider timeProvider,
    IOptions<InlineShortCodeOptions> options) : InlineShortCodeResolver("market-capitalisation")
{
    private const string DollarCode = "USD";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 1))
        {
            return null;
        }

        var hub = await gameHubQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        if (hub is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var from = now.AddDays(-options.Value.MarketCapitalisationLookbackDays);
        var capitalisation = await marketCapitalisationQuery.GetAsync(
            CapitalisationScopeType.Game, hub.Game.Identifier, from, now, dailyClosesOnly: false, cancellationToken);
        if (capitalisation is null || capitalisation.Snapshots.Count == 0)
        {
            return null;
        }

        var newest = capitalisation.Snapshots[^1];
        if (!priceFilter.IsCurrent(newest.SnapshotAtUtc))
        {
            return null;
        }

        return values.MarketValue(newest.ListedValue, DollarCode, values.MarketCapitalisationSource, newest.SnapshotAtUtc);
    }
}
