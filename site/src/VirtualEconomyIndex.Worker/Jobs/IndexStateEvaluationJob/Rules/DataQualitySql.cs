namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Correlated statement fragments shared by the rules; each is a primary-key lookup per row, so a batch costs the same at any
/// catalogue size. Every value is a parameter: <c>@currentSinceUtc</c> (now minus <c>Freshness:StaleAfterMinutes</c>),
/// <c>@historyWindowStart</c> and <c>@historyWindowEnd</c> (yesterday), <c>@minimumHistoryDays</c>, <c>@releaseSinceUtc</c> (now minus
/// <c>IndexationGate:ReleaseHistoryExceptionDays</c>), <c>@afterEntityIdentifier</c> and <c>@batchSize</c>.
/// </summary>
internal static class DataQualitySql
{
    /// <summary>The number of displayed marketplaces with a current price for the variant in <paramref name="variantColumn"/>.</summary>
    public static string CurrentMarketplaces(string variantColumn) => $"""
        (SELECT COUNT(*) FROM marketplace_listing_summaries AS summary
            JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.is_displayed = 1
            WHERE summary.variant_identifier = {variantColumn} AND summary.lowest_price IS NOT NULL
                AND summary.last_seen_at_utc >= @currentSinceUtc)
        """;

    /// <summary>
    /// The days of history of the variant in <paramref name="variantColumn"/>: the days in the history window with a close, or
    /// <c>@minimumHistoryDays</c> when no imported daily series is part of the history yet and a source
    /// recently reported sales over a window at least that long (decision PROD-5). A series that waits for its backcast, or that cannot be scaled to
    /// our own price, changes nothing.
    /// </summary>
    public static string HistoryDays(string variantColumn) => $"""
        GREATEST(
            (SELECT COUNT(*) FROM reference_price_daily AS daily
                WHERE daily.variant_identifier = {variantColumn} AND daily.price_date >= @historyWindowStart
                    AND daily.price_date <= @historyWindowEnd AND daily.close_price IS NOT NULL),
            IF(EXISTS (SELECT 1 FROM source_sales_statistics AS statistic
                WHERE statistic.variant_identifier = {variantColumn} AND statistic.window_days >= @minimumHistoryDays
                    AND statistic.volume > 0 AND statistic.observed_at_utc >= @historyWindowStart)
                AND COALESCE((SELECT first_day.history_basis FROM reference_price_daily AS first_day
                    WHERE first_day.variant_identifier = {variantColumn} ORDER BY first_day.price_date LIMIT 1), 'Archive') <> 'Backcast',
                @minimumHistoryDays, 0))
        """;

    /// <summary>The release of a page, when its game update is inside the exception window; joined on the page row as <c>page</c>.</summary>
    public const string ReleaseJoin = """
        LEFT JOIN game_updates AS release_update ON release_update.identifier = page.game_update_identifier
            AND release_update.published_at_utc >= @releaseSinceUtc
        """;

    /// <summary>The closes on complete days since the release of the variant in <paramref name="variantColumn"/>; 0 without a release.</summary>
    public static string ClosesSinceRelease(string variantColumn) => $"""
        CASE WHEN release_update.identifier IS NULL THEN 0 ELSE (
            SELECT COUNT(*) FROM reference_price_daily AS since_release
            WHERE since_release.variant_identifier = {variantColumn}
                AND since_release.close_price IS NOT NULL
                AND since_release.price_date >= DATE(release_update.published_at_utc)
                AND since_release.price_date <= @historyWindowEnd) END
        """;
}
