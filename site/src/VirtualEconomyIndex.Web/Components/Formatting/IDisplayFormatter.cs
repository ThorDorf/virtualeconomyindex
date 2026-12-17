namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// Formats every price, percentage and number shown on a page, so all pages agree (design document section 5).
/// Results never depend on the current culture or on the clock, and no method returns an empty string.
/// </summary>
public interface IDisplayFormatter
{
    /// <summary>A price such as <c>$31.20</c>; <c>null</c> gives the em dash.</summary>
    string FormatPrice(decimal? amount, string currencyCode = "USD");

    /// <summary>A price that is compact (<c>$1.2M</c>) from 100,000 upwards.</summary>
    string FormatCompactPrice(decimal amount, string currencyCode = "USD");

    /// <summary>Two prices joined by an en dash without spaces.</summary>
    string FormatPriceRange(decimal low, decimal high, string currencyCode = "USD");

    /// <summary>An amount of change with an explicit sign, such as <c>+$4.20</c>.</summary>
    string FormatSignedAmount(decimal amount, string currencyCode = "USD");

    /// <summary>A percentage change with an explicit sign, such as <c>+4.1%</c>; <c>null</c> gives the em dash.</summary>
    string FormatChangePercent(decimal? changePercent);

    /// <summary>A share or odds percentage without a sign, such as <c>0.26%</c>.</summary>
    string FormatSharePercent(decimal percent);

    /// <summary>A count of listings or units, compact or full depending on <paramref name="context"/>.</summary>
    string FormatCount(long count, CountContext context);

    /// <summary>A market value such as <c>$4.21B</c>.</summary>
    string FormatMarketValue(decimal amount, string currencyCode = "USD");

    /// <summary>An index value with two decimals, such as <c>1,042.37</c>.</summary>
    string FormatIndexValue(decimal value);

    /// <summary>A wear value with up to six decimals, at least two, such as <c>0.070312</c>.</summary>
    string FormatFloatValue(decimal value);

    /// <summary>An amount for a <c>value</c> attribute: invariant, point decimal, no separators.</summary>
    string FormatInvariantAmount(decimal amount);
}
