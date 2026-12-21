using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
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

    public static string IndexPath(string indexSlug) => $"/indexes/{indexSlug}/";

    /// <summary>What the index measures, in about eight words, for the description of the page.</summary>
    public string Definition(string indexSlug) => TextByIndex("Definition", indexSlug);

    public ChartUnit UnitOf(string indexSlug) => IsMarketCapitalisation(indexSlug) ? ChartUnit.Currency : ChartUnit.IndexPoints;

    public string? DownloadUrl(string indexSlug) => configuration.GetValue<bool>(PublicApiFeatureKey)
        ? $"{options.Value.ApiOrigin.TrimEnd('/')}/v1/indexes/{indexSlug}/history.csv"
        : null;

    public IndexPageBodyModel Build(IndexPageReadModel page, IndexChartData chart, IReadOnlyList<RenderedPageSection> sections)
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
            ValueText: currentValue,
            CloseText: close is null ? null : text["LastDailyClose", closeValue!, FormatDate(close.Date)].Value,
            Unit: UnitOf(index.Slug),
            Chart: chart,
            BaseStatement: text["BaseStatement", formatter.FormatIndexValue(index.BaseValue), FormatDate(index.BaseDate)].Value,
            MethodologyPath: page.MethodologyPath ?? options.Value.IndexMethodologyPath,
            Tiles: BuildTiles(page),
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
            OtherIndexes: page.OtherIndexes.Select(other => new IndexPageLink(other.Name, IndexPath(other.Slug))).ToList(),
            Sections: sections);
    }

    private List<IndexPageTile> BuildTiles(IndexPageReadModel page)
    {
        var statistics = page.Statistics;
        var changePath = options.Value.PriceChangeMethodologyPath;
        var allTimePath = options.Value.AllTimeMethodologyPath;
        var slug = page.Index.Slug;
        var tiles = new List<IndexPageTile>
        {
            new(text["ChangeSevenDays"].Value, formatter.FormatChangePercent(statistics.ChangePercent7Days), changePath),
            new(text["ChangeThirtyDays"].Value, formatter.FormatChangePercent(statistics.ChangePercent30Days), changePath),
            new(text["ChangeOneYear"].Value, formatter.FormatChangePercent(statistics.ChangePercent1Year), changePath),
            new(text["AllTimeHigh"].Value, FormatOptionalValue(slug, statistics.AllTimeHighValue), allTimePath, FormatOptionalDate(statistics.AllTimeHighDate)),
            new(text["AllTimeLow"].Value, FormatOptionalValue(slug, statistics.AllTimeLowValue), allTimePath, FormatOptionalDate(statistics.AllTimeLowDate)),
        };
        if (page.Constituents.Count > 0)
        {
            tiles.Add(new(text["ConstituentCount"].Value, formatter.FormatCount(statistics.ConstituentCount, CountContext.Table)));
        }

        // The market capitalisation is not rebased, so it has no base date to show.
        if (!IsMarketCapitalisation(slug))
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
                new("weight", text["ColumnWeight"].Value, Numeric: true),
                new("price", text["ColumnReferencePrice"].Value, Numeric: true),
                new("change", text["ColumnChange"].Value, Numeric: true, Priority: 2),
            ],
            page.Constituents.Select(constituent => BuildRow(page.Index.GameSlug, constituent)).ToList());
    }

    private IndexPageConstituentRow BuildRow(string? gameSlug, IndexPageConstituentReadModel constituent) => new(
        constituent.Position.ToString(CultureInfo.InvariantCulture),
        string.IsNullOrWhiteSpace(constituent.VariantLabel)
            ? constituent.ItemName
            : text["ConstituentName", constituent.ItemName, constituent.VariantLabel].Value,

        // The item page, not the variant page: a variant page stays hidden until it is released on its own.
        gameSlug is null ? null : $"/{gameSlug}/items/{constituent.ItemSlug}/",
        formatter.FormatSharePercent(constituent.Weight * Hundred),
        constituent.ReferencePrice?.Amount,
        constituent.ReferencePrice is { } price ? new DateTimeOffset(price.ObservedAtUtc, TimeSpan.Zero) : null,
        formatter.FormatChangePercent(constituent.ChangePercent24Hours));

    /// <summary>The text of one index, or the general text when the resource has none for this index.</summary>
    private string TextByIndex(string key, string indexSlug)
    {
        var specific = text[$"{key}.{indexSlug}"];
        return specific.ResourceNotFound ? text[$"{key}.{DefaultKeySuffix}"].Value : specific.Value;
    }

    private bool IsMarketCapitalisation(string indexSlug) =>
        string.Equals(indexSlug, options.Value.MarketCapitalisationIndexSlug, StringComparison.Ordinal);

    private string FormatValue(string indexSlug, decimal value) =>
        IsMarketCapitalisation(indexSlug) ? formatter.FormatMarketValue(value) : formatter.FormatIndexValue(value);

    private string FormatOptionalValue(string indexSlug, decimal? value) => value is { } known ? FormatValue(indexSlug, known) : string.Empty;

    private string? FormatOptionalDate(DateOnly? date) => date is { } known ? FormatDate(known) : null;

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
