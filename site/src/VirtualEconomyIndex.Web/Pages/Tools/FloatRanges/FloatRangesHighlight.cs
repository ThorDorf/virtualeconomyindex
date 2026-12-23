using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

/// <summary>The prices of the opening skin in its best and its worst exterior.</summary>
internal sealed class FloatRangesHighlight(
    ToolCards cards,
    IItemPageQuery itemPageQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<FloatRangesModel> text) : IToolHighlight
{
    public string ToolSlug => FloatRangesModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (await itemPageQuery.FindAsync(gameSlug, cards.GetExampleItem(gameSlug, ToolSlug), cancellationToken) is not { } item)
        {
            return null;
        }

        var prices = Enum.GetValues<WearBand>()
            .Select(band => (Band: band, Price: FloatRangesModel.PriceOf(item, band)?.Amount))
            .Where(entry => entry.Price is not null)
            .ToList();
        return prices.Count < 2
            ? null
            : new ToolHighlight(
                text["CardAnswer", Label(prices[0].Band), Label(prices[^1].Band)].Value,
                text["CardPrices", formatter.FormatPrice(prices[0].Price), formatter.FormatPrice(prices[^1].Price)].Value);

        static string Label(WearBand band) => ExteriorFloatBands.GetLabel((Exterior)(int)band);
    }
}
