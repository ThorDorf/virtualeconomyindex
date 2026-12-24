using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// The section <c>ReferencePrice</c> (architecture section 8): the thresholds of the reference price rule of decision PROD-4
/// and the batching of <see cref="ReferencePriceJob"/>.
/// </summary>
public sealed class ReferencePriceJobOptions
{
    public const string SectionName = "ReferencePrice";

    /// <summary><c>ReferencePrice:MaximumAgeMinutes</c>: a summary last seen longer ago is stale and ignored (default 360).</summary>
    [Range(1, 525600)]
    public int MaximumAgeMinutes { get; set; } = 360;

    /// <summary><c>ReferencePrice:MinimumMarketplaces</c>: asks that must remain for a price to exist (default 1).</summary>
    [Range(1, 255)]
    public int MinimumMarketplaces { get; set; } = 1;

    /// <summary><c>ReferencePrice:OutlierFactor</c>: an ask above factor × median or below median ÷ factor is excluded (default 2.0).</summary>
    [Range(typeof(decimal), "1", "1000")]
    public decimal OutlierFactor { get; set; } = 2.0m;

    /// <summary><c>ReferencePrice:TwoAskFactor</c>: of exactly 2 asks, the higher is excluded when it is above factor × the lower (default 3.0).</summary>
    [Range(typeof(decimal), "1", "1000")]
    public decimal TwoAskFactor { get; set; } = 3.0m;

    /// <summary>
    /// <c>ReferencePrice:MarketplacesWithSharedOffers</c>: slugs of marketplaces on which bots offer the same item at the same time. Together
    /// they are one seller, not several who agree (decision PROD-4).
    /// </summary>
    public IList<string> MarketplacesWithSharedOffers { get; } = [];

    /// <summary>
    /// <c>ReferencePrice:RemoveOwnPricesAbovePercent</c>: when the price rule has changed, our own earlier prices of an item that lie more than this
    /// above its new price are removed once, so that the correction is no fall in a graph or a list. Empty: they stay.
    /// </summary>
    [Range(1, 1000)]
    public int? RemoveOwnPricesAbovePercent { get; set; }

    /// <summary><c>ReferencePrice:SalePrices</c>: by game slug, when sales take the place of offers. A game that is not named has the price of its offers.</summary>
    public Dictionary<string, SalePriceRuleOptions> SalePrices { get; init; } = new(StringComparer.Ordinal);

    /// <summary>
    /// <c>ReferencePrice:RemoveOwnPricesOffSalesPercent</c>: when <see cref="SalePrices"/> first applies, our own earlier prices of an item whose
    /// price it changes by more than this are copied and removed once, so that the correction is no jump in a graph or a list. Empty: they stay.
    /// </summary>
    [Range(1, 1000)]
    public int? RemoveOwnPricesOffSalesPercent { get; set; }

    /// <summary>
    /// <c>ReferencePrice:GamesComparedWithDailyClose</c>: slugs of games with exchanges of their own whose prices are the offers of single
    /// players, read from one offer at a time. One absurd offer can stand alone there, so a lone ask is compared with the last daily close
    /// as on any marketplace, or with the imported trades of the last <see cref="RecentTradeDays"/> days when those were dearer. The other exchanges have one official price and are not compared (decision PROD-4).
    /// </summary>
    public IList<string> GamesComparedWithDailyClose { get; } = [];

    /// <summary><c>ReferencePrice:MaximumReportAgeMinutes</c>: a price a player reported longer ago does not count, however lately it was read (default 1560).</summary>
    [Range(1, 10080)]
    public int MaximumReportAgeMinutes { get; set; } = 1560;

    /// <summary><c>ReferencePrice:RecentTradeDays</c>: the days whose imported trades count as recent (default 14).</summary>
    [Range(1, 90)]
    public int RecentTradeDays { get; set; } = 14;

    /// <summary>
    /// <c>ReferencePrice:FullRecalculationMinutes</c>: length of the window after which a run recomputes every variant with a
    /// summary, which is what notices a price going stale (default 30).
    /// </summary>
    [Range(1, 10080)]
    public int FullRecalculationMinutes { get; set; } = 30;

    /// <summary><c>ReferencePrice:BatchSize</c>: variants read, calculated and written per batch; one upsert statement per batch (at most 1,000 rows, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 1000;
}
