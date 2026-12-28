using System.Globalization;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// <see cref="IReferencePriceDailyWriter"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).
/// A day is written in ranges of variants. The table is ordered by variant and then by day, so with a year of history the rows of one
/// day lie on as many pages as there are variants. A range fits into the memory of the server, which then reads each page
/// once; for all variants at once it read them again for each part of the statement, which took over 30 seconds.
/// </summary>
internal sealed class ReferencePriceDailyWriter(MySqlDataSource dataSource) : IReferencePriceDailyWriter
{
    /// <summary>
    /// <c>reference_price_daily</c> of one day (data model section 2.2), by upsert on <c>(variant_identifier, price_date)</c>.
    /// Hourly prices are the <c>reference_price_hourly</c> rows of the day (written only when the price changed). The open is
    /// the previous day's close, else the first hourly price of the day; the close is the last hourly price, else the
    /// previous day's close (carried forward); high and low are the extremes of the hourly prices and the open. A variant
    /// with neither an hourly price, nor a previous row, nor a current reference price older than the end of the day has no
    /// row. <c>listed_value</c>, <c>marketplace_count</c> and <c>total_quantity</c> are the current ones when the day is today, because
    /// they also change while the price does not; otherwise an existing value is kept (the two counts only while the close stays
    /// the same, and they are assigned first because MySQL assigns from left to right), and a new row takes the last hourly counts
    /// or carries the previous day's values forward. Every row written here is our own close, so its <c>history_basis</c> is
    /// <c>Archive</c>, also when it replaces an imported <c>Backcast</c> row; a <c>Backcast</c> close is another source's price, so
    /// it is never carried forward into our archive (decision DATA-10). The final select has no <c>GROUP BY</c>, so the update
    /// clause may name its columns. The hint keeps <c>day_hourly</c> a table with a key on the variant; without it the server
    /// compares every variant with every other one, which took over 200 seconds instead of one for 44,000 variants.
    /// </summary>
    private const string ReferencePriceDailyStatement = """
        INSERT INTO reference_price_daily
            (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis)
        WITH ranked_hourly AS (
            SELECT
                variant_identifier,
                FIRST_VALUE(price) OVER (PARTITION BY variant_identifier ORDER BY bucket_start_utc) AS first_price,
                MAX(price) OVER day_variant AS maximum_price,
                MIN(price) OVER day_variant AS minimum_price,
                price AS last_price,
                marketplace_count AS last_marketplace_count,
                total_quantity AS last_total_quantity,
                ROW_NUMBER() OVER (PARTITION BY variant_identifier ORDER BY bucket_start_utc DESC) AS position_from_last
            FROM reference_price_hourly
            WHERE bucket_start_utc >= @dayStartUtc AND bucket_start_utc < @dayEndUtc AND price IS NOT NULL
                AND variant_identifier BETWEEN @firstVariant AND @lastVariant
            WINDOW day_variant AS (PARTITION BY variant_identifier)
        ),
        day_hourly AS (
            SELECT * FROM ranked_hourly WHERE position_from_last = 1
        ),
        previous_day AS (
            SELECT variant_identifier, close_price, marketplace_count, total_quantity, listed_value
            FROM reference_price_daily
            WHERE price_date = @previousDate AND close_price IS NOT NULL AND history_basis = 'Archive'
                AND variant_identifier BETWEEN @firstVariant AND @lastVariant
        ),
        current_price AS (
            SELECT variant_identifier, price, marketplace_count, total_quantity, listed_value
            FROM reference_prices
            WHERE price IS NOT NULL AND price_changed_at_utc < @dayEndUtc
                AND variant_identifier BETWEEN @firstVariant AND @lastVariant
        ),
        candidate AS (
            SELECT variant_identifier FROM day_hourly
            UNION SELECT variant_identifier FROM previous_day
            UNION SELECT variant_identifier FROM current_price
        ),
        merged AS (
            SELECT /*+ NO_MERGE(day_hourly) */
                candidate.variant_identifier AS variant_identifier,
                COALESCE(previous_day.close_price, day_hourly.first_price, current_price.price) AS open_value,
                day_hourly.maximum_price AS maximum_price,
                day_hourly.minimum_price AS minimum_price,
                COALESCE(day_hourly.last_price, previous_day.close_price, current_price.price) AS close_value,
                COALESCE(IF(@isToday, current_price.marketplace_count, NULL), day_hourly.last_marketplace_count, previous_day.marketplace_count, current_price.marketplace_count) AS marketplace_count,
                COALESCE(IF(@isToday, current_price.total_quantity, NULL), day_hourly.last_total_quantity, previous_day.total_quantity, current_price.total_quantity) AS total_quantity,
                IF(@isToday, COALESCE(current_price.listed_value, previous_day.listed_value, 0),
                    COALESCE(previous_day.listed_value, current_price.listed_value, 0)) AS listed_value
            FROM candidate
            LEFT JOIN day_hourly ON day_hourly.variant_identifier = candidate.variant_identifier
            LEFT JOIN previous_day ON previous_day.variant_identifier = candidate.variant_identifier
            LEFT JOIN current_price ON current_price.variant_identifier = candidate.variant_identifier
        )
        SELECT
            computed.variant_identifier,
            @priceDate,
            computed.open_value,
            GREATEST(computed.open_value, COALESCE(computed.maximum_price, computed.open_value)),
            LEAST(computed.open_value, COALESCE(computed.minimum_price, computed.open_value)),
            computed.close_value,
            computed.marketplace_count,
            computed.total_quantity,
            computed.listed_value,
            'Archive'
        FROM merged AS computed
        WHERE computed.close_value IS NOT NULL
        ON DUPLICATE KEY UPDATE
            marketplace_count = IF(@isToday OR reference_price_daily.history_basis = 'Backcast' OR reference_price_daily.close_price <> computed.close_value, computed.marketplace_count, reference_price_daily.marketplace_count),
            total_quantity = IF(@isToday OR reference_price_daily.history_basis = 'Backcast' OR reference_price_daily.close_price <> computed.close_value, computed.total_quantity, reference_price_daily.total_quantity),
            open_price = computed.open_value,
            high_price = GREATEST(computed.open_value, COALESCE(computed.maximum_price, computed.open_value)),
            low_price = LEAST(computed.open_value, COALESCE(computed.minimum_price, computed.open_value)),
            close_price = computed.close_value,
            listed_value = IF(@isToday OR reference_price_daily.history_basis = 'Backcast', computed.listed_value, reference_price_daily.listed_value),
            history_basis = 'Archive'
        """;

