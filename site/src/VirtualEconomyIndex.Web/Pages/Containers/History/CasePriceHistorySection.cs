using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.History;

/// <summary>
/// "Price history" of the case (task WEB-029 step 1): the daily reference closes. The stage of the page draws the line; the
/// section holds the same closes as a table. The history is clipped to the longest public range (decision MON-1).
/// </summary>
public sealed class CasePriceHistorySection(
    IPriceHistoryQuery priceHistoryQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<CasePriceHistorySection> text,
    IOptions<ItemPriceHistoryOptions> options,
    TimeProvider timeProvider) : IPageSection<CasePageContext>
{
    public int Order => 1340;

    public string PartialPath => "~/Pages/Items/PriceHistory/_PriceHistory.cshtml";

    public async ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Comparison is not { } comparison || !ItemHistoryRanges.TryGetDays(context.Range, options.Value.MaximumDays, out var days))
        {
            return null;
        }

        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var history = await priceHistoryQuery.GetAsync(
            comparison.VariantIdentifier,
            marketplaceIdentifier: null,
            window.FromUtc,
            window.ToUtc,
            PriceHistoryGranularity.Daily,
            cancellationToken);

        var points = (history?.Points ?? [])
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward))
            .Where(point => point.Date >= window.FirstDay)
            .OrderBy(point => point.Date)
            .ToList();
        if (comparison.Rows.Count > 0)
        {
            // The close of today is hours old: the page says one price, and the line and its change end there.
            var price = context.Container.ReferencePrice;
            points = [.. IndexPageBodyBuilder.EndAtCurrentValue(points, price?.Amount, price?.ObservedAtUtc)];
        }

        if (points.Count < SvgChartRenderer.MinimumPoints)
        {
            return null;
        }

        var summary = text["Summary", context.Container.Container.Name, FormatDate(points[0].Date), FormatDate(points[^1].Date)].Value;
        var changeOfDay = comparison.Rows.Count > 0 ? context.ChangePercent24Hours : null;
        var lastDay = await LastDayPrices.ReadAsync(
            priceHistoryQuery, context.Range, comparison.VariantIdentifier, changeOfDay, context.Container.ReferencePrice?.Amount, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var firstDay = await priceHistoryQuery.GetFirstDayAsync(comparison.VariantIdentifier, cancellationToken);
        var reachDays = ItemHistoryRanges.ReachDays(firstDay, window);
        var allowedMissingDays = options.Value.AllowedMissingDays;
        return new PriceHistoryModel(
            text["Title"].Value,
            points,
            summary,
            context.Range,
            ItemHistoryRanges.Months(reachDays, allowedMissingDays),
            ItemHistoryRanges.Offered(reachDays, allowedMissingDays, LastDayPrices.HasMoved(changeOfDay)),
            LastDay: lastDay);
    }

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
