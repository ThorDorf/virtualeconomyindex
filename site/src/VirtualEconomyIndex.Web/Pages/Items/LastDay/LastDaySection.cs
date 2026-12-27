using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.StageGraph;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.LastDay;

/// <summary>The price in each of the last 24 hours and how many were traded, for a game whose exchange publishes both by the hour.</summary>
public sealed class LastDaySection(
    IPriceHistoryQuery priceHistoryQuery,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IOptions<LastDayOptions> options,
    TimeProvider timeProvider) : IPageSection<ItemPageContext>
{
    private const int HoursShown = 24;
    private const int HoursBetweenTimes = 6;

    /// <summary>A time this close to an edge would be cut off on a phone.</summary>
    private const int HoursWithoutTime = 2;

    /// <summary>Right below the first screen: whoever looks up a price of today asks next where it is going.</summary>
    public int Order => 305;

    public string PartialPath => "~/Pages/Items/LastDay/_LastDay.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        // While the graph at the top shows the 24 hours, this one would repeat it.
        if (context.Range == ChartRange.OneDay
            || !options.Value.Games.Contains(item.Game.Slug)
            || context.SelectedVariant is not { LowestPrice: not null, ReferencePrice.Amount: > 0m and var price } variant)
        {
            return null;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var history = await priceHistoryQuery.GetAsync(variant.Identifier, marketplaceIdentifier: null, nowUtc.AddHours(1 - HoursShown), nowUtc, PriceHistoryGranularity.Hourly, cancellationToken);
        var points = history?.Points ?? [];

        // Hours before the first price are left out by the query: fewer points than hours is not a whole day yet.
        if (points.Count < HoursShown || points.Count(point => !point.IsCarriedForward) < options.Value.MinimumPricedHours || points[0].Close <= 0m)
        {
            return null;
        }

        var times = points.Select((point, index) => (point.PeriodStartUtc, Index: index))
            .Where(hour => hour.PeriodStartUtc.Hour % HoursBetweenTimes == 0 && hour.Index >= HoursWithoutTime && hour.Index < HoursShown - 1 - HoursWithoutTime)
            .ToList();

        // The page says one price: the graph ends in the one at the top.
        var prices = points.Select(point => point.Close).ToList();
        prices[^1] = price;
        var traded = context.Comparison?.Rows.Sum(row => (long?)row.SalesCountLast24Hours);
        return new LastDayModel(
            new HourlyPrices(points[0].PeriodStartUtc, prices),
            (price - prices[0]) / prices[0] * 100m,
            traded > 0 ? formatter.FormatCount(traded.Value, CountContext.Tile) : null,
            [.. times.Select(hour => new LastDayTime(hour.PeriodStartUtc.ToString("HH:mm", CultureInfo.InvariantCulture) + (hour == times[^1] ? " UTC" : string.Empty), (hour.Index * 100m / (HoursShown - 1)).ToString("0.##", CultureInfo.InvariantCulture) + "%"))],
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug)),
            formatter.PageNumberFormat);
    }
}
