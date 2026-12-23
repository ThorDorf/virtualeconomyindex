using System.Text.Json;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

/// <summary>The item whose history is imported next.</summary>
public sealed record NextHistoryItem(int VariantIdentifier, int ItemIdentifier);

/// <summary>The reads and the progress row of <see cref="RuneScapeHistoryImportJob"/>, with parameterised statements (rule 4).</summary>
public sealed class RuneScapeHistoryImportStore(MySqlDataSource dataSource)
{
    /// <summary>After the name of the game: the <c>job_state</c> row with the variants the source had no history for. It is not a job, so the runner never runs or changes it.</summary>
    internal const string ProgressNameEnding = "HistoryImportProgress";

    /// <summary>After the name of the game: the <c>job_state</c> row with the variants whose request failed; it counts until a day passed without a failure.</summary>
    internal const string FailedNameEnding = "HistoryImportFailed";

    /// <summary>After the name of the game, with the number behind it: the <c>job_state</c> row whose creation is the first run of that version of the import.</summary>
    internal const string VersionNameEnding = "HistoryImportVersion";

    /// <summary>After the name of the game: the <c>job_state</c> row with the whole days that were imported, as day numbers.</summary>
    internal const string DaysNameEnding = "HistoryImportDays";

    /// <summary>After the name of the game: the <c>job_state</c> row with the days whose request failed; it counts until a day passed without a failure.</summary>
    internal const string FailedDaysNameEnding = "HistoryImportFailedDays";

    private const string VariantsStatement = """
        SELECT mapping.external_item_identifier, mapping.variant_identifier
        FROM marketplace_variant_mappings AS mapping
        JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = @marketplaceSlug
        """;

    /// <summary>The items on the price list pages first, then those with the most traded value; one that has a series, or for which the source had none, is passed.</summary>
    private const string NextItemStatement = """
        SELECT leading_item.variant_identifier, leading_item.external_item_identifier
        FROM (
            SELECT mapping.variant_identifier, mapping.external_item_identifier, item.name MEMBER OF(CAST(@listedNames AS JSON)) AS is_listed,
                COALESCE(summary.lowest_price * summary.sales_count_last_24_hours, 0) AS traded_value,
                summary.lowest_price IS NOT NULL AS has_price
            FROM marketplace_variant_mappings AS mapping
            JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = @marketplaceSlug
            JOIN item_variants AS variant ON variant.identifier = mapping.variant_identifier
            JOIN items AS item ON item.identifier = variant.item_identifier
            LEFT JOIN marketplace_listing_summaries AS summary ON summary.variant_identifier = mapping.variant_identifier
                AND summary.marketplace_identifier = mapping.marketplace_identifier
            HAVING is_listed OR has_price
            ORDER BY is_listed DESC, traded_value DESC, mapping.variant_identifier
            LIMIT @maximumItems
        ) AS leading_item
        WHERE NOT EXISTS (SELECT 1 FROM source_price_daily AS daily WHERE daily.variant_identifier = leading_item.variant_identifier AND daily.source_name = @sourceName AND daily.imported_at_utc >= @importedSinceUtc)
            AND NOT JSON_CONTAINS(@withoutHistory, CAST(leading_item.variant_identifier AS JSON))
        ORDER BY leading_item.is_listed DESC, leading_item.traded_value DESC, leading_item.variant_identifier
        LIMIT 1
        """;

    private const string ReadProgressStatement = "SELECT saved_state FROM job_state WHERE job_name = @jobName AND saved_state IS NOT NULL AND updated_at_utc >= @updatedSinceUtc";

