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
    IndexTexts texts,
    IStringLocalizer<IndexModel> text,
    IOptions<IndexPageOptions> options,
    IConfiguration configuration)
{
    /// <summary>The switch of the public data interface (architecture section 8).</summary>
    public const string PublicApiFeatureKey = "Features:PublicApi";

    private const string DateOnlyFormat = "yyyy-MM-dd";
    private const string DefaultKeySuffix = "Default";
    private const decimal Hundred = 100m;
    private const int MinimumClosesOfExtremes = 30;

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
    /// <param name="otherIndexes">The other live indexes.</param>
    /// <param name="borrowedPictures">The pictures of an index that holds no items of its own.</param>
    /// <param name="trail">The breadcrumb.</param>
    public IndexPageBodyModel Build(
        IndexPageReadModel page,
        IndexChartData chart,
        IReadOnlyList<RenderedPageSection> sections,
        IReadOnlyList<GearSet> otherIndexes,
        IReadOnlyList<string> borrowedPictures,
        IReadOnlyList<BreadcrumbItem> trail)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(sections);

        var index = page.Index;
        var first = page.Constituents.Count == 0 ? null : page.Constituents[0];
        var level = texts.LevelOf(index.Slug, index.Divisor, page.Constituents.Count, first?.SourceKey, first?.Units ?? 0m, index.CurrencyCode);
        var close = page.LastFinalClose;
        var closeText = close is null ? null : QuotedLevel(level, close.Value);
        var showsAll = page.Constituents.Count <= options.Value.CardCount;

        return new IndexPageBodyModel(
            Name: index.Name,
            Stage: BuildIndexStage(page, chart, level, borrowedPictures, trail),
            CloseText: close is null ? null : text["LastDailyClose", closeText!, FormatDate(close.Date)].Value,
            Unit: UnitOf(index.Slug),
            Chart: chart,
            MethodologyPath: page.MethodologyPath ?? options.Value.IndexMethodologyPath,
            Tiles: BuildTiles(page, level),
            CardsHeading: text[showsAll ? "ConstituentsHeading" : "MoversHeading"].Value,
            Cards: BuildCards(page, showsAll),
            Constituents: showsAll ? null : BuildConstituents(page),
            MethodologySummary: TextByIndex("MethodologySummary", index.Slug),
            CitationText: close is null
                ? null
                : text[
                    "Citation",
                    index.Name,
                    close.Date.ToString(DateOnlyFormat, CultureInfo.InvariantCulture),
                    closeText!,
                    absoluteUrlBuilder.Build(IndexPath(index.Slug))].Value,
            DownloadUrl: DownloadUrl(index.Slug),
            OtherIndexes: otherIndexes,
            Sections: sections);
    }

    /// <summary>A set of items as it stands at the top of a page: its pieces with their prices, what all of it costs, and the line of that.</summary>
    public IndexStage BuildIndexStage(
        IndexPageReadModel page,
        IndexChartData chart,
        IReadOnlyList<string> borrowedPictures,
        IReadOnlyList<BreadcrumbItem> trail)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(borrowedPictures);
        var first = page.Constituents.Count == 0 ? null : page.Constituents[0];
        var level = texts.LevelOf(page.Index.Slug, page.Index.Divisor, page.Constituents.Count, first?.SourceKey, first?.Units ?? 0m, page.Index.CurrencyCode);
        return BuildIndexStage(page, chart, level, borrowedPictures, trail);
    }

    private IndexStage BuildIndexStage(
        IndexPageReadModel page,
        IndexChartData chart,
        IndexLevel level,
        IReadOnlyList<string> borrowedPictures,
        IReadOnlyList<BreadcrumbItem> trail)
    {
        var index = page.Index;
        var points = EndAtCurrentValue(chart.Points, index.CurrentValue, index.CurrentValueAtUtc);
        var change = PeriodChange.Over(points);
        var value = index.CurrentValue ?? page.LastFinalClose?.Value;

        return new IndexStage(
            texts.Title(index.Slug, index.Name),
            index.Name,
            index.GameName,
            Sentence(Definition(index.Slug)),
            trail,
            BuildPictures(page, borrowedPictures),
            value is { } known ? texts.LevelText(level, known) : null,
            IsLevelFirst: level.AmountPerPoint is not null || change is null,
            change is null ? null : formatter.FormatChangePercent(change.Percent),
            texts.ArrowOf(change?.Percent),
            change is null ? null : text["ChangeWindowDays", change.Days].Value,
            index.CurrentValueAtUtc is { } atUtc ? new DateTimeOffset(DateTime.SpecifyKind(atUtc, DateTimeKind.Utc)) : null,
            level.AmountPerPoint is { } amount ? [.. points.Select(point => point with { Value = point.Value * amount })] : points,
            level.AmountPerPoint is null ? new StageNumberFormat(Decimals: 2, Suffix: text["PointsSuffix"].Value) : formatter.PageNumberFormat,
            change is null && chart.Range == ChartRangeLinks.Default ? [] : BuildRanges(index.Slug, chart.Range));
    }

    /// <summary>A close as people quote it: the points, and for a basket what it costs.</summary>
    private string QuotedLevel(IndexLevel level, decimal value) => level.AmountPerPoint is null or 1m
        ? texts.LevelText(level, value)
        : text["PointsAndCost", formatter.FormatIndexValue(value), texts.LevelText(level, value)].Value;

    private List<ItemGridEntry> BuildPictures(IndexPageReadModel page, IReadOnlyList<string> borrowedPictures) =>
    [
        .. borrowedPictures.Select(picture => new ItemGridEntry(string.Empty, null, picture, null)),
        .. page.Constituents
            .Where(constituent => constituent.ImageSourceUrl is { Length: > 0 })
            .DistinctBy(constituent => constituent.ImageSourceUrl)
            .Take(options.Value.CardCount)
            .Select(constituent => new ItemGridEntry(GameHubItemReader.ShortName(constituent.ItemName), constituent.PagePath, constituent.ImageSourceUrl, constituent.ReferencePrice?.Amount, Note: VariantLabels.Telling(constituent.VariantLabel))),
    ];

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

    /// <summary>
    /// Everything a small index holds, the heaviest first; of a large one the items that moved it most in 90 days, which is the
    /// weight of an item times its change.
    /// </summary>
    private List<ItemGridEntry> BuildCards(IndexPageReadModel page, bool showsAll)
    {
        var known = page.Constituents.Where(constituent => constituent is { ReferencePrice: not null }).ToList();
        var shown = showsAll
            ? known
            : known
                .Where(constituent => constituent is { PagePath: not null, ImageSourceUrl.Length: > 0 } && ChangeOf(constituent) is not (null or 0m))
                .OrderByDescending(constituent => Math.Abs(constituent.Weight * ChangeOf(constituent)!.Value))
                .ThenBy(constituent => constituent.Position)
                .Take(options.Value.CardCount)
                .ToList();
        return [.. shown.Select(constituent => new ItemGridEntry(
            constituent.ItemName,
            constituent.PagePath,
            constituent.ImageSourceUrl,
            constituent.ReferencePrice!.Amount,
            ChangeOf(constituent),
            text["WindowNinetyDays"].Value,
            Note: ItemGridEntry.NoteOf(VariantLabels.Shown(constituent.VariantLabel))))];
    }

    private static decimal? ChangeOf(IndexPageConstituentReadModel constituent) =>
        ChangePercent(constituent.ReferencePrice?.Amount, constituent.PriceNinetyDaysAgo);

    private List<IndexPageTile> BuildTiles(IndexPageReadModel page, IndexLevel level)
    {
        var statistics = page.Statistics;

        // Two closes make a high and a low that say nothing.
        if (statistics.DailyCloseCount < MinimumClosesOfExtremes)
        {
            return [];
        }

        var allTimePath = options.Value.AllTimeMethodologyPath;
        string Text(decimal? value) => value is { } known ? texts.LevelText(level, known) : string.Empty;
        return
        [
            new(text["ChangeOneYear"].Value, FormatOptionalChange(statistics.ChangePercent1Year), options.Value.PriceChangeMethodologyPath),
            new(text["AllTimeHigh"].Value, Text(statistics.AllTimeHighValue), allTimePath, FormatOptionalDate(statistics.AllTimeHighDate)),
            new(text["AllTimeLow"].Value, Text(statistics.AllTimeLowValue), allTimePath, FormatOptionalDate(statistics.AllTimeLowDate)),
        ];
    }

    private IndexPageConstituentsModel? BuildConstituents(IndexPageReadModel page)
    {
        if (page.Constituents.Count == 0)
        {
            return null;
        }

        return new IndexPageConstituentsModel(
            text["ConstituentsTableHeading"].Value,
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
        formatter.FormatChangePercent(ChangeOf(constituent)));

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

    private string FormatOptionalChange(decimal? changePercent) => changePercent is null ? string.Empty : formatter.FormatChangePercent(changePercent);

    private string? FormatOptionalDate(DateOnly? date) => date is { } known ? FormatDate(known) : null;

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
