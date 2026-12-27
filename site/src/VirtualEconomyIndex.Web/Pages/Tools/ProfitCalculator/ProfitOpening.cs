using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>An item with a trade that leaves something after every known fee.</summary>
internal sealed record ProfitOpeningTrade(ItemPageReadModel Item, ProfitTrade Trade, long ProfitCents);

/// <summary>
/// The trade the calculator opens with, and its card shows: that of the example item while it leaves something, otherwise that of
/// the first item of the Markets page that does. A calculator that opens with a loss says that trading never pays.
/// </summary>
public sealed class ProfitOpening(ToolCards cards, IItemPageQuery itemPageQuery, ProfitTrades trades, MarketsReader marketsReader)
{
    /// <summary>Null while no trade leaves anything.</summary>
    internal async Task<ProfitOpeningTrade?> FindAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (await FindForAsync(cards.GetExampleItem(gameSlug, ProfitCalculatorModel.Slug)) is { } example)
        {
            return example;
        }

        var gaps = (await marketsReader.ReadAsync(gameSlug, cancellationToken))?.Trades ?? [];
        foreach (var itemSlug in gaps.Select(gap => gap.ItemSlug).Distinct(StringComparer.Ordinal))
        {
            if (await FindForAsync(itemSlug) is { } opening)
            {
                return opening;
            }
        }

        return null;

        async Task<ProfitOpeningTrade?> FindForAsync(string? itemSlug)
        {
            var item = await itemPageQuery.FindAsync(gameSlug, itemSlug, cancellationToken);
            if (item?.DefaultVariant() is not { } variant
                || await trades.FindAsync(gameSlug, variant, null, null, cancellationToken) is not { } trade
                || !ProfitTrades.IsBuyerFeeKnown(trade.Buy.Fee)
                || !ProfitTrades.IsSellerFeeKnown(trade.Sell.Fee))
            {
                return null;
            }

            var profitCents = trades.Calculate(trade.Buy.Cents, trade.Sell.Cents, trade.Buy.Fee, trade.Sell.Fee).ProfitCents;
            return profitCents > 0 ? new ProfitOpeningTrade(item, trade, profitCents) : null;
        }
    }
}
