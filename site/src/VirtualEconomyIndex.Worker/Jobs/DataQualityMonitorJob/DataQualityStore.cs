using System.Globalization;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>
/// <see cref="IDataQualityStore"/> with parameterised <c>SELECT</c> statements through the singleton <see cref="MySqlDataSource"/>
/// (rule 4). Nothing here writes.
/// </summary>
internal sealed class DataQualityStore(MySqlDataSource dataSource) : IDataQualityStore
{
    private const string ConnectorHealthStatement = """
        SELECT health.connector_name, health.last_success_at_utc, health.last_fetched_count, health.last_unmatched_count,
            health.last_rejected_count
        FROM connector_health AS health
        """;

    private const string FirstJobRunStartsStatement = """
        SELECT run.job_name, MIN(run.started_at_utc)
        FROM job_runs AS run
        WHERE LEFT(run.job_name, CHAR_LENGTH(@jobNamePrefix)) = @jobNamePrefix
        GROUP BY run.job_name
        """;

    private const string SummaryFreshnessStatement = """
        SELECT marketplace.connector_name, marketplace.name, COUNT(*), SUM(summary.last_seen_at_utc >= @freshSinceUtc)
        FROM marketplaces AS marketplace
        INNER JOIN marketplace_listing_summaries AS summary ON summary.marketplace_identifier = marketplace.identifier
        WHERE marketplace.is_enabled = 1 AND marketplace.is_displayed = 1
        GROUP BY marketplace.identifier, marketplace.connector_name, marketplace.name
        ORDER BY marketplace.connector_name
        """;

    /// <summary>The eligibility of <c>ReferencePriceJob</c> (ING-030 step 3), counted per variant.</summary>
    private const string ReferenceAskCoverageStatement = """
        SELECT COUNT(*), COALESCE(SUM(COALESCE(reference.marketplace_count, 0) < asks.ask_count), 0)
        FROM (
            SELECT summary.variant_identifier, COUNT(*) AS ask_count
            FROM marketplace_listing_summaries AS summary
            INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
            WHERE marketplace.includes_in_reference_price = 1
                AND marketplace.is_displayed = 1
                AND summary.lowest_price IS NOT NULL
                AND (summary.quantity IS NULL OR summary.quantity >= 1)
                AND summary.last_seen_at_utc >= @oldestSeenAtUtc
            GROUP BY summary.variant_identifier
            HAVING COUNT(*) >= @minimumCurrentAsks
        ) AS asks
        LEFT JOIN reference_prices AS reference ON reference.variant_identifier = asks.variant_identifier
        """;

    private const string NewestJobRunStatusesStatement = """
        SELECT ranked.job_name, ranked.status
        FROM (
            SELECT run.job_name, run.status,
                ROW_NUMBER() OVER (PARTITION BY run.job_name ORDER BY run.started_at_utc DESC, run.identifier DESC) AS position
            FROM job_runs AS run
            WHERE run.status <> 'Running'
        ) AS ranked
        WHERE ranked.position <= @count
        ORDER BY ranked.job_name, ranked.position
        """;

    public async Task<IReadOnlyDictionary<string, ConnectorHealthRow>> ReadConnectorHealthAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConnectorHealthStatement;

        var rows = new Dictionary<string, ConnectorHealthRow>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var name = reader.GetString(0);
            rows[name] = new ConnectorHealthRow(
                name,
                reader.IsDBNull(1) ? null : DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4));
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<string, DateTime>> ReadFirstJobRunStartsAsync(
        string jobNamePrefix,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(jobNamePrefix);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = FirstJobRunStartsStatement;
        command.Parameters.AddWithValue("@jobNamePrefix", jobNamePrefix);

        var starts = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            starts[reader.GetString(0)] = DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc);
        }

        return starts;
    }

    public async Task<IReadOnlyList<MarketplaceSummaryFreshnessRow>> ReadSummaryFreshnessAsync(
        DateTime freshSinceUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SummaryFreshnessStatement;
        command.Parameters.AddWithValue("@freshSinceUtc", freshSinceUtc);

        var rows = new List<MarketplaceSummaryFreshnessRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new MarketplaceSummaryFreshnessRow(
                reader.GetString(0),
                reader.GetString(1),
                Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture),
                Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    public async Task<ReferenceAskCoverageRow> ReadReferenceAskCoverageAsync(
        DateTime oldestSeenAtUtc,
        int minimumCurrentAsks,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReferenceAskCoverageStatement;
        command.Parameters.AddWithValue("@oldestSeenAtUtc", oldestSeenAtUtc);
        command.Parameters.AddWithValue("@minimumCurrentAsks", minimumCurrentAsks);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return new ReferenceAskCoverageRow(
            Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture),
            Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture));
    }

    public async Task<IReadOnlyList<JobRunStatusRow>> ReadNewestJobRunStatusesAsync(int count, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = NewestJobRunStatusesStatement;
        command.Parameters.AddWithValue("@count", count);

        var statusesByJob = new SortedDictionary<string, List<JobRunStatus>>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var jobName = reader.GetString(0);
            if (!statusesByJob.TryGetValue(jobName, out var statuses))
            {
                statuses = [];
                statusesByJob[jobName] = statuses;
            }

            statuses.Add(Enum.Parse<JobRunStatus>(reader.GetString(1)));
        }

        return [.. statusesByJob.Select(pair => new JobRunStatusRow(pair.Key, pair.Value))];
    }
}
