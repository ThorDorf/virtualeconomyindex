using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>The statements of <see cref="CollectedHistoryLoadJob"/> that no shared writer has (rule 4).</summary>
public sealed class CollectedHistoryStore(MySqlDataSource dataSource)
{
    /// <summary>The <c>job_state</c> row that keeps the progress. It is not a job, so the runner never runs or changes it.</summary>
    internal const string ProgressName = "CollectedHistoryProgress";

    private const string ReadProgressStatement = "SELECT saved_state FROM job_state WHERE job_name = @jobName AND saved_state IS NOT NULL";

    private const string WriteProgressStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @progress, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @progress, updated_at_utc = @nowUtc
        """;

    private const string MappedVariantsPrefix = """
        SELECT mapping.external_item_identifier, mapping.variant_identifier
        FROM marketplace_variant_mappings AS mapping
        JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = @marketplaceSlug
        WHERE mapping.external_item_identifier IN (
        """;

    private const string StoredSeriesPrefix = """
        SELECT variant_identifier, MIN(price_date), MAX(price_date), COUNT(*)
        FROM source_price_daily
        WHERE source_name = @sourceName AND variant_identifier IN (
        """;

    /// <summary>The variants with these item identifiers at the marketplace.</summary>
    public async Task<IReadOnlyDictionary<string, long>> ReadMappedVariantsAsync(string marketplaceSlug, IReadOnlyList<string> externalIdentifiers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(externalIdentifiers);
        var rows = await ReadAsync(
            MappedVariantsPrefix,
            string.Empty,
            externalIdentifiers,
            command => command.Parameters.AddWithValue("@marketplaceSlug", marketplaceSlug),
            reader => (Key: reader.GetString(0), Variant: (long)reader.GetInt32(1)),
            cancellationToken).ConfigureAwait(false);
        var variants = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var (key, variant) in rows)
        {
            variants.TryAdd(key, variant);
        }

        return variants;
    }

    /// <summary>The first day, the last day and the number of days the source already has of these variants.</summary>
    public async Task<IReadOnlyDictionary<int, (DateOnly FirstDay, DateOnly LastDay, long DayCount)>> ReadStoredSeriesAsync(string sourceName, IReadOnlyList<int> variantIdentifiers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var rows = await ReadAsync(
            StoredSeriesPrefix,
            " GROUP BY variant_identifier",
            variantIdentifiers,
            command => command.Parameters.AddWithValue("@sourceName", sourceName),
            reader => (Variant: reader.GetInt32(0), FirstDay: DateOnly.FromDateTime(reader.GetDateTime(1)), LastDay: DateOnly.FromDateTime(reader.GetDateTime(2)), DayCount: reader.GetInt64(3)),
            cancellationToken).ConfigureAwait(false);
        return rows.ToDictionary(row => row.Variant, row => (row.FirstDay, row.LastDay, row.DayCount));
    }

    public async Task<string?> ReadProgressAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReadProgressStatement;
        command.Parameters.AddWithValue("@jobName", ProgressName);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    public async Task WriteProgressAsync(string progress, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteProgressStatement;
        command.Parameters.AddWithValue("@jobName", ProgressName);
        command.Parameters.AddWithValue("@progress", progress);
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<TRow>> ReadAsync<TValue, TRow>(
        string prefix,
        string suffix,
        IReadOnlyList<TValue> values,
        Action<MySqlCommand> addParameters,
        Func<MySqlDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        var rows = new List<TRow>();
        if (values.Count == 0)
        {
            return rows;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        addParameters(command);
        var statement = new StringBuilder(prefix);
        for (var index = 0; index < values.Count; index++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@value{index}");
            statement.Append(index == 0 ? string.Empty : ", ").Append(name);
            command.Parameters.AddWithValue(name, values[index]);
        }

#pragma warning disable CA2100 // Constant statements of this class and generated parameter names; every value is a parameter.
        command.CommandText = statement.Append(')').Append(suffix).ToString();
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(map(reader));
        }

        return rows;
    }
}
