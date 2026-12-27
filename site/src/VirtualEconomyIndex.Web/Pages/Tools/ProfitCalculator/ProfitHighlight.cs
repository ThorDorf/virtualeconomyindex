using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>The trade the calculator opens with; none while no trade leaves anything after known fees.</summary>
internal sealed class ProfitHighlight(ProfitOpening opening, IDisplayFormatter formatter, IStringLocalizer<ProfitCalculatorModel> text) : IToolHighlight
{
    public string ToolSlug => ProfitCalculatorModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
        await opening.FindAsync(gameSlug, cancellationToken) is { } found
            ? new ToolHighlight(text["CardAnswer", found.Trade.Buy.Fee.Name, found.Trade.Sell.Fee.Name].Value, formatter.FormatSignedAmount(found.ProfitCents / 100m))
            {
                ImageKey = found.Item.Item.ImageSourceUrl,
            }
            : null;
}
