using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>The way to the profit calculator with this marketplace as the place to sell (task WEB-037); before the text, beside the fees.</summary>
public sealed class CalculatorSection(ToolCatalogue tools, IStringLocalizer<CalculatorSection> text) : IPageSection<MarketplaceProfileContext>
{
    /// <summary>The parameter of the calculator that names the marketplace to sell on.</summary>
    private const string SellParameter = "sell";

    private const string CalculatorGameSlug = "cs2";

    public int Order => 450;

    public string PartialPath => "~/Pages/Marketplaces/ProfileSections/_Calculator.cshtml";

    public ValueTask<object?> BuildModelAsync(MarketplaceProfileContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var marketplace = context.Marketplace.Marketplace;
        var hasPrices = context.Marketplace.CoverageByGame.Any(game => game.GameSlug == CalculatorGameSlug && game.PricedVariantCount > 0);
        return ValueTask.FromResult<object?>(hasPrices && tools.Find(CalculatorGameSlug, ProfitCalculatorModel.Slug) is { } calculator
            ? new CalculatorModel(
                text["Title", marketplace.Name].Value,
                text["Text"].Value,
                $"{ToolsDiscoveryPaths.ToolPagePath(calculator)}?{SellParameter}={Uri.EscapeDataString(marketplace.Slug)}")
            : null);
    }
}
