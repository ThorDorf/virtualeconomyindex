using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>Turns what a page shows into the items of its share card.</summary>
public static class ShareCardTiles
{
    private const decimal WholeAmountsFrom = 1000m;

    /// <summary>An item with its price.</summary>
    public static PageShareCardTile Priced(this IDisplayFormatter formatter, string? imageKey, decimal? price, string? currencyCode = null)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return new PageShareCardTile(imageKey, price is { } amount ? formatter.FormatCardPrice(amount, currencyCode) : null);
    }

    /// <summary>The price as a picture prints it: without cents from 1,000, and as "1.4B gp" where the whole number is too long to be large.</summary>
    public static string FormatCardPrice(this IDisplayFormatter formatter, decimal price, string? currencyCode = null)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        var text = formatter.FormatCompactPrice(price >= WholeAmountsFrom ? decimal.Round(price) : price, currencyCode);

        // "$5,472" and "800M gp" instead of "$5,472.00" and "800.0M gp".
        return price < WholeAmountsFrom ? text : text.Replace(".00", string.Empty, StringComparison.Ordinal).Replace(".0", string.Empty, StringComparison.Ordinal);
    }

    /// <summary>An item with its change in whole percent and an arrow.</summary>
    public static PageShareCardTile Moved(string? imageKey, decimal changePercent) =>
        new(imageKey, ChangeText(Math.Abs(changePercent)), changePercent > 0m);

    public static IEnumerable<PageShareCardTile> Priced(this IDisplayFormatter formatter, IEnumerable<ItemGridEntry> entries) =>
        entries.Select(entry => formatter.Priced(entry.ImageKey, entry.Price, entry.CurrencyCode));

    private static string ChangeText(decimal percent) =>
        percent.ToString(percent < 10m ? "0.0" : "#,##0", CultureInfo.InvariantCulture) + "%";
}