    private const string WriteProgressStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @progress, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @progress, updated_at_utc = @nowUtc
        """;

    private const string StartVersionStatement = """
        INSERT IGNORE INTO job_state (job_name, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, 0, 0, @nowUtc, @nowUtc);
        SELECT created_at_utc FROM job_state WHERE job_name = @jobName
        """;

    public async Task<NextHistoryItem?> ReadNextAsync(string gameName, string sourceName, string marketplaceSlug, int maximumItems, string listedNames, int importVersion, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var withoutHistory = await ReadListAsync(gameName + ProgressNameEnding, DateTime.UnixEpoch, cancellationToken).ConfigureAwait(false);
        var failed = await ReadListAsync(gameName + FailedNameEnding, nowUtc.AddDays(-1), cancellationToken).ConfigureAwait(false);
        var importedSinceUtc = importVersion == 1 ? DateTime.UnixEpoch : await StartVersionAsync(gameName, importVersion, nowUtc, cancellationToken).ConfigureAwait(false);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = NextItemStatement;
        command.Parameters.AddWithValue("@marketplaceSlug", marketplaceSlug);
        command.Parameters.AddWithValue("@maximumItems", maximumItems);
        command.Parameters.AddWithValue("@listedNames", listedNames);
        command.Parameters.AddWithValue("@sourceName", sourceName);
        command.Parameters.AddWithValue("@importedSinceUtc", importedSinceUtc);
        command.Parameters.AddWithValue("@withoutHistory", JsonSerializer.Serialize(withoutHistory.Union(failed)));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? new NextHistoryItem(reader.GetInt32(0), int.Parse(reader.GetString(1), System.Globalization.CultureInfo.InvariantCulture))
            : null;
    }

    /// <summary>The moment this version of the import ran first; the first call writes it down.</summary>
    private async Task<DateTime> StartVersionAsync(string gameName, int importVersion, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = StartVersionStatement;
        command.Parameters.AddWithValue("@jobName", gameName + VersionNameEnding + importVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Imported rows carry whole seconds, so those of this very run must not count as older.
        command.Parameters.AddWithValue("@nowUtc", new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc));
        return (DateTime)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!;
    }

    /// <summary>The newest day from <paramref name="firstDay"/> to <paramref name="lastDay"/> that was not imported as a whole yet.</summary>
    public async Task<DateOnly?> ReadNextDayAsync(string gameName, DateOnly firstDay, DateOnly lastDay, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var imported = await ReadListAsync(gameName + DaysNameEnding, DateTime.UnixEpoch, cancellationToken).ConfigureAwait(false);
        var failed = await ReadListAsync(gameName + FailedDaysNameEnding, nowUtc.AddDays(-1), cancellationToken).ConfigureAwait(false);
        var passed = imported.Union(failed).ToHashSet();
        for (var day = lastDay; day >= firstDay; day = day.AddDays(-1))
        {
            if (!passed.Contains(day.DayNumber))
            {
                return day;
            }
        }

        return null;
    }

    /// <summary>The variants of the exchange by the item identifier of the source.</summary>
    public async Task<IReadOnlyDictionary<int, int>> ReadVariantsAsync(string marketplaceSlug, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = VariantsStatement;
        command.Parameters.AddWithValue("@marketplaceSlug", marketplaceSlug);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<int, int> variants = [];
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants[int.Parse(reader.GetString(0), System.Globalization.CultureInfo.InvariantCulture)] = reader.GetInt32(1);
        }

        return variants;
    }

    /// <summary>Remembers that the prices of every item on the day are stored.</summary>
    public Task AddDayAsync(string gameName, DateOnly day, DateTime nowUtc, CancellationToken cancellationToken) =>
        AddToListAsync(gameName + DaysNameEnding, DateTime.UnixEpoch, day.DayNumber, nowUtc, cancellationToken);

    /// <summary>Passes the day until a day went by without a failure.</summary>
    public Task AddFailedDayAsync(string gameName, DateOnly day, DateTime nowUtc, CancellationToken cancellationToken) =>
        AddToListAsync(gameName + FailedDaysNameEnding, nowUtc.AddDays(-1), day.DayNumber, nowUtc, cancellationToken);

    /// <summary>Remembers that the source has no history of the variant, so that it is requested only once.</summary>
    public Task AddWithoutHistoryAsync(string gameName, int variantIdentifier, DateTime nowUtc, CancellationToken cancellationToken) =>
        AddToListAsync(gameName + ProgressNameEnding, DateTime.UnixEpoch, variantIdentifier, nowUtc, cancellationToken);

    /// <summary>Passes the variant until a day went by without a failure.</summary>
    public Task AddFailedAsync(string gameName, int variantIdentifier, DateTime nowUtc, CancellationToken cancellationToken) =>
        AddToListAsync(gameName + FailedNameEnding, nowUtc.AddDays(-1), variantIdentifier, nowUtc, cancellationToken);

    private async Task AddToListAsync(string name, DateTime updatedSinceUtc, int entry, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var entries = await ReadListAsync(name, updatedSinceUtc, cancellationToken).ConfigureAwait(false);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteProgressStatement;
        command.Parameters.AddWithValue("@jobName", name);
        command.Parameters.AddWithValue("@progress", JsonSerializer.Serialize(entries.Append(entry).Distinct()));
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<int>> ReadListAsync(string name, DateTime updatedSinceUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReadProgressStatement;
        command.Parameters.AddWithValue("@jobName", name);
        command.Parameters.AddWithValue("@updatedSinceUtc", updatedSinceUtc);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is string progress
            ? JsonSerializer.Deserialize<List<int>>(progress) ?? []
            : [];
    }
}
