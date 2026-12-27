using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.StageGraph;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>The last 24 hours of a price, for a visitor who comes from a list of what moved today.</summary>
/// <param name="ChangePercent">The change that list prints.</param>
/// <param name="Hours">The price of every hour, the last one being the current price; null when the first hours are unknown.</param>
public sealed record LastDayPrices(decimal ChangePercent, HourlyPrices? Hours)
{
    private const int HoursPerDay = 24;

    /// <summary>A smaller change is printed as zero, which says nothing.</summary>
    private const decimal SmallestChangePercent = 0.05m;

    /// <summary>True when the price moved in the last 24 hours.</summary>
    public static bool HasMoved(decimal? changePercent) => changePercent is { } change && Math.Abs(change) >= SmallestChangePercent;

    /// <summary>The last day of a variant, or null when another range is asked for or the price did not move.</summary>
    public static async Task<LastDayPrices?> ReadAsync(
        IPriceHistoryQuery query, ChartRange range, int variantIdentifier, decimal? changePercent, decimal? currentPrice, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (range != ChartRange.OneDay || !HasMoved(changePercent) || currentPrice is not { } price)
        {
            return null;
        }

        var history = await query.GetAsync(variantIdentifier, marketplaceIdentifier: null, nowUtc.AddHours(-HoursPerDay), nowUtc, PriceHistoryGranularity.Hourly, cancellationToken);

        // Hours before the first price are left out by the query, and fewer hours than a day would draw another period.
        if (history?.Points is not { Count: > HoursPerDay } points)
        {
            return new LastDayPrices(changePercent!.Value, null);
        }

        return new LastDayPrices(changePercent!.Value, new HourlyPrices(points[0].PeriodStartUtc, [.. points.SkipLast(1).Select(point => point.Close), price]));
    }
}
