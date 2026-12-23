using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ShareBars;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>
/// What a seller keeps of an example sale, and the way to the profit calculator with this marketplace as the place to sell (task
/// WEB-037); before the text, beside the fees.
/// </summary>
public sealed class CalculatorSection(
    ToolCatalogue tools,
    IDisplayFormatter formatter,
    IOptions<MarketplaceProfileOptions> profileOptions,
    IOptions<SteamMarketFeeOptions> steamFeeOptions,
    IStringLocalizer<CalculatorSection> text) : IPageSection<MarketplaceProfileContext>
{
    /// <summary>The parameter of the calculator that names the marketplace to sell on.</summary>
    private const string SellParameter = "sell";

    private const decimal CentsPerDollar = 100m;

    private const decimal Hundred = 100m;

    private const string CalculatorGameSlug = "cs2";

    public int Order => 450;

    public string PartialPath => "~/Pages/Marketplaces/ProfileSections/_Calculator.cshtml";

    public ValueTask<object?> BuildModelAsync(MarketplaceProfileContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var marketplace = context.Marketplace.Marketplace;
        // The fees hold while no price is current, so only a marketplace whose prices are all of other games is left out.
        var coverage = context.Marketplace.CoverageByGame;
        var sellsGame = coverage.Count == 0 || coverage.Any(game => game.GameSlug == CalculatorGameSlug);
        return ValueTask.FromResult<object?>(sellsGame && tools.Find(CalculatorGameSlug, ProfitCalculatorModel.Slug) is { } calculator
            ? new CalculatorModel(
                text["Title", marketplace.Name].Value,
                text["Text"].Value,
                $"{ToolsDiscoveryPaths.ToolPagePath(calculator)}?{SellParameter}={Uri.EscapeDataString(marketplace.Slug)}",
                SaleOf(context.Marketplace))
            : null);
    }

    private SaleExample? SaleOf(MarketplacePageReadModel page)
    {
        if (!page.Fees.IsConfirmed || page.Fees.Schedule.SellerFeePercent is null)
        {
            return null;
        }

        var priceCents = profileOptions.Value.SaleExamplePriceCents;
        var schedule = page.Fees.Schedule;
        var result = MarketplaceProfitCalculator.Calculate(new MarketplaceProfitInput(
            priceCents, priceCents, schedule, schedule, IncludeWithdrawal: true, Quantity: 1, steamFeeOptions.Value.ToRates()));
        return new SaleExample(
            text["SaleHeading", PriceOf(priceCents), PriceOf(result.ProceedsCents)].Value,
            [
                BarOf(text["SaleKept"].Value, result.ProceedsCents),
                BarOf(text["SaleFee", page.Marketplace.Name].Value, priceCents - result.ProceedsCents),
            ],
            result.ProceedsAreSteamWalletBalance ? text["SaleWallet"].Value
                : schedule.WithdrawalFeePercent is not null ? null
                : page.Fees.Notes.Withdrawal is { } withdrawal ? text["SaleWithdrawal", withdrawal].Value
                : text["SaleWithdrawalUnknown"].Value,
            profileOptions.Value.StageHue(page.Marketplace.Slug));

        ShareBar BarOf(string part, long cents) => new(part, (decimal)cents / priceCents * Hundred, PriceOf(cents));
    }

    private string PriceOf(long cents) => formatter.FormatPrice(cents / CentsPerDollar);
}