    /// <summary>
    /// Until a variant has its first own close, every day has a <c>Backcast</c> row (decision DATA-10): the one of the day before is
    /// repeated under the same label, because the backcast itself returns to a variant only after its next import.
    /// </summary>
    private const string CarryBackcastForwardStatement = """
        INSERT INTO reference_price_daily
            (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis)
        SELECT previous_day.variant_identifier, @priceDate, previous_day.close_price, previous_day.close_price, previous_day.close_price,
            previous_day.close_price, previous_day.marketplace_count, previous_day.total_quantity, 0, 'Backcast'
        FROM reference_price_daily AS previous_day
        LEFT JOIN reference_price_daily AS same_day
            ON same_day.variant_identifier = previous_day.variant_identifier AND same_day.price_date = @priceDate
        WHERE previous_day.price_date = @previousDate AND previous_day.history_basis = 'Backcast'
            AND previous_day.close_price IS NOT NULL AND same_day.variant_identifier IS NULL
            AND previous_day.variant_identifier BETWEEN @firstVariant AND @lastVariant
        """;

    public async Task<int> ReadLastVariantAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX(identifier), 0) FROM item_variants";
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    public async Task<int> UpsertAsync(DateOnly priceDate, bool isToday, int firstVariant, int lastVariant, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var writtenCount = 0;
        foreach (var statement in (string[])[ReferencePriceDailyStatement, CarryBackcastForwardStatement])
        {
            writtenCount += await WriteRangeAsync(connection, statement, priceDate, isToday, firstVariant, lastVariant, cancellationToken).ConfigureAwait(false);
        }

        return writtenCount;
    }

    private static async Task<int> WriteRangeAsync(
        MySqlConnection connection,
        string statement,
        DateOnly priceDate,
        bool isToday,
        int firstVariant,
        int lastVariant,
        CancellationToken cancellationToken)
    {
        var dayStartUtc = priceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements of this class; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@priceDate", dayStartUtc.Date);
        command.Parameters.AddWithValue("@previousDate", dayStartUtc.Date.AddDays(-1));
        command.Parameters.AddWithValue("@dayStartUtc", dayStartUtc);
        command.Parameters.AddWithValue("@dayEndUtc", dayStartUtc.AddDays(1));
        command.Parameters.AddWithValue("@isToday", isToday);
        command.Parameters.AddWithValue("@firstVariant", firstVariant);
        command.Parameters.AddWithValue("@lastVariant", lastVariant);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
