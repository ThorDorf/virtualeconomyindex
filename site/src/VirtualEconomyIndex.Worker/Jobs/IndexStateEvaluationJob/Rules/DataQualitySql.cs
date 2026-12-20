namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Statement fragments shared by the rules. Every value is a parameter: <c>@currentSinceUtc</c> (now minus
/// <c>Freshness:StaleAfterMinutes</c>), <c>@historyWindowStart</c>, <c>@today</c> and <c>@releaseSinceUtc</c> (now minus
/// <c>IndexationGate:ReleaseHistoryExceptionDays</c>).
/// </summary>
internal static class DataQualitySql
{
    /// <summary>Per variant: the number of displayed marketplaces with a current price.</summary>
    public const string CurrentMarketplaces = """
        SELECT summary.variant_identifier, COUNT(*) AS marketplace_count
        FROM marketplace_listing_summaries AS summary
        JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.is_displayed = 1
        WHERE summary.lowest_price IS NOT NULL AND summary.last_seen_at_utc >= @currentSinceUtc
        GROUP BY summary.variant_identifier
        """;

    /// <summary>Per variant: the number of days in the history window with a close.</summary>
    public const string HistoryDays = """
        SELECT daily.variant_identifier, COUNT(*) AS day_count
        FROM reference_price_daily AS daily
        WHERE daily.price_date >= @historyWindowStart AND daily.price_date <= @today AND daily.close_price IS NOT NULL
        GROUP BY daily.variant_identifier
        """;

    /// <summary>The release of a page, when its game update is inside the exception window; joined on the page row as <c>page</c>.</summary>
    public const string ReleaseJoin = """
        LEFT JOIN game_updates AS release_update ON release_update.identifier = page.game_update_identifier
            AND release_update.published_at_utc >= @releaseSinceUtc
        """;
}
