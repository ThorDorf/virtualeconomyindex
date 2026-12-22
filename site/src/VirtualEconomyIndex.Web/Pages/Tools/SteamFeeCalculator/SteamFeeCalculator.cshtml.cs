using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

/// <summary><c>/{gameSlug}/tools/steam-fee-calculator/</c>: the exact Steam Market fee in both directions (task TLS-007).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class SteamFeeCalculatorModel(
    ToolPageContext context,
    IDisplayFormatter formatter,
    IOptions<SteamMarketFeeOptions> feeOptions) : ToolPageModel(context)
{
    public const string Slug = "steam-fee-calculator";
    public const string BuyerPaysMode = "buyer-pays";
    public const string SellerReceivesMode = "seller-receives";

    public override string ToolSlug => Slug;

    [BindProperty(SupportsGet = true, Name = "mode")]
    public string? Mode { get; set; }

    [BindProperty(SupportsGet = true, Name = "amount")]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Amount { get; set; }

    [BindProperty(SupportsGet = true, Name = "quantity")]
    public string? Quantity { get; set; }

    public SteamMarketFeeRates Rates { get; } = feeOptions.Value.ToRates();

    /// <summary>The result, or null when an input is wrong.</summary>
    public SteamFeeCalculatorResult? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        Mode ??= BuyerPaysMode;
        Amount ??= "1.00";
        Quantity ??= "1";

        if (Mode is not (BuyerPaysMode or SellerReceivesMode))
        {
            AddFieldError("mode", "ModeInvalid");
        }

        var minimumCents = Mode == SellerReceivesMode ? MoneyAmountParser.MinimumCents : SteamMarketFeeCalculator.MinimumBuyerPriceCents(Rates);
        if (!ToolInputReader.TryReadMoney(Amount, minimumCents, out var amountCents))
        {
            AddFieldError("amount", "AmountInvalid", formatter.FormatPrice(minimumCents / 100m));
        }

        if (!ToolInputReader.TryReadInteger(Quantity, SteamMarketFeeCalculator.MinimumQuantity, SteamMarketFeeCalculator.MaximumQuantity, 1, out var quantity))
        {
            AddFieldError("quantity", "QuantityInvalid");
        }

        if (!HasFieldErrors)
        {
            var perItem = Mode == SellerReceivesMode
                ? SteamMarketFeeCalculator.FromSellerProceeds(amountCents, Rates)
                : SteamMarketFeeCalculator.FromBuyerPrice(amountCents, Rates);
            Result = new SteamFeeCalculatorResult(
                perItem,
                SteamMarketFeeCalculator.Multiply(perItem, quantity),
                quantity,
                Mode == BuyerPaysMode && perItem.BuyerPaysCents < amountCents ? amountCents : null);
        }

        return Page();
    }
}
