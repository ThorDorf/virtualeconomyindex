using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.PriceDisplay;

/// <summary>The values the PriceDisplay markup is written from; every value is resolved by <see cref="PriceDisplayViewComponent"/>.</summary>
/// <param name="SizeClass">The lower-case size modifier.</param>
/// <param name="InvariantAmount">The amount for <c>value</c> and <c>data-currency-amount</c>, or null when the amount is missing.</param>
/// <param name="PriceText">The formatted price, or null when the amount is missing.</param>
/// <param name="MissingValue">The em dash with its hidden words, printed when the amount is missing.</param>
/// <param name="Title">The <c>title</c> of the value: "{Source}, {date and time}", or null.</param>
/// <param name="StaleObservedAt">The observation time when it is at the stale level, otherwise null.</param>
/// <param name="ChangeText">The signed percentage, or null when there is no change.</param>
/// <param name="ChangeClass">The lower-case direction modifier of the change, or null.</param>
/// <param name="ChangeIcon">The arrow icon of the change, or null for neutral.</param>
/// <param name="IsConvertible">False for a price in a game's own currency, which the currency selector leaves as it is.</param>
/// <param name="ChangeWindowText">The hidden text " in {window}", or null.</param>
/// <param name="TradeUnitText">The price in the item the players of the game pay with, such as "5.1 keys", or null.</param>
public sealed record PriceDisplayViewModel(
    string SizeClass,
    string? InvariantAmount,
    string? PriceText,
    IHtmlContent MissingValue,
    string? Title,
    DateTimeOffset? StaleObservedAt,
    string? ChangeText,
    string? ChangeClass,
    string? ChangeIcon,
    string? ChangeWindowText,
    bool IsConvertible = true,
    string? TradeUnitText = null)
{
    /// <summary>The attribute <c>currency.js</c> converts by; empty for a price in a game's own currency. Razor prints a data attribute even when it is null.</summary>
    public IHtmlContent ConversionAttribute => IsConvertible && InvariantAmount is not null
        ? new HtmlString("data-currency-amount=\"" + InvariantAmount + "\"")
        : HtmlString.Empty;

    /// <summary><c>stale</c> when the observation is at the stale level, otherwise null (no attribute).</summary>
    public string? State => StaleObservedAt is null ? null : "stale";
}
