namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>What the cheapest offer saves: a page that prints the typical price above a cheaper offer says why the two differ.</summary>
public static class Saving
{
    /// <summary>How far the cheapest offer lies below the typical price, in whole percent; null when that is less than <paramref name="minimumPercent"/>.</summary>
    public static int? Percent(decimal? typicalPrice, decimal? cheapestPrice, int minimumPercent) =>
        typicalPrice is > 0m and var typical
        && cheapestPrice is { } cheapest
        && (int)Math.Round((1m - (cheapest / typical)) * 100m, MidpointRounding.AwayFromZero) is var percent
        && percent >= minimumPercent
            ? percent
            : null;
}
