using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Features.TradeUnits;

namespace VirtualEconomyIndex.Web.Components.PriceDisplay;

/// <summary>
/// The one component that prints a price (design document section 4.1), with optional change, source and observation
/// time. Amounts are in the currency of the page, United States dollars except for a game with its own (decision URL-3); <c>currency.js</c> converts <c>[data-currency-amount]</c>.
/// Only the change is coloured; the price stays in an ink colour.
/// </summary>
public sealed class PriceDisplayViewComponent : ViewComponent
{
    private readonly IStringLocalizer<PriceDisplayViewComponent> localizer;
    private readonly IDisplayFormatter formatter;
    private readonly IDisplayClock clock;
    private readonly ITradeUnit? tradeUnit;

    public PriceDisplayViewComponent(
        IStringLocalizer<PriceDisplayViewComponent> localizer,
        IDisplayFormatter formatter,
        IDisplayClock clock,
        ITradeUnit? tradeUnit = null)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.tradeUnit = tradeUnit;
    }

    /// <summary>Builds the price.</summary>
    /// <param name="amount">The price in United States dollars; null prints the missing value. Required.</param>
    /// <param name="changePercent">The change in percent over <paramref name="changeWindow"/>; null prints no change.</param>
    /// <param name="changeWindow">The window of the change, read out to screen readers.</param>
    /// <param name="size">The size.</param>
    /// <param name="observedAt">When the price was observed; at the stale level the price is muted and a freshness badge follows it.</param>
    /// <param name="source">Where the price comes from, for the <c>title</c>.</param>
    /// <param name="currencyCode">The own currency of the game on a page with several games; null means the currency of the page.</param>
    public async Task<IViewComponentResult> InvokeAsync(
        decimal? amount,
        decimal? changePercent = null,
        string changeWindow = "24 hours",
        PriceDisplaySize size = PriceDisplaySize.Medium,
        DateTimeOffset? observedAt = null,
        string? source = null,
        string? currencyCode = null)
    {
        var direction = formatter.GetChangeDirection(changePercent);
        var hasChange = changePercent is not null && direction != ChangeDirection.Missing;

        // A tag helper passes a null text on as an empty one.
        var gameCurrencyCode = string.IsNullOrEmpty(currencyCode) ? null : currencyCode;

        string? title = null;
        if (amount is not null && (source is not null || observedAt is not null))
        {
            title = (source, observedAt) switch
            {
                (not null, not null) => source + ", " + formatter.FormatDateTime(observedAt.Value),
                (not null, null) => source,
                _ => formatter.FormatDateTime(observedAt!.Value),
            };
        }

        var isStale = observedAt is not null && formatter.GetFreshnessLevel(observedAt.Value, clock.UtcNow) == FreshnessLevel.Stale;

        // A price in the currency of a game can have twelve digits: small, it is short from a million on and the title has it in full.
        var isShort = gameCurrencyCode is null && size == PriceDisplaySize.Small && !formatter.PricesAreConvertible && amount is { } price && formatter.FormatMarketValue(price) != formatter.FormatPrice(price);
        var model = new PriceDisplayViewModel(
            SizeClass: size.ToString().ToLowerInvariant(),
            InvariantAmount: amount is null ? null : formatter.FormatInvariantAmount(amount.Value),
            PriceText: isShort ? formatter.FormatMarketValue(amount!.Value) : amount is null ? null : formatter.FormatPrice(amount, gameCurrencyCode),
            MissingValue: formatter.MissingValueHtml(),
            Title: isShort ? title is null ? formatter.FormatPrice(amount) : formatter.FormatPrice(amount) + ", " + title : title,
            StaleObservedAt: isStale ? observedAt : null,
            ChangeText: hasChange ? formatter.FormatChangePercent(changePercent) : null,
            ChangeClass: hasChange ? direction.ToString().ToLowerInvariant() : null,
            ChangeIcon: hasChange ? direction switch
            {
                ChangeDirection.Gain => IconNames.ArrowUp,
                ChangeDirection.Loss => IconNames.ArrowDown,
                _ => null,
            } : null,
            ChangeWindowText: hasChange ? localizer["InWindow", changeWindow].Value : null,
            IsConvertible: gameCurrencyCode is null && formatter.PricesAreConvertible,
            TradeUnitText: tradeUnit is null || gameCurrencyCode is not null ? null : await tradeUnit.CountAsync(amount, HttpContext.RequestAborted));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/PriceDisplay/Default.cshtml", model);
    }
}
