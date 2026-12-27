using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>The page of each sale whose cards all have prices, with the day of the newest one.</summary>
public sealed class SteamTradingCardsSitemapPathSource(SteamTradingCardPriceStore store, IOptions<SteamTradingCardOptions> options) : StaticSitemapPathSource
{
    protected override ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<SitemapUrl>>(
        [.. options.Value.Sales
            .Select(sale => SteamSaleSeries.Create(sale, store.Find))
            .OfType<SteamSaleSeries>()
            .Select(series => new SitemapUrl(SteamTradingCardsModel.PathOf(series.Sale, options.Value), series.Last.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))]);
}
