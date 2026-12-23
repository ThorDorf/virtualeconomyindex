using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>The best trade of the opening item; none while one of its fees is unknown.</summary>
internal sealed class ProfitHighlight(
    ToolCards cards,
    IItemPageQuery itemPageQuery,
    ProfitTrades trades,
    IDisplayFormatter formatter,
    IStringLocalizer<ProfitCalculatorModel> text) : IToolHighlight
{
    public string ToolSlug => ProfitCalculatorModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.FindAsync(gameSlug, cards.GetExampleItem(gameSlug, ToolSlug), cancellationToken);
        if (item?.DefaultVariant() is not { } variant
            || await trades.FindAsync(gameSlug, variant, null, null, cancellationToken) is not { } trade
            || !ProfitTrades.IsBuyerFeeKnown(trade.Buy.Fee)
            || !ProfitTrades.IsSellerFeeKnown(trade.Sell.Fee))
        {
            return null;
        }

        var result = trades.Calculate(trade.Buy.Cents, trade.Sell.Cents, trade.Buy.Fee, trade.Sell.Fee);
        return new ToolHighlight(text["CardAnswer", trade.Buy.Fee.Name, trade.Sell.Fee.Name].Value, formatter.FormatSignedAmount(result.ProfitCents / 100m));
    }
}
