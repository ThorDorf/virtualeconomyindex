namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>What tiles and cards print, built on the display formatter.</summary>
public static class DisplayFormatterExtensions
{
    /// <summary>A price of more characters does not fit a narrow tile.</summary>
    private const int LongPriceLength = 11;

    /// <summary>The price for a tile or a card: one of many digits, such as "149,999,997 gp", becomes "150.0M gp". The page of the item prints it in full.</summary>
    public static string FormatShortPrice(this IDisplayFormatter formatter, decimal price)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return formatter.FormatPrice(price) is { Length: <= LongPriceLength } text ? text : formatter.FormatCompactPrice(price);
    }
}
