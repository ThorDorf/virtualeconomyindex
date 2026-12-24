using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary><see cref="ISourceHistoryImportStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
public sealed class SourceHistoryImportStore(MySqlDataSource dataSource) : ISourceHistoryImportStore
{
    /// <summary>The <c>job_state</c> row that keeps the progress between runs. It is not a job, so the runner never runs or changes it.</summary>
    internal const string ProgressName = "SourceHistoryImportProgress";

    private const string GameStatement = "SELECT identifier, slug, source_game_key FROM games WHERE slug = @gameSlug AND source_game_key IS NOT NULL";

    private const string VariantsStatement = """
        SELECT variant.identifier, variant.item_identifier, variant.market_hash_name,
            variant.identifier <=> item.default_variant_identifier, container.identifier, COALESCE(reference_price.listed_value, 0),
            EXISTS (SELECT 1 FROM index_constituents AS constituent WHERE constituent.variant_identifier = variant.identifier),
            COALESCE(listed.marketplace_count, 0), COALESCE(sold.traded_value, 0)
        FROM item_variants AS variant
        JOIN items AS item ON item.identifier = variant.item_identifier
        LEFT JOIN containers AS container ON container.item_identifier = item.identifier
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
        LEFT JOIN (
            SELECT summary.variant_identifier, COUNT(*) AS marketplace_count
            FROM marketplace_listing_summaries AS summary
            JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.is_displayed = 1
            WHERE summary.lowest_price IS NOT NULL
            GROUP BY summary.variant_identifier
        ) AS listed ON listed.variant_identifier = variant.identifier
        LEFT JOIN (
            SELECT statistic.variant_identifier, MAX(statistic.volume * statistic.average_price) AS traded_value
            FROM source_sales_statistics AS statistic
            WHERE statistic.window_days = 30
            GROUP BY statistic.variant_identifier
        ) AS sold ON sold.variant_identifier = variant.identifier
        WHERE variant.game_identifier = @gameIdentifier AND variant.market_hash_name IS NOT NULL
        """;

    private const string VariantsOfOtherGameStatement = """
        WITH candidate AS (
            SELECT variant.identifier, variant.item_identifier, variant.market_hash_name,
                COALESCE(sold.sale_count, 0) AS sale_count,
                COALESCE(reference_price.listed_value, 0) AS listed_value,
                ROW_NUMBER() OVER (ORDER BY COALESCE(reference_price.listed_value, 0) DESC, variant.identifier) AS listed_place
            FROM item_variants AS variant
            JOIN items AS item ON item.identifier = variant.item_identifier AND item.default_variant_identifier = variant.identifier
            LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
            LEFT JOIN (
                SELECT statistic.variant_identifier, MAX(statistic.volume) AS sale_count
                FROM source_sales_statistics AS statistic
                WHERE statistic.window_days = 30
                GROUP BY statistic.variant_identifier
            ) AS sold ON sold.variant_identifier = variant.identifier
            WHERE variant.game_identifier = @gameIdentifier AND variant.market_hash_name IS NOT NULL
        ),
        placed AS (
            SELECT candidate.*, listed_value > 0 AND listed_place <= @mostListedCount AS is_most_listed FROM candidate
        )
        SELECT identifier, item_identifier, market_hash_name, sale_count, listed_value, is_most_listed
        FROM placed
        WHERE is_most_listed OR sale_count > 0
        ORDER BY is_most_listed DESC, sale_count DESC, identifier
        LIMIT @maximumCount
        """;

    private const string CohortsStatement = """
        SELECT identifier, status, size_limit
        FROM release_cohorts
        WHERE status IN ('Open', 'Planned')
        ORDER BY cohort_number
        """;

    private const string OpenPagesStatement = """
        SELECT page.page_type, page.entity_identifier, page.release_priority
        FROM page_index_states AS page
        JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier AND cohort.status = 'Open'
        WHERE page.game_identifier = @gameIdentifier AND page.page_type IN ('Item', 'Variant', 'Container')
            AND page.entity_identifier IS NOT NULL
        """;

    private const string NextPagesStatement = """
        SELECT page.page_type, page.entity_identifier, page.release_priority
        FROM page_index_states AS page
        WHERE page.game_identifier = @gameIdentifier AND page.page_type IN ('Item', 'Variant', 'Container')
            AND page.entity_identifier IS NOT NULL AND page.cohort_identifier IS NULL AND page.pruned_at_utc IS NULL
            AND page.release_priority > 0
        ORDER BY page.release_priority DESC, page.identifier
        LIMIT @sizeLimit
        """;

    private const string ReadProgressStatement = "SELECT saved_state FROM job_state WHERE job_name = @jobName";

