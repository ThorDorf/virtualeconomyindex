namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>The values the CurrencySelector markup is written from; every value is resolved by <see cref="CurrencySelectorViewComponent"/>.</summary>
/// <param name="TriggerLabel">The visually hidden name of the menu trigger, read before the code.</param>
/// <param name="CurrentCode">The code shown in the trigger.</param>
/// <param name="Items">One button per currency, in menu order.</param>
/// <param name="ConversionNote">The sentence <c>currency.js</c> copies below the first converted price.</param>
public sealed record CurrencySelectorViewModel(
    string TriggerLabel,
    string CurrentCode,
    IReadOnlyList<CurrencySelectorItem> Items,
    string ConversionNote);
