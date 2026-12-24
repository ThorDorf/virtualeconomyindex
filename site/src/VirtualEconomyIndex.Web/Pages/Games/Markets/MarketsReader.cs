using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>Reads the price gaps of a game for its Markets page and its start page.</summary>
public sealed class MarketsReader(
    IPriceGapQuery priceGapQuery,
    IGameListQuery gameListQuery,
    IDisplayFormatter formatter,
    IOptions<MarketsOptions> options)
{
    /// <summary>The released games that have a Markets page.</summary>
    public async Task<IReadOnlyList<GameListEntryReadModel>> GetGamesAsync(CancellationToken cancellationToken) =>
        [.. (await gameListQuery.GetAsync(cancellationToken)).Games.Where(game => options.Value.GameSlugs.Contains(game.Slug, StringComparer.Ordinal))];

    /// <summary>Null for a game with one place to trade, and while no gap is found.</summary>
    public async Task<MarketsContent?> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.GameSlugs.Contains(gameSlug, StringComparer.Ordinal))
        {
            return null;
        }

        var gaps = await priceGapQuery.GetAsync(
            gameSlug,
            new PriceGapRules(
                settings.MinimumPrice,
                settings.MinimumQuantity,
                settings.MinimumTotalQuantity,
                settings.MinimumGapPercent,
                settings.MaximumGapPercent,
                settings.MaximumReferenceDistancePercent,
                settings.MaximumSaleAboveReferencePercent,
                settings.MaximumAgeMinutes,
                settings.ItemCount),
            cancellationToken);
        if (gaps.Differences.Count == 0)
        {
            return null;
        }

        var traded = gaps.Trades.Select(gap => gap.ItemSlug).ToHashSet(StringComparer.Ordinal);
        return new MarketsContent(
            [.. gaps.Trades.Select(gap => ToGap(gap, isTrade: true))],
            [.. gaps.Differences.Where(gap => !traded.Contains(gap.ItemSlug)).Select(gap => ToGap(gap, isTrade: false))],
            [.. gaps.Cheapest.Select(place => (place.Name, (int)Math.Round(place.CheapestCount * 100m / gaps.ComparedCount))).Where(place => place.Item2 > 0)],
            [.. gaps.Cheapest.Where(place => !place.IsBuyerFeeKnown).Select(place => place.Name)],
            [.. gaps.Cheapest.Where(place => place.IsSellerFeeKnown).Select(place => place.Name)]);
    }

    private MarketGap ToGap(PriceGapReadModel gap, bool isTrade) => new(
        gap.VariantIdentifier,
        GameHubItemReader.ShortName(gap.ItemName),
        VariantLabels.Shown(gap.VariantLabel),
        gap.PagePath,
        gap.ImageSourceUrl,
        gap.ItemSlug,
        gap.VariantSlug,
        gap.LowMarketplace.Slug,
        gap.LowMarketplace.Name,
        formatter.FormatPrice(gap.LowPrice),
        gap.HighMarketplace.Name,
        formatter.FormatPrice(gap.HighPrice),
        isTrade ? formatter.FormatSignedAmount(gap.Gap) : formatter.FormatPrice(gap.Gap),
        isTrade);
}
