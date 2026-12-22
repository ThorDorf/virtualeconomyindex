using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeDailyVolumeJob;

/// <summary>
/// Keeps the price and the trades of the day of the most traded Old School RuneScape items in <c>source_price_daily</c>, at the end
/// of every day and from the stored summaries, so without a request. The published history is imported once per item; these
/// rows carry its volumes on, and the monthly rebalance of the index <c>osrs-100</c> selects by them. They have a source name of
/// their own, which the backcast does not read: the daily closes of the site come from the prices themselves.
/// </summary>
public sealed class OldSchoolRuneScapeDailyVolumeJob(
    MySqlDataSource dataSource,
    IConfiguration configuration,
    IOptions<OldSchoolRuneScapeDailyVolumeJobOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    /// <summary>A run that starts a little after midnight still belongs to the day that ended.</summary>
    private static readonly TimeSpan DayTolerance = TimeSpan.FromHours(12);

    private const string Statement = """
        INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
        SELECT summary.variant_identifier, @sourceName, @day, 'AverageSale', summary.lowest_price, @currencyCode, summary.sales_count_last_24_hours, @nowUtc
        FROM marketplace_listing_summaries AS summary
        JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.slug = @marketplaceSlug
        JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier
        JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE summary.lowest_price > 0 AND summary.sales_count_last_24_hours > 0 AND summary.last_seen_at_utc >= @seenSinceUtc
        ORDER BY item.name MEMBER OF(CAST(@listedNames AS JSON)) DESC, summary.lowest_price * summary.sales_count_last_24_hours DESC, summary.variant_identifier
        LIMIT @maximumItems
        ON DUPLICATE KEY UPDATE price_amount = VALUES(price_amount), volume = VALUES(volume), imported_at_utc = VALUES(imported_at_utc)
        """;

    public string Name => nameof(OldSchoolRuneScapeDailyVolumeJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var day = (nowUtc - DayTolerance).Date;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@sourceName", settings.SourceName);
        command.Parameters.AddWithValue("@day", day);
        command.Parameters.AddWithValue("@currencyCode", SourcePriceDaily.GameCurrencyCode);
        command.Parameters.AddWithValue("@nowUtc", new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc));
        command.Parameters.AddWithValue("@seenSinceUtc", nowUtc.AddDays(-1));
        command.Parameters.AddWithValue("@marketplaceSlug", settings.MarketplaceSlug);
        command.Parameters.AddWithValue("@maximumItems", settings.MaximumItems);
        command.Parameters.AddWithValue("@listedNames", ListedItemNames.ReadAsJson(configuration, settings.ListedItemsSection));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return JobStepResult.Completed(1, 0, string.Create(CultureInfo.InvariantCulture, $"Trades of {day:yyyy-MM-dd} stored."));
    }
}
