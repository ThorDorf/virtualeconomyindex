namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// Writes a price as the pages of the site write it, for text made outside a page such as an email. The site's own
/// formatter implements it, so an email and the item page never show one price in two ways.
/// </summary>
public interface IPriceTextFormatter
{
    /// <summary>A price such as <c>$31.20</c> or <c>1,234 gp</c>.</summary>
    string FormatPrice(decimal amount, string currencyCode);

    /// <summary>A change with its sign, such as <c>+4.1%</c>.</summary>
    string FormatChangePercent(decimal changePercent);
}
