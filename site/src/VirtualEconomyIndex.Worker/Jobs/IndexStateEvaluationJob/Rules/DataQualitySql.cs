namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Correlated statement fragments shared by the rules; each is a primary-key lookup per row, so a batch costs the same at any
/// catalogue size. Every value is a parameter: <c>@currentSinceUtc</c> (now minus <c>Freshness:StaleAfterMinutes</c>),
/// <c>@historyWindowStart</c> and <c>@historyWindowEnd</c> (yesterday), <c>@releaseSinceUtc</c> (now minus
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

    /// <summary>The number of days in the history window with a close for the variant in <paramref name="variantColumn"/>.</summary>
    public static string HistoryDays(string variantColumn) => $"""
        (SELECT COUNT(*) FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = {variantColumn} AND daily.price_date >= @historyWindowStart
                AND daily.price_date <= @historyWindowEnd AND daily.close_price IS NOT NULL)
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
