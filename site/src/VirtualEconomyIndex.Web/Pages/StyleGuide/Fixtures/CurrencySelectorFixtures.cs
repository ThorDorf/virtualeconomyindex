using VirtualEconomyIndex.Web.Components.CurrencySelector;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the CurrencySelector style guide entry (convention C5 of the DES task file).</summary>
public static class CurrencySelectorFixtures
{
    /// <summary>One printed price of the converted case: the dollar amount and the dollar text the server writes.</summary>
    /// <param name="Amount">The amount in United States dollars, written to <c>value</c> and <c>data-currency-amount</c>.</param>
    /// <param name="Text">The dollar text printed in the element.</param>
    public sealed record CurrencySelectorPrice(string Amount, string Text);

    /// <summary>The currencies offered in every case, in menu order.</summary>
    public static IReadOnlyList<CurrencySelectorEntry> Currencies { get; } =
    [
        new("USD", "US dollar"),
        new("EUR", "Euro"),
        new("GBP", "Pound sterling"),
        new("PLN", "Polish złoty"),
        new("DKK", "Danish krone"),
        new("SEK", "Swedish krona"),
        new("NOK", "Norwegian krone"),
        new("CHF", "Swiss franc"),
        new("CAD", "Canadian dollar"),
        new("AUD", "Australian dollar"),
        new("BRL", "Brazilian real"),
        new("TRY", "Turkish lira"),
        new("CNY", "Chinese yuan"),
    ];

    /// <summary>The two prices of the converted case: a price with cents and a price with a thousands separator.</summary>
    public static IReadOnlyList<CurrencySelectorPrice> Prices { get; } =
    [
        new("31.20", "$31.20"),
        new("1204.50", "$1,204.50"),
    ];
}
