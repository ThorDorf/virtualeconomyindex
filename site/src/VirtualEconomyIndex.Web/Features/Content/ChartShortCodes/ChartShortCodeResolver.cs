using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

namespace VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;

/// <summary>
/// <c>{{chart:item|case|index|market-capitalisation:slug:range}}</c>: a chart drawn on the server. The range of the code is the
/// one shown first; the block holds every open range, because the range links of the chart reload the page. Item and case charts never hold more history than the free plan (decision MON-1); indexes and the market capitalisation do (decision PROD-6).
/// </summary>
public sealed class ChartShortCodeResolver(
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    IVariantPageQuery variantPageQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IIndexPageQuery indexPageQuery,
    IIndexValuesQuery indexValuesQuery,
    IGameHubQuery gameHubQuery,
    IMarketCapitalisationQuery marketCapitalisationQuery,
    ChartSummaryBuilder summaryBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<ChartShortCodesModule> text,
    IOptions<ItemPriceHistoryOptions> historyOptions,
    IOptions<InlineShortCodeOptions> inlineOptions,
    IOptions<IndexPageOptions> indexPageOptions,
    TimeProvider timeProvider) : IShortCodeResolver
{
    private const string PartialPath = "~/Pages/EditorialBlocks/Charts/_ChartBlock.cshtml";

    /// <summary>The ranges an author can write (<c>content/README.md</c> section 4).</summary>
    private static readonly IReadOnlyList<ChartRange> AuthorRanges =
        [ChartRange.ThirtyDays, ChartRange.NinetyDays, ChartRange.OneYear, ChartRange.All];

    /// <summary>The ranges the series endpoint does not serve; a chart that shows one has no address of its values.</summary>
    private static readonly IReadOnlyList<ChartRange> RangesWithoutSeries = [ChartRange.OneYear, ChartRange.All];

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "chart", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        if (invocation.Arguments.Count != 3 || FindRange(invocation.Arguments[2]) is not { } range)
        {
            return null;
        }

        var slug = invocation.Arguments[1];
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? inlineOptions.Value.GameSlug : context.GameSlug;
        var model = invocation.Arguments[0] switch
        {
            "item" => await BuildItemAsync(gameSlug, slug, range, cancellationToken),
            "case" => await BuildCaseAsync(gameSlug, slug, range, cancellationToken),
            "index" => await BuildIndexAsync(slug, range, cancellationToken),
            "market-capitalisation" => await BuildMarketCapitalisationAsync(slug, range, cancellationToken),
            _ => null,
        };
        return model is null ? null : new BlockShortCodeResult(PartialPath, model);
    }

    private async Task<ChartBlockViewModel?> BuildItemAsync(string gameSlug, string slug, ChartRange requested, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, slug, cancellationToken);
        var variant = item?.Variants.FirstOrDefault(candidate => candidate.Identifier == item.DefaultVariantIdentifier);
        if (item is null || variant is null)
        {
            return null;
        }

        // The series endpoint answers 404 for a hidden variant page, so no address is given for one.
        var variantPage = await variantPageQuery.GetAsync(gameSlug, slug, variant.Slug, cancellationToken);
        var isServed = variantPage is not null && variantPage.IndexState != IndexState.Hidden;
        var subject = item.Variants.Count > 1 ? text["ItemWithVariant", item.Item.Name, variant.Label].Value : item.Item.Name;
        return await BuildPriceHistoryAsync(
            subject,
            variant.Identifier,
            requested,
            range => isServed ? PriceHistorySection.SeriesUrl(gameSlug, slug, variant.Slug, range) : null,
            cancellationToken);
    }

    /// <summary>A case is also an item with the same slug, whose price history is the price of the unopened case.</summary>
    private async Task<ChartBlockViewModel?> BuildCaseAsync(string gameSlug, string slug, ChartRange requested, CancellationToken cancellationToken)
    {
        if (await containerPageQuery.GetAsync(gameSlug, slug, cancellationToken) is not { } container)
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(gameSlug, slug, cancellationToken);

        // The series endpoint of a case serves its opening cost and expected value, not this price, so no address is given.
        return item?.DefaultVariantIdentifier is not { } variantIdentifier
            ? null
            : await BuildPriceHistoryAsync(container.Container.Name, variantIdentifier, requested, _ => null, cancellationToken);
    }

    private async Task<ChartBlockViewModel> BuildPriceHistoryAsync(
        string subject,
        int variantIdentifier,
        ChartRange requested,
        Func<ChartRange, string?> seriesUrl,
        CancellationToken cancellationToken)
    {
        // Older history than a year is part of the paid tier (decision MON-1), so a chart of a price has no button for all of it.
        var window = ChartSeriesWindow.Create(Now, historyOptions.Value.MaximumDays);
        var history = await priceHistoryQuery.GetAsync(
            variantIdentifier, marketplaceIdentifier: null, window.FromUtc, window.ToUtc, PriceHistoryGranularity.Daily, cancellationToken);
        var points = (history?.Points ?? [])
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward))
            .Where(point => point.Date >= window.FirstDay);
        var firstDay = await priceHistoryQuery.GetFirstDayAsync(variantIdentifier, cancellationToken);
        var months = ItemHistoryRanges.Months(ItemHistoryRanges.ReachDays(firstDay, window), historyOptions.Value.AllowedMissingDays);
        var hasYear = months == ItemHistoryRanges.MonthsOfYear;
        return Build(
            subject,
            points,
            ChartUnit.Currency,
            !RangesWithoutSeries.Contains(requested) ? requested : hasYear ? ChartRange.OneYear : ChartRange.NinetyDays,
            "ReferencePriceSource",
            hasYear ? [ChartRange.All] : RangesWithoutSeries,
            range => RangesWithoutSeries.Contains(range) ? null : seriesUrl(range));
    }

    private async Task<ChartBlockViewModel?> BuildIndexAsync(string slug, ChartRange requested, CancellationToken cancellationToken)
    {
        if (await indexPageQuery.GetAsync(slug, cancellationToken) is not { } page)
        {
            return null;
        }

        var index = page.Index;
        var values = await indexValuesQuery.GetAsync(index.Identifier, DateTime.UnixEpoch, Now, IndexValueGranularity.Daily, cancellationToken);
        var points = (values?.Values ?? []).Select(value => new ChartPoint(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value));
        // A hidden index page answers 404, so its chart has no footer that links to it.
        var footer = page.IndexState == IndexState.Hidden ? null : new ChartBlockIndexFooter(
            text["BaseStatement", formatter.FormatIndexValue(index.BaseValue), FormatDate(index.BaseDate)].Value,
            "/indexes/" + index.Slug + "/#constituents",
            page.MethodologyPath ?? indexPageOptions.Value.IndexMethodologyPath);

        // The series endpoint has the free ranges only and answers 404 for a hidden index page.
        string? SeriesUrl(ChartRange range) => page.IndexState == IndexState.Hidden || RangesWithoutSeries.Contains(range)
            ? null
            : ChartSeriesEndpointModule.IndexRoute.Replace("{indexSlug}", index.Slug, StringComparison.Ordinal)
                + "?" + ChartSeriesRange.QueryParameterName + "=" + ChartRangeLinks.Value(range);
        var block = Build(index.Name, points, ChartUnit.IndexPoints, requested, "IndexSource", [], SeriesUrl);
        return block with { Charts = [.. block.Charts.Select(chart => chart with { Index = footer })] };
    }

    private async Task<ChartBlockViewModel?> BuildMarketCapitalisationAsync(string gameSlug, ChartRange requested, CancellationToken cancellationToken)
    {
        if (await gameHubQuery.GetAsync(gameSlug, cancellationToken) is not { } hub)
        {
            return null;
        }

        var capitalisation = await marketCapitalisationQuery.GetAsync(
            CapitalisationScopeType.Game, hub.Game.Identifier, DateTime.UnixEpoch, Now, dailyClosesOnly: true, cancellationToken);
        var points = (capitalisation?.Snapshots ?? [])
            .Where(snapshot => snapshot.PricedVariantCount > 0) // A day without a single priced variant is stored as 0 dollars.
            .Select(snapshot => new ChartPoint(DateOnly.FromDateTime(snapshot.SnapshotAtUtc), snapshot.ListedValue));
        return Build(text["MarketCapitalisationTitle", hub.Game.Name].Value, points, ChartUnit.Currency, requested, "MarketCapitalisationSource", [], _ => null);
    }

    /// <summary>One chart for each range that is not left out, all cut from the same points.</summary>
    private ChartBlockViewModel Build(
        string title,
        IEnumerable<ChartPoint> values,
        ChartUnit unit,
        ChartRange defaultRange,
        string sourceKey,
        IReadOnlyList<ChartRange> omittedRanges,
        Func<ChartRange, string?> seriesUrl)
    {
        var all = values.OrderBy(point => point.Date).ToList();
        var source = text[sourceKey].Value;
        var lastObserved = all.LastOrDefault(point => !point.CarriedForward);
        var note = lastObserved is null ? text["SourceNoteWithoutDate", source].Value : text["SourceNote", source, FormatDate(lastObserved.Date)].Value;
        var charts = ChartRangeLinks.All.Except(omittedRanges).Select(range =>
        {
            var firstDay = Days(range) is { } days ? ChartSeriesWindow.Create(Now, days).FirstDay : DateOnly.MinValue;
            var points = all.Where(point => point.Date >= firstDay).ToList();

            // History that starts inside the window does not cover it, so the sentence does not name the window.
            var summaryRange = all.Count > 0 && all[0].Date > firstDay ? ChartRange.All : range;
            var summary = points.Count < SvgChartRenderer.MinimumPoints
                ? string.Empty
                : summaryBuilder.Build(title, points, unit, summaryRange, source, formatter);
            return new ChartBlockChart(title, summary, points, unit, range, omittedRanges, seriesUrl(range), all.Count == 0 ? null : note, Index: null);
        });
        return new ChartBlockViewModel(defaultRange, [.. charts]);
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    private static ChartRange? FindRange(string value) =>
        AuthorRanges.Where(range => string.Equals(ChartRangeLinks.Value(range), value, StringComparison.Ordinal)).Cast<ChartRange?>().FirstOrDefault();

    private static int? Days(ChartRange range) => range switch
    {
        ChartRange.All => null,
        ChartRange.OneYear => 365,
        _ => ChartSeriesRange.TryGetDays(ChartRangeLinks.Value(range), out var days) ? days : null,
    };

    private string FormatDate(DateOnly date) => formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
