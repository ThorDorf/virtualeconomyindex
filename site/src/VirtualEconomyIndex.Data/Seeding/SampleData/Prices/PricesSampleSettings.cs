using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// The shape of the sample price history (data model section 5, task DAT-033). These are properties of the sample data
/// set, not production settings; the reference price rule mirrors the documented defaults of architecture section 8
/// (<c>ReferencePrice:MaximumAgeMinutes</c> 360, <c>ReferencePrice:OutlierFactor</c> 2.0, <c>ReferencePrice:MinimumMarketplaces</c> 1).
/// </summary>
internal static class PricesSampleSettings
{
    /// <summary>Days of <c>price_rollups_daily</c>, <c>reference_price_daily</c>, <c>exchange_rates</c> and daily index values.</summary>
    public const int HistoryDays = 120;

    /// <summary>Hours of <c>price_rollups_hourly</c> and <c>reference_price_hourly</c> (7 days).</summary>
    public const int HourlyHistoryHours = 7 * 24;

    /// <summary>Hours of raw <c>price_observations</c> (2 days).</summary>
    public const int ObservationHours = 2 * 24;

    /// <summary>Days of <c>container_valuation_daily</c>.</summary>
    public const int ContainerValuationDays = 90;

    /// <summary>Hourly <c>index_values</c> and hourly <c>market_capitalisation_snapshots</c>.</summary>
    public const int HourlySnapshotCount = 48;

    /// <summary>Gainers and losers per movers window.</summary>
    public const int MoversListSize = 10;

    /// <summary>The lowest price of a mover, like <c>Movers:MinimumPrice</c> of the job, so that a local page shows what a visitor sees.</summary>
    public const decimal MoversMinimumPrice = 1.00m;

    /// <summary>The fewest marketplaces behind the price of a mover, like <c>Movers:MinimumMarketplaces</c>.</summary>
    public const int MoversMinimumMarketplaces = 3;

    /// <summary>The lowest liquidity score of a mover, like <c>Movers:MinimumLiquidityScore</c>.</summary>
    public const int MoversMinimumLiquidityScore = 40;

    /// <summary>Largest relative move of a price level from one day to the next (data model section 5: at most 2 percent per day).</summary>
    public const decimal MaximumDailyStep = 0.02m;

    /// <summary>Largest relative daily move of an exchange rate.</summary>
    public const decimal MaximumExchangeRateStep = 0.004m;

    /// <summary>Largest relative daily move of the expected value of a container.</summary>
    public const decimal MaximumContainerValueStep = 0.015m;

    /// <summary>Probability that a variant and marketplace pair has a listing summary (90 percent).</summary>
    public const double ListingCoverage = 0.9;

    /// <summary>Summaries were confirmed this many minutes before the anchor time (the pinned values say 11:55 for 12:00).</summary>
    public const int SummaryAgeMinutes = 5;

    /// <summary>Latest change of a summary lies between <see cref="SummaryAgeMinutes"/> and this many minutes before the anchor time.</summary>
    public const int MaximumMinutesSinceChange = 36 * 60;

    /// <summary>Minutes into an hour of the second raw observation of that hour; the first is at the full hour.</summary>
    public const int SecondObservationMinute = 55;

    /// <summary>Raw observations per hour and series.</summary>
    public const short ObservationsPerHour = 2;

    /// <summary>Weapon skins in the <c>cs2-100</c> index, each with weight 1 / 20.</summary>
    public const int CounterStrike2HundredConstituentCount = 20;

    public const string CounterStrike2HundredSlug = "cs2-100";

    public const string CounterStrike2CaseIndexSlug = "cs2-case-index";

    /// <summary>Statements of a bulk insert carry this many rows at most.</summary>
    public const int RowsPerInsertStatement = 1000;

    public const string ExchangeRateSourceName = "EuropeanCentralBank";

    /// <summary>The reference price rule of the sample data (and of the tests that recompute it).</summary>
    public static ReferencePriceRule ReferencePriceRule { get; } = new(TimeSpan.FromMinutes(360), 2.0m, 3.0m, 1);

    /// <summary>Price factor per marketplace, by marketplace identifier 1 to 4: Skinport, Waxpeer, BitSkins, Steam Community Market.</summary>
    public static IReadOnlyDictionary<short, decimal> MarketplaceFactors { get; } = new Dictionary<short, decimal>
    {
        [1] = 1.00m,
        [2] = 0.99m,
        [3] = 1.03m,
        [4] = 1.13m,
    };

    /// <summary>Units per United States dollar on the anchor day; the rate of the dollar itself is exactly 1.</summary>
    public static IReadOnlyDictionary<string, decimal> ExchangeRates { get; } = new Dictionary<string, decimal>
    {
        ["USD"] = 1m,
        ["EUR"] = 0.92m,
        ["GBP"] = 0.79m,
        ["DKK"] = 6.86m,
        ["PLN"] = 3.98m,
        ["BRL"] = 5.45m,
        ["TRY"] = 35.10m,
    };
}
