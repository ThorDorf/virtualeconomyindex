using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>Finds how a player can gain in a game: price gaps between marketplaces, or flips on the one exchange of a RuneScape.</summary>
public sealed class MoneyReader(MarketsReader marketsReader, LastingFlipsBuilder flipsBuilder, IDisplayFormatter formatter, IStringLocalizer<MarketsModel> text)
{
    private const int MinimumRowCount = 2;

    /// <summary>The best <paramref name="count"/> ways, or null for a game without any today.</summary>
    public async Task<MoneyList?> ReadAsync(string gameSlug, string gameName, int count, CancellationToken cancellationToken)
    {
        if (await marketsReader.ReadAsync(gameSlug, cancellationToken) is { } markets)
        {
            var isTrade = markets.Trades.Count > 0;
            var rows = (isTrade ? markets.Trades : markets.Differences).Take(count).Select(RowOf).ToList();
            return rows.Count < MinimumRowCount
                ? null
                : new MoneyList(gameSlug, gameName, text[isTrade ? "TradesHeading" : "DifferencesHeading"].Value, text[isTrade ? "MoneyTradesNote" : "MoneyDifferencesNote"].Value, rows, MarketsPaths.Of(gameSlug));
        }

        if (await flipsBuilder.BuildAsync(gameSlug, isExcerpt: true, cancellationToken) is not { Rows.Count: >= MinimumRowCount } flips)
        {
            return null;
        }

        return new MoneyList(
            gameSlug,
            gameName,
            text["FlipsHeading"].Value,
            text["FlipsNote", flips.MinimumProfitableHours].Value,
            [.. flips.Rows.Take(count).Select(row => new MoneyRow(
                row.Flip.Name,
                null,
                row.Flip.PagePath,
                row.Flip.ImageKey,
                text["FlipHow", "+" + formatter.FormatCount((long)row.Flip.Profit, CountContext.Table), row.Flip.Record.ProfitableHours, row.Flip.Record.HourlyProfits.Count].Value,
                text["FlipGain", "+" + formatter.FormatCount((long)row.Flip.ProfitPerBuyLimit, CountContext.Table)].Value,
                IsProfit: true))],
            flips.LinkUrl!);
    }

    /// <summary>A price gap as a row.</summary>
    public MoneyRow RowOf(MarketGap gap)
    {
        ArgumentNullException.ThrowIfNull(gap);
        return new MoneyRow(
            gap.Name,
            gap.Detail,
            gap.Path,
            gap.ImageKey,
            text[gap.IsTrade ? "TradeHow" : "DifferenceHow", gap.LowMarketplace, gap.LowPrice, gap.HighMarketplace, gap.HighPrice].Value,
            gap.IsTrade ? gap.Gap : text["SaveAmount", gap.Gap].Value,
            gap.IsTrade);
    }
}