    private const string WriteProgressStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @progress, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @progress, updated_at_utc = @nowUtc
        """;

    private const string WriteOutfitStatement = """
        UPDATE items AS item
        JOIN item_variants AS variant ON variant.item_identifier = item.identifier
        SET item.attributes = JSON_MERGE_PATCH(item.attributes, @outfit)
        WHERE variant.identifier = @variantIdentifier AND item.attributes IS NOT NULL
        """;

    public async Task<ImportGame?> ReadGameAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var games = await ReadAsync(
            GameStatement,
            command => command.Parameters.AddWithValue("@gameSlug", gameSlug),
            reader => new ImportGame(reader.GetInt16(0), reader.GetString(1), reader.GetString(2)),
            cancellationToken).ConfigureAwait(false);
        return games.Count == 0 ? null : games[0];
    }

    public async Task<IReadOnlyList<ImportVariant>> ReadVariantsAsync(short gameIdentifier, CancellationToken cancellationToken) =>
        await ReadAsync(
            VariantsStatement,
            command => command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier),
            reader => new ImportVariant(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture) != 0,
                reader.IsDBNull(4) ? null : reader.GetInt32(4),
                reader.GetDecimal(5),
                Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture) != 0,
                reader.GetInt32(7),
                reader.GetDecimal(8)),
            cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<ImportVariant>> ReadVariantsOfOtherGameAsync(short gameIdentifier, int mostListedCount, int maximumCount, CancellationToken cancellationToken) =>
        await ReadAsync(
            VariantsOfOtherGameStatement,
            command =>
            {
                command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
                command.Parameters.AddWithValue("@mostListedCount", mostListedCount);
                command.Parameters.AddWithValue("@maximumCount", maximumCount);
            },
            reader => new ImportVariant(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), IsDefaultVariant: true, ContainerIdentifier: null, reader.GetDecimal(4))
            {
                SaleCount = Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture),
                IsMostListed = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture) == 1,
            },
            cancellationToken).ConfigureAwait(false);

    public async Task<CohortPages> ReadCohortPagesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var cohorts = await ReadAsync(
            CohortsStatement,
            _ => { },
            reader => (Identifier: reader.GetInt16(0), Status: reader.GetString(1), SizeLimit: reader.GetInt32(2)),
            cancellationToken).ConfigureAwait(false);
        var open = cohorts.Where(cohort => cohort.Status == "Open").ToList();
        var next = cohorts.Where(cohort => cohort.Status == "Planned").Take(1).ToList();

        var pages = await ReadPagesAsync(OpenPagesStatement, gameIdentifier, null, isInOpenCohort: true, cancellationToken).ConfigureAwait(false);
        if (next.Count > 0)
        {
            pages.AddRange(await ReadPagesAsync(NextPagesStatement, gameIdentifier, next[0].SizeLimit, isInOpenCohort: false, cancellationToken).ConfigureAwait(false));
        }

        // The first part names the walk order: a new name starts every walk again, and series imported recently are passed.
        var key = string.Create(
            CultureInfo.InvariantCulture,
            $"order:traded-value,related-series;open:{string.Join(',', open.Select(cohort => cohort.Identifier))};next:{string.Join(',', next.Select(cohort => cohort.Identifier))}");
        return new CohortPages(key, pages);
    }

    public async Task<IReadOnlySet<int>> ReadFreshVariantsAsync(
        string sourceName,
        IReadOnlyList<int> variantIdentifiers,
        DateTime importedSinceUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        if (variantIdentifiers.Count == 0)
        {
            return new HashSet<int>();
        }

        // One primary-key lookup per variant: every import writes the whole series, so the newest day carries the import time.
        var statement = new StringBuilder("""
            SELECT variant.identifier
            FROM item_variants AS variant
            WHERE (SELECT daily.imported_at_utc FROM source_price_daily AS daily
                WHERE daily.variant_identifier = variant.identifier AND daily.source_name = @sourceName
                ORDER BY daily.price_date DESC LIMIT 1) >= @importedSinceUtc
                AND variant.identifier IN (
            """);
        for (var index = 0; index < variantIdentifiers.Count; index++)
        {
            statement.Append(index == 0 ? string.Empty : ", ").Append(CultureInfo.InvariantCulture, $"@variant{index}");
        }

        var fresh = await ReadAsync(
            statement.Append(')').ToString(),
            command =>
            {
                command.Parameters.AddWithValue("@sourceName", sourceName);
                command.Parameters.AddWithValue("@importedSinceUtc", importedSinceUtc);
                for (var index = 0; index < variantIdentifiers.Count; index++)
                {
                    command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@variant{index}"), variantIdentifiers[index]);
                }
            },
            reader => reader.GetInt32(0),
            cancellationToken).ConfigureAwait(false);
        return fresh.ToHashSet();
    }

    public async Task WriteOutfitAsync(int variantIdentifier, SourceItemOutfit outfit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(outfit);

        // The names are those of SteamGameItem. A null takes the old value away.
        var patch = GameAttributeSerializer.Serialize(new { outfit.Hero, outfit.SetName, SetParts = outfit.SetParts.Count == 0 ? null : outfit.SetParts });
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteOutfitStatement;
        command.Parameters.AddWithValue("@outfit", patch);
        command.Parameters.AddWithValue("@variantIdentifier", variantIdentifier);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<string?> ReadProgressAsync(CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(
            ReadProgressStatement,
            command => command.Parameters.AddWithValue("@jobName", ProgressName),
            reader => reader.IsDBNull(0) ? null : reader.GetString(0),
            cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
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

    private Task<List<CohortPage>> ReadPagesAsync(string statement, short gameIdentifier, int? sizeLimit, bool isInOpenCohort, CancellationToken cancellationToken) =>
        ReadAsync(
            statement,
            command =>
            {
                command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
                if (sizeLimit is { } limit)
                {
                    command.Parameters.AddWithValue("@sizeLimit", limit);
                }
            },
            reader => new CohortPage(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2), isInOpenCohort),
            cancellationToken);

    private async Task<List<TRow>> ReadAsync<TRow>(
        string statement,
        Action<MySqlCommand> addParameters,
        Func<MySqlDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements of this class, or an IN list of parameter names; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        addParameters(command);
        var rows = new List<TRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(map(reader));
        }

        return rows;
    }
}
