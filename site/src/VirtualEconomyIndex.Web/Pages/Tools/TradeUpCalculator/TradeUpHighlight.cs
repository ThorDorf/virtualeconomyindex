using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>The average return of the contract the tool opens with; none when no contract pays off at confirmed prices.</summary>
internal sealed class TradeUpHighlight(
    TradeUpOffers offers,
    IOptions<TradeUpCalculatorOptions> options,
    IOptions<SteamMarketFeeOptions> feeOptions,
    IDisplayFormatter formatter,
    IStringLocalizer<TradeUpCalculatorModel> text) : IToolHighlight
{
    public string ToolSlug => TradeUpCalculatorToolDescriptor.Slug;

    public async Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var settings = new TradeUpOptions(int.MaxValue, options.Value.NormaliseInputFloats, ApplySteamFeeToOutcomes: true, feeOptions.Value.ToRates());
        return await offers.GetGoodMixesAsync(gameSlug, settings, cancellationToken) is [var opening, ..]
            ? new ToolHighlight(text["CardAnswer"].Value, formatter.FormatChangePercent(opening.ReturnPercent))
            : null;
    }
}
