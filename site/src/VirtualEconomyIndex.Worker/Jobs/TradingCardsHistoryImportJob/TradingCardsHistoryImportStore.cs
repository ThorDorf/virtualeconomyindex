using System.Globalization;
using System.Text.Json;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

/// <summary>Which days of a card game are imported.</summary>
/// <param name="NextDay">The day to read next; the import goes forward in time.</param>
/// <param name="LastDay">The newest day to read.</param>
/// <param name="FailedAttempts">Runs that started the next day and did not finish it.</param>
/// <param name="RefusedUntilUtc">Set when the source refused its archive; nothing is asked before.</param>
public sealed record HistoryImportProgress(DateOnly NextDay, DateOnly LastDay, int FailedAttempts, DateTime? RefusedUntilUtc = null);

/// <summary>The reads and the progress row of <see cref="TradingCardsHistoryImportJob"/>, with parameterised statements (rule 4).</summary>
public sealed class TradingCardsHistoryImportStore(MySqlDataSource dataSource)
{
    /// <summary>The main finish of every card, the first followed card first; the other finishes collect their history from now on.</summary>
    private const string MainVariantsStatement = """
        SELECT mapping.external_item_identifier, mapping.variant_identifier
        FROM items AS item
        JOIN games AS game ON game.identifier = item.game_identifier AND game.slug = @gameSlug
        JOIN marketplaces AS marketplace ON marketplace.slug = @marketplaceSlug
        JOIN marketplace_variant_mappings AS mapping ON mapping.variant_identifier = item.default_variant_identifier
            AND mapping.marketplace_identifier = marketplace.identifier
        WHERE @sealedKinds IS NULL OR JSON_CONTAINS(@sealedKinds, JSON_EXTRACT(item.attributes, '$.sealedKind'))
        ORDER BY item.identifier
        """;

    private const string MainVariantsByProductStatement = """
        SELECT CONCAT(JSON_UNQUOTE(JSON_EXTRACT(variant.attributes, @productPath)), ':', @finish), variant.identifier
        FROM items AS item
        JOIN games AS game ON game.identifier = item.game_identifier AND game.slug = @gameSlug
        JOIN item_variants AS variant ON variant.identifier = item.default_variant_identifier
        WHERE JSON_TYPE(JSON_EXTRACT(variant.attributes, @productPath)) = 'INTEGER'
        ORDER BY item.identifier
        """;

    private const string CatalogueIsReadyStatement = "SELECT COUNT(*) FROM job_state WHERE job_name = @jobName AND has_pending_work = 0 AND last_completed_at_utc IS NOT NULL";

    private const string ReadProgressStatement = "SELECT saved_state FROM job_state WHERE job_name = @jobName AND saved_state IS NOT NULL";

    private const string WriteProgressStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @progress, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @progress, updated_at_utc = @nowUtc
        """;

    /// <summary>The variants by their identifier at the source, each with its place in the order in which the site began to follow them, from 0. With kinds, only the sealed products of those.</summary>
    public async Task<IReadOnlyDictionary<string, (int Variant, int Place)>> ReadMainVariantsAsync(string gameSlug, string marketplaceSlug, ICollection<string> sealedKinds, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = MainVariantsStatement;
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.Parameters.AddWithValue("@marketplaceSlug", marketplaceSlug);
        command.Parameters.AddWithValue("@sealedKinds", sealedKinds.Count == 0 ? DBNull.Value : JsonSerializer.Serialize(sealedKinds));
        return await ReadVariantsAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The main variants of a game that keeps the TCGplayer product in the attributes of the variant.</summary>
    public async Task<IReadOnlyDictionary<string, (int Variant, int Place)>> ReadMainVariantsByProductAsync(string gameSlug, string productAttribute, string finish, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = MainVariantsByProductStatement;
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.Parameters.AddWithValue("@productPath", "$." + productAttribute);
        command.Parameters.AddWithValue("@finish", finish);
        return await ReadVariantsAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyDictionary<string, (int Variant, int Place)>> ReadVariantsAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var variants = new Dictionary<string, (int Variant, int Place)>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants[reader.GetString(0)] = (reader.GetInt32(1), variants.Count);
        }

        return variants;
    }

    /// <summary>Whether the last card import ran to its end; a card added after a day is read never gets that day.</summary>
    public async Task<bool> IsCatalogueReadyAsync(string catalogueJobName, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CatalogueIsReadyStatement;
        command.Parameters.AddWithValue("@jobName", catalogueJobName);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) > 0;
    }

    public async Task<HistoryImportProgress?> ReadProgressAsync(string progressName, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReadProgressStatement;
        command.Parameters.AddWithValue("@jobName", progressName);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is string progress
            ? JsonSerializer.Deserialize<HistoryImportProgress>(progress)
            : null;
    }

    public async Task WriteProgressAsync(string progressName, HistoryImportProgress progress, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteProgressStatement;
        command.Parameters.AddWithValue("@jobName", progressName);
        command.Parameters.AddWithValue("@progress", JsonSerializer.Serialize(progress));
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
