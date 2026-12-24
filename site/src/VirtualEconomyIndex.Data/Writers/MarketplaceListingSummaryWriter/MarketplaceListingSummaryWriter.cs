using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;

#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// Raw-SQL implementation through <see cref="MySqlDataSource"/> (architecture section 2.4). No statement runs once per row:
/// the rows go in multi-row <c>INSERT ... SELECT ... ON DUPLICATE KEY UPDATE</c> statements over a <c>VALUES ROW</c> table
/// constructor, so a changed and an unchanged row share a statement and the update clause chooses per row.
/// </summary>
internal sealed partial class MarketplaceListingSummaryWriter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<MarketplaceListingSummaryWriter> logger,
    IOptions<MarketplaceListingSummaryWriterOptions> options) : IMarketplaceListingSummaryWriter
{
    private const int ParametersPerRow = 9;

    private const string SelectStatement =
        "SELECT summary.variant_identifier, summary.lowest_price, summary.quantity FROM marketplace_listing_summaries AS summary "
        + "JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier "
        + "WHERE summary.marketplace_identifier = @marketplaceIdentifier AND variant.game_identifier = @gameIdentifier";

    private const string InsertPrefix =
        "INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, quantity, median_price, "
        + "highest_buy_order_price, sales_count_last_24_hours, listing_url, reported_at_utc, last_changed_at_utc, last_seen_at_utc) "
        + "SELECT incoming.variant_identifier, incoming.marketplace_identifier, incoming.lowest_price, incoming.quantity, incoming.median_price, "
        + "incoming.highest_buy_order_price, incoming.sales_count_last_24_hours, incoming.listing_url, incoming.reported_at_utc, incoming.seen_at_utc, incoming.seen_at_utc "
        + "FROM (VALUES ";

    private const string InsertSuffix =
        ") AS incoming (variant_identifier, marketplace_identifier, lowest_price, quantity, median_price, highest_buy_order_price, "
        + "sales_count_last_24_hours, listing_url, reported_at_utc, has_changed, seen_at_utc) "
        + "ON DUPLICATE KEY UPDATE "
        + "lowest_price = IF(incoming.has_changed = 1, incoming.lowest_price, marketplace_listing_summaries.lowest_price), "
        + "quantity = IF(incoming.has_changed = 1, incoming.quantity, marketplace_listing_summaries.quantity), "
        + "median_price = IF(incoming.has_changed = 1, incoming.median_price, marketplace_listing_summaries.median_price), "
        + "highest_buy_order_price = incoming.highest_buy_order_price, "
        + "sales_count_last_24_hours = IF(incoming.has_changed = 1, incoming.sales_count_last_24_hours, COALESCE(marketplace_listing_summaries.sales_count_last_24_hours, incoming.sales_count_last_24_hours)), "
        + "listing_url = IF(incoming.has_changed = 1, incoming.listing_url, marketplace_listing_summaries.listing_url), "
        + "reported_at_utc = incoming.reported_at_utc, "
        + "last_changed_at_utc = IF(incoming.has_changed = 1, incoming.seen_at_utc, marketplace_listing_summaries.last_changed_at_utc), "
        + "last_seen_at_utc = incoming.seen_at_utc";

    public async Task<IReadOnlyDictionary<int, ListingSummaryState>> GetCurrentStatesAsync(short marketplaceIdentifier, short gameIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SelectStatement;
        command.Parameters.AddWithValue("@marketplaceIdentifier", marketplaceIdentifier);
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);

        var states = new Dictionary<int, ListingSummaryState>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var lowestPrice = await reader.IsDBNullAsync(1, cancellationToken).ConfigureAwait(false) ? (decimal?)null : reader.GetDecimal(1);
            var quantity = await reader.IsDBNullAsync(2, cancellationToken).ConfigureAwait(false) ? (int?)null : reader.GetInt32(2);
            states[reader.GetInt32(0)] = new ListingSummaryState(lowestPrice, quantity);
        }

        return states;
    }

    public async Task<int> UpsertAsync(short marketplaceIdentifier, IReadOnlyCollection<ListingSummaryRow> rows, DateTime seenAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return 0;
        }

        var startedAt = timeProvider.GetTimestamp();
        var rowsPerStatement = options.Value.BulkInsertRowsPerStatement;
        var statementCount = 0;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in rows.Chunk(rowsPerStatement))
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = BuildInsertStatement(batch.Length);
#pragma warning restore CA2100
            AddParameters(command, marketplaceIdentifier, batch, seenAtUtc);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            statementCount++;
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var durationMilliseconds = (long)timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;
        LogUpserted(marketplaceIdentifier, rows.Count, statementCount, durationMilliseconds);
        return rows.Count;
    }

    private static string BuildInsertStatement(int rowCount)
    {
        var builder = new StringBuilder(InsertPrefix, InsertPrefix.Length + InsertSuffix.Length + (rowCount * 150));
        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            if (rowIndex > 0)
            {
                builder.Append(", ");
            }

            builder.Append("ROW(");
            for (var parameterIndex = 0; parameterIndex < ParametersPerRow; parameterIndex++)
            {
                builder.Append(parameterIndex == 0 ? string.Empty : ", ");
                builder.Append(string.Create(CultureInfo.InvariantCulture, $"@p{rowIndex}_{parameterIndex}"));
            }

            builder.Append(", @h").Append(rowIndex.ToString(CultureInfo.InvariantCulture)).Append(", @seenAtUtc)");
        }

        return builder.Append(InsertSuffix).ToString();
    }

    private static void AddParameters(MySqlCommand command, short marketplaceIdentifier, ListingSummaryRow[] batch, DateTime seenAtUtc)
    {
        command.Parameters.AddWithValue("@seenAtUtc", seenAtUtc);
        for (var rowIndex = 0; rowIndex < batch.Length; rowIndex++)
        {
            var row = batch[rowIndex];
            var prefix = string.Create(CultureInfo.InvariantCulture, $"@p{rowIndex}_");
            command.Parameters.AddWithValue(prefix + "0", row.VariantIdentifier);
            command.Parameters.AddWithValue(prefix + "1", marketplaceIdentifier);
            command.Parameters.AddWithValue(prefix + "2", (object?)row.LowestPrice ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "3", (object?)row.Quantity ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "4", (object?)row.MedianPrice ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "5", (object?)row.HighestBuyOrderPrice ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "6", (object?)row.SalesCountLast24Hours ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "7", (object?)row.ListingUrl ?? DBNull.Value);
            command.Parameters.AddWithValue(prefix + "8", (object?)row.ReportedAtUtc ?? DBNull.Value);
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@h{rowIndex}"), row.HasChanged ? 1 : 0);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug,
        Message = "Upserted {RowCount} listing summary rows of marketplace {MarketplaceIdentifier} in {StatementCount} statements in {DurationMilliseconds} ms")]
    private partial void LogUpserted(short marketplaceIdentifier, int rowCount, int statementCount, long durationMilliseconds);
}
