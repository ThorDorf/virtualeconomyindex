using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>Turns the read model of an index into the texts, tiles and rows of its page (task WEB-040).</summary>
public sealed class IndexPageBodyBuilder(
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<IndexModel> text,
    IOptions<IndexPageOptions> options,
    IConfiguration configuration)
{
    /// <summary>The switch of the public data interface (architecture section 8).</summary>
    public const string PublicApiFeatureKey = "Features:PublicApi";

    private const string DateOnlyFormat = "yyyy-MM-dd";
    private const string DefaultKeySuffix = "Default";
    private const decimal Hundred = 100m;

    private static readonly StageNumberFormat IndexPoints = new(Decimals: 2);

    public static string IndexPath(string indexSlug) => $"/indexes/{indexSlug}/";

    /// <summary>What the index measures, in about eight words, for the description of the page.</summary>
    public string Definition(string indexSlug) => TextByIndex("Definition", indexSlug);

    public ChartUnit UnitOf(string indexSlug) => IsMarketCapitalisation(indexSlug) ? ChartUnit.Currency : ChartUnit.IndexPoints;

    public string? DownloadUrl(string indexSlug) => configuration.GetValue<bool>(PublicApiFeatureKey)
        ? $"{options.Value.ApiOrigin.TrimEnd('/')}/v1/indexes/{indexSlug}/history.csv"
        : null;

    /// <summary>Points or dollars, as the index is quoted.</summary>
    public string FormatValue(string indexSlug, decimal value) =>
        IsMarketCapitalisation(indexSlug) ? formatter.FormatMarketValue(value) : formatter.FormatIndexValue(value);

    /// <summary>The background hue of the index, 0 to 11.</summary>
    public int StageHue(string indexSlug) => options.Value.StageHues.TryGetValue(indexSlug, out var hue) ? hue : options.Value.DefaultStageHue;

    /// <summary>The opening of an index page and of the index list: the index stands on its own line.</summary>
    public StageContent BuildStage(
        string indexSlug,
        string name,
        IReadOnlyList<BreadcrumbItem> trail,
        IReadOnlyList<ChartPoint> points,
        string? valueText,
        decimal? changePercent,
        string note,
        DateTime? updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(points);

        // The change covers the same days as the line, so the two never contradict each other.
        var window = text["ChangeWindow"].Value;
        if (points.Count > 1 && points[^1].Date.DayNumber - points[0].Date.DayNumber is > 1 and var days)
        {
            changePercent = ChangePercent(points[^1].Value, points[0].Value);
            window = text["ChangeWindowDays", days].Value;
        }

        return new(
            name,
            Lead: Sentence(Definition(indexSlug)),
            Tint: StageHue(indexSlug),
            Number: valueText,
            ChangePercent: valueText is null ? null : changePercent,
            ChangeWindow: window,
            Note: valueText is null ? text["NoValue"].Value : note,
            UpdatedAt: updatedAtUtc is { } atUtc ? new DateTimeOffset(DateTime.SpecifyKind(atUtc, DateTimeKind.Utc)) : null,
            Points: points,
            PointFormat: IsMarketCapitalisation(indexSlug) ? StageNumberFormat.Dollars : IndexPoints,
            Identifier: "chart",
            Trail: trail);
    }

    /// <summary>The other indexes as tiles; an index without a value has no tile.</summary>
    public IReadOnlyList<ItemGraphTileContent> BuildTilesOf(IEnumerable<IndexListEntryReadModel> indexes)
    {
        ArgumentNullException.ThrowIfNull(indexes);

        return indexes
            .Where(index => index.CurrentValue is not null)
            .Select(index => new ItemGraphTileContent(
                index.Name,
                IndexPath(index.Slug),
                TintHue: StageHue(index.Slug),
                ChangePercent: index.Change24HoursPercent,
                DailyCloses: index.Sparkline.Select(point => point.Value).ToList())
            {
                ValueText = FormatValue(index.Slug, index.CurrentValue!.Value),
            })
            .ToList();
    }

    /// <summary>The daily values with the current value as the last point, so that the line ends at the number printed large.</summary>
    public static IReadOnlyList<ChartPoint> EndAtCurrentValue(IReadOnlyList<ChartPoint> closes, decimal? currentValue, DateTime? currentValueAtUtc)
    {
        ArgumentNullException.ThrowIfNull(closes);

        if (closes.Count == 0 || currentValue is not { } value || currentValueAtUtc is not { } atUtc)
        {
            return closes;
        }

        var today = DateOnly.FromDateTime(atUtc);
        return closes[^1].Date > today ? closes : [.. closes.Where(point => point.Date < today), new ChartPoint(today, value)];
    }

    /// <param name="page">The index.</param>
    /// <param name="chart">Its daily values over the chosen range.</param>
    /// <param name="sections">The hosted sections.</param>
    /// <param name="otherIndexes">The other live indexes with their line.</param>
    /// <param name="heading">The page heading.</param>
    /// <param name="trail">The breadcrumb.</param>
    public IndexPageBodyModel Build(
        IndexPageReadModel page,
        IndexChartData chart,
        IReadOnlyList<RenderedPageSection> sections,
        IEnumerable<IndexListEntryReadModel> otherIndexes,
        string heading,
        IReadOnlyList<BreadcrumbItem> trail)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(sections);

        var index = page.Index;
        var close = page.LastFinalClose;
        var closeValue = close is null ? null : FormatValue(index.Slug, close.Value);
        var currentValue = index.CurrentValue is { } current ? FormatValue(index.Slug, current) : closeValue;

        return new IndexPageBodyModel(
            Name: index.Name,
            Stage: BuildStage(
                index.Slug,
                heading,
                trail,
                EndAtCurrentValue(chart.Points, index.CurrentValue, index.CurrentValueAtUtc),
                currentValue,
                ChangePercent(index.CurrentValue, index.PreviousCloseValue),
                text[index.CurrentValue is null ? "NoteClose" : IsMarketCapitalisation(index.Slug) ? "NoteDollars" : "NotePoints"].Value,
                index.CurrentValueAtUtc) with
            {
                Choices = !PeriodChange.IsLine(chart.Points) && chart.Range == ChartRangeLinks.Default ? [] : BuildRanges(index.Slug, chart.Range),
                ChoicesLabel = text["RangeLabel"].Value,
            },
            CloseText: close is null ? null : text["LastDailyClose", closeValue!, FormatDate(close.Date)].Value,
            Unit: UnitOf(index.Slug),
            Chart: chart,
            BaseStatement: IsMarketCapitalisation(index.Slug)
                ? string.Empty
                : text["BaseStatement", formatter.FormatIndexValue(index.BaseValue), FormatDate(index.BaseDate)].Value,
            MethodologyPath: page.MethodologyPath ?? options.Value.IndexMethodologyPath,
            Tiles: BuildTiles(page),
            Movers: BuildMovers(page),
            Constituents: BuildConstituents(page),
            MethodologySummary: TextByIndex("MethodologySummary", index.Slug),
            CitationText: close is null
                ? null
                : text[
                    "Citation",
                    index.Name,
                    close.Date.ToString(DateOnlyFormat, CultureInfo.InvariantCulture),
                    closeValue!,
                    absoluteUrlBuilder.Build(IndexPath(index.Slug))].Value,
            DownloadUrl: DownloadUrl(index.Slug),
            OtherIndexes: BuildTilesOf(otherIndexes),
            Sections: sections);
    }

    private static decimal? ChangePercent(decimal? current, decimal? previous) =>
        current is { } now && previous is { } before && before != 0m ? (now - before) / before * Hundred : null;

    /// <summary>A definition as a sentence of its own.</summary>
    public static string Sentence(string definition) => char.ToUpperInvariant(definition[0]) + definition[1..] + ".";

    /// <summary>The open ranges as plain links to the same page; the default range is the bare address.</summary>
    private List<ChoiceItem> BuildRanges(string indexSlug, ChartRange current) =>
        new[] { ChartRange.SevenDays, ChartRange.ThirtyDays, ChartRange.NinetyDays }
            .Select(range => new ChoiceItem(
                text["Range" + range].Value,
                range == ChartRangeLinks.Default
                    ? IndexPath(indexSlug)
                    : IndexPath(indexSlug) + "?" + ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(range),
                range == current))
            .ToList();

    /// <summary>The pull of an item is its weight times its change. Only items with a page are shown: every card is a link.</summary>
    private List<ItemGridEntry> BuildMovers(IndexPageReadModel page) => page.Constituents
        .Where(constituent => constituent is { PagePath: not null, ImageSourceUrl.Length: > 0, ReferencePrice: not null, ChangePercent24Hours: not (null or 0m) })
        .OrderByDescending(constituent => Math.Abs(constituent.Weight * constituent.ChangePercent24Hours!.Value))
        .ThenBy(constituent => constituent.Position)
        .Take(options.Value.MoverCount)
        .Select(constituent => new ItemGridEntry(
            constituent.ItemName,
            constituent.PagePath!,
            constituent.ImageSourceUrl,
            constituent.ReferencePrice!.Amount,
            constituent.ChangePercent24Hours,
            text["Window24Hours"].Value,
            Note: ItemGridEntry.NoteOf(constituent.VariantLabel)))
        .ToList();

    private List<IndexPageTile> BuildTiles(IndexPageReadModel page)
    {
        var statistics = page.Statistics;
        var changePath = options.Value.PriceChangeMethodologyPath;
        var allTimePath = options.Value.AllTimeMethodologyPath;
        var slug = page.Index.Slug;
        var tiles = new List<IndexPageTile>
        {
            new(text["ChangeSevenDays"].Value, FormatOptionalChange(statistics.ChangePercent7Days), changePath),
            new(text["ChangeThirtyDays"].Value, FormatOptionalChange(statistics.ChangePercent30Days), changePath),
            new(text["ChangeOneYear"].Value, FormatOptionalChange(statistics.ChangePercent1Year), changePath),
            new(text["AllTimeHigh"].Value, FormatOptionalValue(slug, statistics.AllTimeHighValue), allTimePath, FormatOptionalDate(statistics.AllTimeHighDate)),
            new(text["AllTimeLow"].Value, FormatOptionalValue(slug, statistics.AllTimeLowValue), allTimePath, FormatOptionalDate(statistics.AllTimeLowDate)),
        };
        if (page.Constituents.Count > 0)
        {
            tiles.Add(new(text["ConstituentCount"].Value, formatter.FormatCount(statistics.ConstituentCount, CountContext.Table)));
        }

        // The market capitalisation is not rebased, so it has no base date to show; an index without constituents has not started.
        if (!IsMarketCapitalisation(slug) && page.Constituents.Count > 0)
        {
            tiles.Add(new(text["BaseDate"].Value, FormatDate(page.Index.BaseDate)));
        }

        if (statistics.LastRebalanceDate is { } rebalancedOn)
        {
            tiles.Add(new(text["LastRebalance"].Value, FormatDate(rebalancedOn)));
        }

        return tiles;
    }

    private IndexPageConstituentsModel? BuildConstituents(IndexPageReadModel page)
    {
        if (page.Constituents.Count == 0)
        {
            return null;
        }

        return new IndexPageConstituentsModel(
            text["ConstituentsHeading"].Value,
            text["ConstituentsCaption", page.Index.Name].Value,
            [
                new("rank", text["ColumnRank"].Value, Numeric: true),
                new("item", text["ColumnItem"].Value),
                new("weight", text["ColumnWeight"].Value, Numeric: true, Priority: 2),
                new("price", text["ColumnReferencePrice"].Value, Numeric: true),
                new("change", text["ColumnChange"].Value, Numeric: true, Priority: 2),
            ],
            page.Constituents.Select(BuildRow).ToList(),
            options.Value.OpenConstituentCount);
    }

    private IndexPageConstituentRow BuildRow(IndexPageConstituentReadModel constituent) => new(
        constituent.Position.ToString(CultureInfo.InvariantCulture),
        NameOf(constituent),
        constituent.PagePath,
        formatter.FormatSharePercent(constituent.Weight * Hundred),
        constituent.ReferencePrice?.Amount,
        constituent.ReferencePrice is { } price ? new DateTimeOffset(price.ObservedAtUtc, TimeSpan.Zero) : null,
        formatter.FormatChangePercent(constituent.ChangePercent24Hours));

    private string NameOf(IndexPageConstituentReadModel constituent) => VariantLabels.Shown(constituent.VariantLabel) is { } label
        ? text["ConstituentName", constituent.ItemName, label].Value
        : constituent.ItemName;

    /// <summary>The text of one index, or the general text when the resource has none for this index.</summary>
    private string TextByIndex(string key, string indexSlug)
    {
        var specific = text[$"{key}.{indexSlug}"];
        return specific.ResourceNotFound ? text[$"{key}.{DefaultKeySuffix}"].Value : specific.Value;
    }

    private bool IsMarketCapitalisation(string indexSlug) =>
        string.Equals(indexSlug, options.Value.MarketCapitalisationIndexSlug, StringComparison.Ordinal);

    private string FormatOptionalValue(string indexSlug, decimal? value) => value is { } known ? FormatValue(indexSlug, known) : string.Empty;

    private string FormatOptionalChange(decimal? changePercent) => changePercent is null ? string.Empty : formatter.FormatChangePercent(changePercent);

    private string? FormatOptionalDate(DateOnly? date) => date is { } known ? FormatDate(known) : null;

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
