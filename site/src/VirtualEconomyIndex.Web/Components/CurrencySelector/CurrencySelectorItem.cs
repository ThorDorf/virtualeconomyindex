namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>One button of the currency menu.</summary>
/// <param name="Code">The currency code, written to <c>data-currency</c>.</param>
/// <param name="Name">The visible currency name.</param>
/// <param name="IsCurrent">Whether the button starts as the pressed one (<c>aria-pressed="true"</c>).</param>
public sealed record CurrencySelectorItem(string Code, string Name, bool IsCurrent);
