using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The <c>HistoryBackcast</c> configuration section, with its defaults in <c>Configuration/Worker.HistoryBackcastJob.json</c>.</summary>
public sealed class HistoryBackcastJobOptions
{
    public const string SectionName = "HistoryBackcast";

    /// <summary>The sources whose daily series are used (<c>source_price_daily.source_name</c>), best first.</summary>
    [Required]
    [MinLength(1)]
    public IList<string> SourcePriority { get; } = [];

    /// <summary>The oldest day written is this many days before today.</summary>
    [Range(1, 36500)]
    public int MaximumDays { get; set; }

    /// <summary>
    /// A price converts at the rate of its own day or the most recent earlier one (weekends, bank holidays), but never at a rate more
    /// than this many days older: a longer gap means that the rates are not imported yet.
    /// </summary>
    [Range(0, 366)]
    public int MaximumRateAgeDays { get; set; }

    /// <summary>The source price that is compared with our first own close may be this many days away from it.</summary>
    [Range(0, 60)]
    public int MaximumAnchorDistanceDays { get; set; }

    /// <summary>A source whose price is more than this many times above or below our first own close is not used for the variant.</summary>
    [Range(1.0, 1000.0)]
    public decimal MaximumScaleFactor { get; set; }

    /// <summary>
    /// The imported day before our first own close is calculated again when the two are more than this many times apart. That happens
    /// when our own older closes, which it was scaled to, have been removed.
    /// </summary>
    [Range(1.01, 1000.0)]
    public decimal MaximumLevelFactor { get; set; } = 1.2m;

    /// <summary>
    /// The price of a day is the median of the source's prices from this many days around it (an odd number, 1 for the day alone).
    /// A source of daily medians needs few days: only a day with a handful of sales stands out.
    /// </summary>
    [Range(1, 61)]
    public int MedianSaleWindowDays { get; set; } = 1;

    /// <summary>
    /// The same for a source of daily averages. It needs more days, because one item sold with rare stickers multiplies the average
    /// of its day, and such days can follow each other.
    /// </summary>
    [Range(1, 61)]
    public int AverageSaleWindowDays { get; set; } = 1;

    /// <summary>
    /// The median of a day also takes in this many prices before and after it, however many days away they are. An item that sells
    /// once a week has one price in its window of days, and one odd sale (a knife for the price of a sticker) would stand in the graph.
    /// </summary>
    [Range(0, 30)]
    public int MinimumNeighbourPrices { get; set; }

    /// <summary>
    /// A price of a game's own exchange is left out when it is more than this many times above or below the median of the prices around
    /// it (<see cref="OutlierNeighbourPrices"/> on either side): somebody typed a zero too many, or moved money to a friend. Null keeps every price.
    /// </summary>
    [Range(1.1, 1000.0)]
    public decimal? MaximumOutlierFactor { get; set; }

    /// <summary>The prices before and after a day that <see cref="MaximumOutlierFactor"/> compares it with.</summary>
    [Range(1, 30)]
    public int OutlierNeighbourPrices { get; set; } = 3;

    /// <summary>
    /// The history of a game's own exchange starts after the last time that more than this many days in a row have no price. It is not
    /// scaled to our own price, so a line over the missing days would end in a jump that never happened, as while an import is still
    /// running. Null fills every gap.
    /// </summary>
    [Range(1, 366)]
    public int? MaximumGapDays { get; set; }

    /// <summary>A source with a price on fewer days than this gives no history: a line through three sales is an invention.</summary>
    [Range(1, 366)]
    public int MinimumPriceDays { get; set; } = 1;

    /// <summary>What differs for one source, by its name. A source without an entry follows the settings above.</summary>
    public IDictionary<string, HistoryBackcastSourceRule> SourceRules { get; } = new Dictionary<string, HistoryBackcastSourceRule>(StringComparer.Ordinal);

    /// <summary>
    /// A source with a price on fewer days than this share of the days of the source that has the most is only used when no other
    /// fits: Steam has no sales above its price limit and few just below it.
    /// </summary>
    [Range(0, 100)]
    public int MinimumShareOfDaysPercent { get; set; }

    /// <summary>
    /// The start of our own prices, or null when every stored price counts. Prices of our own from before it were calculated with an
    /// earlier rule: they are removed once, when every variant is calculated again, and imported prices take their place.
    /// </summary>
    public DateTimeOffset? OwnPricesFromUtc { get; set; }

    /// <summary>Variants read and written together; the deadline of the step is checked between batches.</summary>
    [Range(1, 1000)]
    public int VariantsPerBatch { get; set; }

    /// <summary>The width of the range of variant identifiers in which one statement looks for changed variants.</summary>
    [Range(1, 1_000_000)]
    public int VariantsPerSearch { get; set; } = 5000;

    /// <summary>The most rows one multi-row upsert writes (decision TECH-3).</summary>
    [Range(1, 1000)]
    public int WriteBatchSize { get; set; }
}

/// <summary>
/// The settings of one source, <c>HistoryBackcast:SourceRules:&lt;SourceName&gt;</c>. Players report the trades of Albion Online, some of
/// them weeks later, and a day may rest on a handful of sales.
/// </summary>
public sealed class HistoryBackcastSourceRule
{
    /// <summary>Takes the place of the window for medians or averages, also for a source in the currency of a game.</summary>
    [Range(1, 61)]
    public int? WindowDays { get; set; }

    /// <summary>Takes the place of <see cref="HistoryBackcastJobOptions.MaximumAnchorDistanceDays"/>.</summary>
    [Range(0, 60)]
    public int? MaximumAnchorDistanceDays { get; set; }

    /// <summary>
    /// Takes the place of <see cref="HistoryBackcastJobOptions.MinimumPriceDays"/>, for a game whose prices began a few days ago. It is not
    /// part of the calculation key: the next import of the source calculates its variants again, and no other history has to be.
    /// </summary>
    [Range(1, 366)]
    public int? MinimumPriceDays { get; set; }

    /// <summary>
    /// Takes the place of <see cref="HistoryBackcastJobOptions.MaximumOutlierFactor"/>, for a game whose prices really multiply within days,
    /// as in the first weeks of a league. Not part of the calculation key either.
    /// </summary>
    [Range(1.0, 100.0)]
    public decimal? MaximumOutlierFactor { get; set; }

    /// <summary>
    /// Takes the place of <see cref="HistoryBackcastJobOptions.OutlierNeighbourPrices"/>. While prices double within days, a day compared with
    /// the week around it looks wrong though it is right; compared with the day before and after it, only a real slip does. Not part of
    /// the calculation key either.
    /// </summary>
    [Range(1, 30)]
    public int? OutlierNeighbourPrices { get; set; }
}
