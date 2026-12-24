using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// Formats every price, percentage and number shown on a page, so all pages agree (design document section 5).
/// Results never depend on the current culture or on the clock (relative time receives "now" as an argument), and
/// no method returns an empty string. A currency code of <c>null</c> means the currency of the page: the own currency of
/// the game the page belongs to when its prices are in that, otherwise United States dollars (decision URL-3).
/// </summary>
public interface IDisplayFormatter
{
    /// <summary>The code of the game's own currency when the prices of the page are in it; null for United States dollars.</summary>
    string? GameCurrencyCode { get; }

    /// <summary>False on the pages of a game whose prices are in its own currency: the currency selector must leave them as they are.</summary>
    bool PricesAreConvertible { get; }

    /// <summary>How the line on a stage prints a price in the currency of the page.</summary>
    StageNumberFormat PageNumberFormat { get; }

    /// <summary>A price such as <c>$31.20</c>; <c>null</c> gives the em dash.</summary>
    string FormatPrice(decimal? amount, string? currencyCode = null);

    /// <summary>A price that is compact (<c>$1.2M</c>) from 100,000 upwards.</summary>
    string FormatCompactPrice(decimal amount, string? currencyCode = null);

    /// <summary>Two prices joined by an en dash without spaces.</summary>
    string FormatPriceRange(decimal low, decimal high, string? currencyCode = null);

    /// <summary>An amount of change with an explicit sign, such as <c>+$4.20</c>.</summary>
    string FormatSignedAmount(decimal amount, string? currencyCode = null);

    /// <summary>A percentage change with an explicit sign, such as <c>+4.1%</c>; <c>null</c> gives the em dash.</summary>
    string FormatChangePercent(decimal? changePercent);

    /// <summary>A share or odds percentage without a sign, such as <c>0.26%</c>.</summary>
    string FormatSharePercent(decimal percent);

    /// <summary>A count of listings or units, compact or full depending on <paramref name="context"/>.</summary>
    string FormatCount(long count, CountContext context);

    /// <summary>A market value such as <c>$4.21B</c>.</summary>
    string FormatMarketValue(decimal amount, string? currencyCode = null);

    /// <summary>An index value with two decimals, such as <c>1,042.37</c>.</summary>
    string FormatIndexValue(decimal value);

    /// <summary>A wear value with up to six decimals, at least two, such as <c>0.070312</c>.</summary>
    string FormatFloatValue(decimal value);

    /// <summary>An amount for a <c>value</c> attribute: invariant, point decimal, no separators.</summary>
    string FormatInvariantAmount(decimal amount);

    /// <summary>A date such as <c>16 Dec 2026</c>, in Coordinated Universal Time.</summary>
    string FormatDate(DateTimeOffset value);

    /// <summary>A date and time such as <c>16 Dec 2026, 14:05 UTC</c>, for tooltips and data tables.</summary>
    string FormatDateTime(DateTimeOffset value);

    /// <summary>A chart axis date such as <c>16 Dec</c>.</summary>
    string FormatAxisDate(DateTimeOffset value);

    /// <summary>A chart axis month for year ranges, such as <c>Dec 2026</c>.</summary>
    string FormatAxisMonth(DateTimeOffset value);

    /// <summary>An ISO 8601 instant such as <c>2026-12-16T14:05:00Z</c>, for <c>datetime</c> attributes.</summary>
    string FormatIsoDateTime(DateTimeOffset value);

    /// <summary>
    /// The age of <paramref name="value"/> at <paramref name="now"/> in words (section 5.4): <c>just now</c>,
    /// <c>4 minutes ago</c>, <c>3 hours ago</c>, <c>2 days ago</c>, and the date from 7 days; a future value prints the date.
    /// </summary>
    string FormatRelativeTime(DateTimeOffset value, DateTimeOffset now);

    /// <summary>The direction of a change, decided after rounding to one decimal (section 5.6).</summary>
    ChangeDirection GetChangeDirection(decimal? changePercent);

    /// <summary>The em dash with the hidden words "No data" (section 5.5); the only way to print a missing value.</summary>
    IHtmlContent MissingValueHtml();

    /// <summary>How old an observation is, by the <c>Freshness</c> configuration thresholds.</summary>
    FreshnessLevel GetFreshnessLevel(DateTimeOffset observedAt, DateTimeOffset now);
}
