using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>
/// The header menu that converts every printed dollar amount on the client (design document section 4.6). The HTML
/// always holds United States dollars (decision URL-3) and the server never reads the <c>display-currency</c> cookie
/// (decision HOST-2); <c>currency.js</c> does the conversion.
/// </summary>
public sealed class CurrencySelectorViewComponent : ViewComponent
{
    private const string NameKeyPrefix = "Currency";

    private readonly IStringLocalizer<CurrencySelectorViewComponent> localizer;
    private readonly CurrencySelectorOptions options;

    public CurrencySelectorViewComponent(
        IStringLocalizer<CurrencySelectorViewComponent> localizer,
        IOptions<CurrencySelectorOptions> options)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    /// <summary>Builds the menu.</summary>
    /// <param name="currencies">The currencies to offer, in menu order; <c>null</c> uses <c>CurrencySelector:CurrencyCodes</c> with the names from the resources.</param>
    /// <param name="current">The code shown in the trigger and pressed; a code that is not offered is treated as <c>USD</c>.</param>
    public IViewComponentResult Invoke(IReadOnlyList<CurrencySelectorEntry>? currencies = null, string current = CurrencySelectorOptions.BaseCurrencyCode)
    {
        var entries = currencies ?? options.CurrencyCodes.Select(code => new CurrencySelectorEntry(code, NameOf(code))).ToList();
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            ArgumentException.ThrowIfNullOrWhiteSpace(entry.Code);
            ArgumentException.ThrowIfNullOrWhiteSpace(entry.Name);
        }

        var currentCode = entries.Any(entry => string.Equals(entry.Code, current, StringComparison.Ordinal))
            ? current
            : CurrencySelectorOptions.BaseCurrencyCode;
        var items = entries
            .Select(entry => new CurrencySelectorItem(entry.Code, entry.Name, string.Equals(entry.Code, currentCode, StringComparison.Ordinal)))
            .ToList();

        var model = new CurrencySelectorViewModel(
            localizer["TriggerLabel"].Value,
            currentCode,
            items,
            localizer["ConversionNote"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/CurrencySelector/Default.cshtml", model);
    }

    private string NameOf(string code)
    {
        var name = localizer[NameKeyPrefix + code];
        return name.ResourceNotFound ? code : name.Value;
    }
}
