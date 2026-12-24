using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

/// <summary>What the seller of the opening item keeps.</summary>
internal sealed class SteamFeeHighlight(
    ToolCards cards,
    IItemPageQuery itemPageQuery,
    IOptions<SteamMarketFeeOptions> feeOptions,
    IDisplayFormatter formatter,
    IStringLocalizer<SteamFeeCalculatorModel> text) : IToolHighlight
{
    public string ToolSlug => SteamFeeCalculatorModel.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.FindAsync(gameSlug, cards.GetExampleItem(gameSlug, ToolSlug), cancellationToken);
        if (item?.DefaultVariant()?.ReferencePrice is not { } price)
        {
            return null;
        }

        var rates = feeOptions.Value.ToRates();
        var cents = CentRounding.RoundHalfUp(Math.Min(price.Amount, feeOptions.Value.MaximumBuyerPriceDollars) * 100m);
        if (cents < SteamMarketFeeCalculator.MinimumBuyerPriceCents(rates))
        {
            return null;
        }

        var split = SteamMarketFeeCalculator.FromBuyerPrice(cents, rates);
        return new ToolHighlight(text["CardAnswer", formatter.FormatPrice(split.BuyerPaysCents / 100m)].Value, formatter.FormatPrice(split.SellerReceivesCents / 100m));
    }
}
