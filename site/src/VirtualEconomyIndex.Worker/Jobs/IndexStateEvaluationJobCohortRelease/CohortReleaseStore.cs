using System.Globalization;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary><see cref="ICohortReleaseStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class CohortReleaseStore(MySqlDataSource dataSource) : ICohortReleaseStore
{
    private const string CohortsStatement =
        "SELECT identifier, cohort_number, size_limit, status, opened_at_utc, page_count FROM release_cohorts ORDER BY cohort_number";

    private const string NewestChecksStatement = """
        SELECT newest.cohort_identifier, newest.check_date, newest.decision
        FROM indexation_checks AS newest
        WHERE newest.check_date = (SELECT MAX(other.check_date) FROM indexation_checks AS other WHERE other.cohort_identifier = newest.cohort_identifier)
        """;

    private const string CloseStatement = "UPDATE release_cohorts SET status = 'Closed' WHERE identifier = @cohort AND status = 'Open'";

    private const string OpenStatement =
        "UPDATE release_cohorts SET status = 'Open', opened_at_utc = @nowUtc WHERE identifier = @cohort AND status = 'Planned'";

    private const string ReleasesStatement = """
        SELECT identifier FROM game_updates
        WHERE published_at_utc >= @publishedFromUtc AND published_at_utc <= @nowUtc AND status <> 'Ignored'
        ORDER BY published_at_utc, identifier
        """;

    private const string ReleaseDayCountStatement = "SELECT COUNT(*) FROM page_index_states WHERE game_update_identifier = @gameUpdate";

    private const string ReleaseDayPagesStatement = """
        SELECT page.identifier
        FROM page_index_states AS page
        WHERE page.cohort_identifier IS NULL AND page.pruned_at_utc IS NULL
            AND ((page.page_type = 'Update' AND page.entity_identifier = @gameUpdate)
                OR EXISTS (SELECT 1 FROM game_update_entities AS entity
                    WHERE entity.game_update_identifier = @gameUpdate
                        AND entity.entity_type = page.page_type AND entity.entity_identifier = page.entity_identifier))
        ORDER BY page.release_priority DESC, page.identifier
        LIMIT @limit
        """;

    private const string AdmittedByTypeStatement = """
        SELECT page_type, COUNT(*) FROM page_index_states
        WHERE cohort_identifier = @cohort AND game_update_identifier IS NULL
        GROUP BY page_type
        """;

    private const string PageCountStatement = "UPDATE release_cohorts SET page_count = page_count + @added WHERE identifier = @cohort";

    public async Task<IReadOnlyList<CohortRow>> ReadCohortsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new MySqlCommand(CohortsStatement, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<CohortRow>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new CohortRow(
                reader.GetInt16(0),
                reader.GetInt16(1),
                reader.GetInt32(2),
                Enum.Parse<ReleaseCohortStatus>(reader.GetString(3)),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                reader.GetInt32(5)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<CohortCheck>> ReadNewestChecksAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new MySqlCommand(NewestChecksStatement, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<CohortCheck>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new CohortCheck(
                reader.GetInt16(0),
                DateOnly.FromDateTime(reader.GetDateTime(1)),
                Enum.Parse<IndexationCheckDecision>(reader.GetString(2))));
        }

        return rows;
    }

    public async Task ApplyOpeningAsync(CohortOpening opening, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(opening);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (opening.Close is { } closing)
        {
            await using var close = new MySqlCommand(CloseStatement, connection, transaction);
            close.Parameters.AddWithValue("@cohort", closing.Identifier);
            await close.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var open = new MySqlCommand(OpenStatement, connection, transaction);
        open.Parameters.AddWithValue("@cohort", opening.Open.Identifier);
        open.Parameters.AddWithValue("@nowUtc", nowUtc);
        await open.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<int>> ReadReleasesAsync(DateTime publishedFromUtc, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new MySqlCommand(ReleasesStatement, connection);
        command.Parameters.AddWithValue("@publishedFromUtc", publishedFromUtc);
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        return await ReadIdentifiersAsync(command, cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> AdmitReleaseDayPagesAsync(int gameUpdateIdentifier, short cohortIdentifier, int maximumPages, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var count = new MySqlCommand(ReleaseDayCountStatement, connection);
        count.Parameters.AddWithValue("@gameUpdate", gameUpdateIdentifier);
        var places = maximumPages - Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
        if (places <= 0)
        {
            return 0;
        }

        await using var select = new MySqlCommand(ReleaseDayPagesStatement, connection);
        select.Parameters.AddWithValue("@gameUpdate", gameUpdateIdentifier);
        select.Parameters.AddWithValue("@limit", places);
        var pages = await ReadIdentifiersAsync(select, cancellationToken).ConfigureAwait(false);
        return await SetCohortAsync(connection, null, cohortIdentifier, pages, gameUpdateIdentifier, nowUtc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyDictionary<string, int>> ReadAdmittedByTypeAsync(short cohortIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = new MySqlCommand(AdmittedByTypeStatement, connection);
        command.Parameters.AddWithValue("@cohort", cohortIdentifier);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            counts[reader.GetString(0)] = reader.GetInt32(1);
        }

        return counts;
    }

    public async Task<IReadOnlyList<CohortCandidate>> ReadCandidatesAsync(
        IReadOnlyList<string> pageTypes,
        int minimumInboundLinks,
        decimal variantMinimumMedianPrice,
        DateOnly medianFromDate,
        DateOnly today,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pageTypes);
        if (pageTypes.Count == 0)
        {
            return [];
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var typeNames = new List<string>();
        for (var index = 0; index < pageTypes.Count; index++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@pageType{index}");
            typeNames.Add(name);
            command.Parameters.AddWithValue(name, pageTypes[index]);
        }

        // The median is the middle close, or the mean of the two middle closes, of the days from @medianFromDate to yesterday.
#pragma warning disable CA2100 // Only parameter names are inserted; every value is a parameter.
        command.CommandText = $"""
            SELECT page.identifier, page.page_type
            FROM page_index_states AS page
            WHERE page.cohort_identifier IS NULL AND page.passes_data_quality = 1 AND page.pruned_at_utc IS NULL
                AND page.inbound_link_count >= @minimumInboundLinks
                AND page.page_type IN ({string.Join(", ", typeNames)})
                AND (page.page_type <> 'Variant'
                    OR EXISTS (SELECT 1 FROM item_variants AS variant
                        JOIN items AS item ON item.identifier = variant.item_identifier
                        JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
                        WHERE variant.identifier = page.entity_identifier AND item_class.class_key IN ('Knife', 'Gloves'))
                    OR (SELECT AVG(ranked.close_price)
                        FROM (SELECT daily.close_price,
                                ROW_NUMBER() OVER (ORDER BY daily.close_price) AS place,
                                COUNT(*) OVER () AS close_count
                            FROM reference_price_daily AS daily
                            WHERE daily.variant_identifier = page.entity_identifier
                                AND daily.price_date >= @medianFromDate AND daily.price_date < @today
                                AND daily.close_price IS NOT NULL) AS ranked
                        WHERE ranked.place IN (FLOOR((ranked.close_count + 1) / 2), FLOOR((ranked.close_count + 2) / 2))) > @variantMinimumMedianPrice)
            ORDER BY page.release_priority DESC, page.identifier
            LIMIT @limit
            """;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@minimumInboundLinks", minimumInboundLinks);
        command.Parameters.AddWithValue("@variantMinimumMedianPrice", variantMinimumMedianPrice);
        command.Parameters.AddWithValue("@medianFromDate", medianFromDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@today", today.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@limit", limit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var candidates = new List<CohortCandidate>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            candidates.Add(new CohortCandidate(reader.GetInt32(0), reader.GetString(1)));
        }

        return candidates;
    }

    public async Task<int> AdmitAsync(short cohortIdentifier, IReadOnlyList<int> pageIdentifiers, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pageIdentifiers);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var added = await SetCohortAsync(connection, transaction, cohortIdentifier, pageIdentifiers, null, nowUtc, cancellationToken).ConfigureAwait(false);
        await using var pageCount = new MySqlCommand(PageCountStatement, connection, transaction);
        pageCount.Parameters.AddWithValue("@added", added);
        pageCount.Parameters.AddWithValue("@cohort", cohortIdentifier);
        await pageCount.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return added;
    }

    /// <summary>The only statement that sets <c>cohort_identifier</c>; its <c>WHERE</c> clause requires it to be null.</summary>
    private static async Task<int> SetCohortAsync(
        MySqlConnection connection,
        MySqlTransaction? transaction,
        short cohortIdentifier,
        IReadOnlyList<int> pageIdentifiers,
        int? gameUpdateIdentifier,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (pageIdentifiers.Count == 0)
        {
            return 0;
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var names = new List<string>();
        for (var index = 0; index < pageIdentifiers.Count; index++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@page{index}");
            names.Add(name);
            command.Parameters.AddWithValue(name, pageIdentifiers[index]);
        }

#pragma warning disable CA2100 // Only parameter names are inserted; every value is a parameter.
        command.CommandText = $"""
            UPDATE page_index_states
            SET cohort_identifier = @cohort, released_at_utc = @nowUtc, game_update_identifier = COALESCE(@gameUpdate, game_update_identifier)
            WHERE cohort_identifier IS NULL AND identifier IN ({string.Join(", ", names)})
            """;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@cohort", cohortIdentifier);
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        command.Parameters.AddWithValue("@gameUpdate", gameUpdateIdentifier);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<List<int>> ReadIdentifiersAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var identifiers = new List<int>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            identifiers.Add(reader.GetInt32(0));
        }

        return identifiers;
    }
}
