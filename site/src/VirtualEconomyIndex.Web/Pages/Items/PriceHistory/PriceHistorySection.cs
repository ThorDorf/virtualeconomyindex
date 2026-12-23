using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.ImportedHistory;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>
/// Section 6 of the item page and the variant page (task WEB-021): the daily reference closes of the selected variant.
/// Only the free ranges reach this section (the page answers 404 for the others), and the history is clipped to the longest
/// public range, so locked data is never in the page (decision MON-1).
/// </summary>
public sealed class PriceHistorySection(
    IPriceHistoryQuery priceHistoryQuery,
    IVariantPageQuery variantPageQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<PriceHistorySection> text,
    IOptions<ChartSeriesOptions> chartSeriesOptions,
    ImportedHistoryRules importedHistory,
    TimeProvider timeProvider) : IPageSection<ItemPageContext>
{
    private static readonly IReadOnlyList<ChartRange> LockedRanges = [ChartRange.OneYear, ChartRange.All];

    public int Order => 1340;

    public string PartialPath => "~/Pages/Items/PriceHistory/_PriceHistory.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var variant = context.SelectedVariant;
        var rangeValue = ChartRangeLinks.Value(context.Range);
        if (variant is null || !ChartSeriesRange.TryGetDays(rangeValue, out var days))
        {
            return null;
        }

        var item = context.Item;
        var window = ChartSeriesWindow.Create(
            timeProvider.GetUtcNow().UtcDateTime,
            Math.Min(days, chartSeriesOptions.Value.MaximumDays));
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

        var summary = string.Empty;
        if (points.Count >= SvgChartRenderer.MinimumPoints)
        {
            var subject = item.Variants.Count > 1 ? text["SubjectWithVariant", item.Item.Name, variant.Label].Value : item.Item.Name;
            summary = text["Summary", subject, FormatDate(points[0].Date), FormatDate(points[^1].Date)].Value;
        }

        // The series endpoint of WEB-014 answers 404 for a hidden variant page, so no address is given for one.
        var variantPage = await variantPageQuery.GetAsync(item.Game.Slug, item.Item.Slug, variant.Slug, cancellationToken);
        var seriesUrl = variantPage is null || variantPage.IndexState == IndexState.Hidden
            ? null
            : SeriesUrl(item.Game.Slug, item.Item.Slug, variant.Slug, context.Range);

        return new PriceHistoryModel(text["Title"].Value, points, summary, context.Range, LockedRanges, seriesUrl, ImportedText(points, item.Game.Slug), importedHistory.CreditOf(item.Game.Slug));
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
