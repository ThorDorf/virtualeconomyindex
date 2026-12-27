using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.ImportedHistory;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>
/// Section 6 of the item page and the variant page (task WEB-021): the daily reference closes of the selected variant.
/// Only the free ranges reach this section (the page answers 404 for the others), and the history is clipped to a year, so
/// locked data is never in the page (decision MON-1).
/// </summary>
public sealed class PriceHistorySection(
    IPriceHistoryQuery priceHistoryQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<PriceHistorySection> text,
    IOptions<ItemPriceHistoryOptions> options,
    ImportedHistoryRules importedHistory,
    TimeProvider timeProvider) : IPageSection<ItemPageContext>
{
    public int Order => 1340;

    public string PartialPath => "~/Pages/Items/PriceHistory/_PriceHistory.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var variant = context.SelectedVariant;
        if (variant is null || !ItemHistoryRanges.TryGetDays(context.Range, options.Value.MaximumDays, out var days))
        {
            return null;
        }

        var item = context.Item;
        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var history = await priceHistoryQuery.GetAsync(
            variant.Identifier,
            marketplaceIdentifier: null,
            window.FromUtc,
            window.ToUtc,
            PriceHistoryGranularity.Daily,
            cancellationToken);

        var points = (history?.Points ?? [])
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward, point.IsImported))
            .Where(point => point.Date >= window.FirstDay)
            .OrderBy(point => point.Date)
            .ToList();
        if (variant.LowestPrice is not null)
        {
            // The close of today is hours old: the page says one price, and the line and its change end there.
            points = [.. IndexPageBodyBuilder.EndAtCurrentValue(points, variant.ReferencePrice?.Amount, variant.ReferencePrice?.ObservedAtUtc)];
        }

        var summary = string.Empty;
        if (points.Count >= SvgChartRenderer.MinimumPoints)
        {
            var subject = item.Variants.Count > 1 ? text["SubjectWithVariant", item.Item.Name, variant.Label].Value : item.Item.Name;
            summary = text["Summary", subject, FormatDate(points[0].Date), FormatDate(points[^1].Date)].Value;
        }

        var changeOfDay = variant.LowestPrice is null ? null : variant.ChangePercent24Hours;
        var lastDay = await LastDayPrices.ReadAsync(
            priceHistoryQuery, context.Range, variant.Identifier, changeOfDay, variant.ReferencePrice?.Amount, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var firstDay = await priceHistoryQuery.GetFirstDayAsync(variant.Identifier, cancellationToken);
        var reachDays = ItemHistoryRanges.ReachDays(firstDay, window);
        var allowedMissingDays = options.Value.AllowedMissingDays;
        return new PriceHistoryModel(
            text["Title"].Value,
            points,
            summary,
            context.Range,
            ItemHistoryRanges.Months(reachDays, allowedMissingDays),
            ItemHistoryRanges.Offered(reachDays, allowedMissingDays, LastDayPrices.HasMoved(changeOfDay)),
            ImportedText(points, item.Game.Slug),
            importedHistory.CreditOf(item.Game.Slug),
            lastDay);
    }

    /// <summary>The item route of the chart series endpoint for one variant and range; the default range is the bare address.</summary>
    public static string SeriesUrl(string gameSlug, string itemSlug, string variantSlug, ChartRange range)
    {
        var path = ChartSeriesEndpointModule.ItemRoute
            .Replace("{gameSlug:game}", gameSlug, StringComparison.Ordinal)
            .Replace("{itemSlug}", itemSlug, StringComparison.Ordinal)
            .Replace("{variantSlug}", variantSlug, StringComparison.Ordinal);
        return range == ChartRangeLinks.Default
            ? path
            : path + "?" + ChartSeriesRange.QueryParameterName + "=" + ChartRangeLinks.Value(range);
    }

    private string? ImportedText(List<ChartPoint> points, string gameSlug)
    {
        if (points.FindLast(point => point.Imported) is not { } lastImported)
        {
            return null;
        }

        var source = text["ImportedSource." + gameSlug];
        return text[importedHistory.CreditOf(gameSlug) is null ? "ImportedDays" : "ImportedDaysWithLink", FormatDate(lastImported.Date.AddDays(1)), source.ResourceNotFound ? text["ImportedSource"].Value : source.Value].Value;
    }

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
