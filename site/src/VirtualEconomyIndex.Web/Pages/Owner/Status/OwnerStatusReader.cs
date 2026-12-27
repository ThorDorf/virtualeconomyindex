using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>
/// Reads the sections of architecture section 9.7 with parameterised SQL through <see cref="MySqlDataSource"/>, on one
/// connection and in at most <see cref="MaximumStatementCount"/> statements. Data model section 7 has no read model for this
/// operational page, so this reader is the one exception to convention W2 (WEB-058 step 3).
/// </summary>
public sealed class OwnerStatusReader(
    MySqlDataSource dataSource,
    IOptions<OwnerStatusOptions> options,
    IOptions<ApiKeyOptions> keyOptions,
    TimeProvider timeProvider) : IOwnerStatusReader
{
    /// <summary>The budget of statements per read; a test counts them.</summary>
    public const int MaximumStatementCount = 12;

    /// <summary>The reserved <c>job_state</c> row that holds the last call of <c>/jobs/run</c>.</summary>
    public const string JobRunEndpointName = "JobRunEndpoint";

    private const string JobStateStatement =
        "SELECT job_name, has_pending_work, current_run_started_at_utc, last_completed_at_utc, last_step_started_at_utc, "
        + "last_step_finished_at_utc, remaining_count, consecutive_failure_count, last_summary FROM job_state ORDER BY job_name";

    private const string LatestJobRunStatement =
        "SELECT job_name, started_at_utc, finished_at_utc, status, processed_count, failed_count, summary FROM job_runs "
        + "WHERE identifier IN (SELECT MAX(identifier) FROM job_runs GROUP BY job_name)";

    private const string ConnectorHealthStatement =
        "SELECT connector_name, last_attempt_at_utc, last_success_at_utc, last_status_code, consecutive_failure_count, last_error, "
        + "last_fetched_count, last_matched_count, last_changed_count, last_rejected_count, circuit_state "
        + "FROM connector_health ORDER BY connector_name";

    private const string FreshShareStatement =
        "SELECT m.name, COUNT(s.marketplace_identifier), COALESCE(SUM(s.last_seen_at_utc >= @freshSinceUtc), 0) "
        + "FROM marketplaces m LEFT JOIN marketplace_listing_summaries s ON s.marketplace_identifier = m.identifier "
        + "WHERE m.is_enabled = 1 GROUP BY m.identifier, m.name, m.sort_order ORDER BY m.sort_order, m.name";

    private const string ApplicationLogStatement =
        "SELECT logged_at_utc, level, category, message, exception_text FROM application_log "
        + "WHERE level IN ('Warning', 'Error', 'Critical') ORDER BY logged_at_utc DESC, identifier DESC LIMIT @rowLimit";

    private const string FailedStepStatement =
        "SELECT started_at_utc, status, job_name, error_text FROM job_runs "
        + "WHERE error_text IS NOT NULL ORDER BY started_at_utc DESC, identifier DESC LIMIT @rowLimit";

    private const string TableSizeStatement =
        "SELECT TABLE_NAME, COALESCE(TABLE_ROWS, 0), COALESCE(DATA_LENGTH, 0), COALESCE(INDEX_LENGTH, 0) "
        + "FROM information_schema.tables WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME";

    private const string PageViewStatement =
        "SELECT visit_date, source_key, visit_count FROM visit_counters WHERE visit_date >= @sinceDate "
        + "AND source_key NOT LIKE 'VisitLanded:%' AND source_key NOT LIKE 'VisitNext:%'";

    private const string OutboundClickStatement =
        "SELECT m.name, COUNT(*), COALESCE(SUM(c.is_affiliate_link), 0) FROM affiliate_clicks c "
        + "JOIN marketplaces m ON m.identifier = c.marketplace_identifier WHERE c.clicked_at_utc >= @sinceDate "
        + "GROUP BY m.identifier, m.name ORDER BY COUNT(*) DESC, m.name";

    // One row per account, because a replaced key is still the same user. No address: the page needs only the name of the project.
    private const string DataKeyStatement =
        "SELECT MAX(k.name), MIN(k.created_at_utc), MAX(k.last_used_on), COALESCE(SUM(u.request_count), 0), COALESCE(SUM(u.rejected_count), 0), "
        + "COALESCE(SUM(u.request_count > @busyRequests), 0) FROM api_keys k "
        + "LEFT JOIN api_usage_counters u ON u.api_key_identifier = k.identifier AND u.usage_date >= @sinceDate "
        + "GROUP BY k.user_identifier HAVING SUM(k.revoked_at_utc IS NULL) > 0 ORDER BY 4 DESC, 2";

    private const string DatabaseFactsStatement =
        "SELECT VERSION(), @@local_infile, @@max_connections, @@max_user_connections";

    private const string RoundTripStatement = "SELECT 1";

    private const string VisitCountersTableName = "visit_counters";

    public async Task<OwnerStatusReport> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var jobStates = await ReadJobStatesAsync(connection, cancellationToken).ConfigureAwait(false);
        var latestRuns = await ReadLatestRunsAsync(connection, cancellationToken).ConfigureAwait(false);
        var connectors = await ReadConnectorsAsync(connection, cancellationToken).ConfigureAwait(false);
        var freshShares = await ReadFreshSharesAsync(connection, nowUtc - TimeSpan.FromMinutes(settings.FreshSummaryWindowMinutes), cancellationToken).ConfigureAwait(false);
        var logRows = await ReadApplicationLogAsync(connection, settings.LogRowLimit, cancellationToken).ConfigureAwait(false);
        var failedSteps = await ReadFailedStepsAsync(connection, settings.LogRowLimit, cancellationToken).ConfigureAwait(false);
        var tableSizes = await ReadTableSizesAsync(connection, cancellationToken).ConfigureAwait(false);
        var firstDay = DateOnly.FromDateTime(nowUtc).AddDays(1 - settings.PageViewDays);
        var visitCounts = tableSizes.Any(table => string.Equals(table.TableName, VisitCountersTableName, StringComparison.Ordinal))
            ? await ReadVisitCountsAsync(connection, firstDay, cancellationToken).ConfigureAwait(false)
            : null;
        var outboundClicks = await ReadOutboundClicksAsync(connection, firstDay, cancellationToken).ConfigureAwait(false);
        var dataKeys = await ReadDataKeysAsync(connection, DateOnly.FromDateTime(nowUtc).AddDays(1 - keyOptions.Value.BusyWindowDays), cancellationToken).ConfigureAwait(false);
        var facts = await ReadDatabaseFactsAsync(connection, cancellationToken).ConfigureAwait(false);

        var endpointState = jobStates.FirstOrDefault(state => string.Equals(state.JobName, JobRunEndpointName, StringComparison.Ordinal));
        var jobRunCall = new JobRunCallStatus(endpointState?.LastStepStartedAtUtc, endpointState?.LastStepFinishedAtUtc, endpointState?.LastSummary);

        return new OwnerStatusReport(
            nowUtc,
            jobRunCall,
            BuildJobRows(jobStates, latestRuns),
            connectors,
            freshShares,
            logRows,
            failedSteps,
            visitCounts is null ? null : BuildPageViewRows(visitCounts, firstDay, settings.PageViewDays),
            visitCounts is null ? [] : BuildVisitPageTypeRows(visitCounts),
            outboundClicks,
            dataKeys,
            visitCounts is null ? 0 : SumOf(visitCounts, ApiUsageCounters.WithoutKeySource),
            visitCounts is null ? 0 : SumOf(visitCounts, ApiUsageCounters.WithoutKeyRefusedSource),
            tableSizes,
            facts,
            ReadProcessFacts());
    }

    private static async Task<IReadOnlyList<JobStateReading>> ReadJobStatesAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<JobStateReading>();
        await using var command = CreateCommand(connection, JobStateStatement);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new JobStateReading(
                reader.GetString(0),
                reader.GetBoolean(1),
                ReadUtc(reader, 2),
                ReadUtc(reader, 3),
                ReadUtc(reader, 4),
                ReadUtc(reader, 5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetInt32(7),
                reader.IsDBNull(8) ? null : reader.GetString(8)));
        }

        return rows;
    }

    private static async Task<IReadOnlyDictionary<string, JobRunReading>> ReadLatestRunsAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new Dictionary<string, JobRunReading>(StringComparer.Ordinal);
        await using var command = CreateCommand(connection, LatestJobRunStatement);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows[reader.GetString(0)] = new JobRunReading(
                ReadUtc(reader, 1)!.Value,
                ReadUtc(reader, 2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetString(6));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<ConnectorStatusRow>> ReadConnectorsAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<ConnectorStatusRow>();
        await using var command = CreateCommand(connection, ConnectorHealthStatement);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ConnectorStatusRow(
                reader.GetString(0),
                ReadUtc(reader, 1),
                ReadUtc(reader, 2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.GetInt32(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt32(6),
                reader.GetInt32(7),
                reader.GetInt32(8),
                reader.GetInt32(9),
                reader.GetString(10)));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<FreshShareRow>> ReadFreshSharesAsync(MySqlConnection connection, DateTime freshSinceUtc, CancellationToken cancellationToken)
    {
        var rows = new List<FreshShareRow>();
        await using var command = CreateCommand(connection, FreshShareStatement);
        command.Parameters.AddWithValue("@freshSinceUtc", freshSinceUtc);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new FreshShareRow(
                reader.GetString(0),
                Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture),
                Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<LogRow>> ReadApplicationLogAsync(MySqlConnection connection, int rowLimit, CancellationToken cancellationToken)
    {
        var rows = new List<LogRow>();
        await using var command = CreateCommand(connection, ApplicationLogStatement);
        command.Parameters.AddWithValue("@rowLimit", rowLimit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new LogRow(
                ReadUtc(reader, 0)!.Value,
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4)));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<LogRow>> ReadFailedStepsAsync(MySqlConnection connection, int rowLimit, CancellationToken cancellationToken)
    {
        var rows = new List<LogRow>();
        await using var command = CreateCommand(connection, FailedStepStatement);
        command.Parameters.AddWithValue("@rowLimit", rowLimit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new LogRow(
                ReadUtc(reader, 0)!.Value,
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                null));
        }

        return rows;
    }

    private static async Task<IReadOnlyList<TableSizeRow>> ReadTableSizesAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        var rows = new List<TableSizeRow>();
        await using var command = CreateCommand(connection, TableSizeStatement);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new TableSizeRow(
                reader.GetString(0),
                Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture),
                Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture),
                Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    private static async Task<Dictionary<(DateOnly Date, string SourceKey), long>> ReadVisitCountsAsync(MySqlConnection connection, DateOnly sinceDate, CancellationToken cancellationToken)
    {
        var counts = new Dictionary<(DateOnly Date, string SourceKey), long>();
        await using var command = CreateCommand(connection, PageViewStatement);
        command.Parameters.AddWithValue("@sinceDate", sinceDate.ToDateTime(TimeOnly.MinValue));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            counts[(DateOnly.FromDateTime(reader.GetDateTime(0)), reader.GetString(1))] = reader.GetInt64(2);
        }

        return counts;
    }

    /// <summary>One row per day. A day without a count is listed with 0 so that a gap is visible.</summary>
    private static List<PageViewRow> BuildPageViewRows(Dictionary<(DateOnly Date, string SourceKey), long> counts, DateOnly firstDay, int dayCount) =>
        Enumerable.Range(0, dayCount)
            .Select(firstDay.AddDays)
            .Select(date => new PageViewRow(
                date,
                counts.GetValueOrDefault((date, PageViewCounterFlusher.SourceKey)),
                counts.GetValueOrDefault((date, VisitCounterKeys.Entries)),
                counts.GetValueOrDefault((date, VisitCounterKeys.Pages)),
                counts.GetValueOrDefault((date, VisitCounterKeys.GamesStarted)),
                counts.GetValueOrDefault((date, VisitCounterKeys.QuestionsAnswered)),
                counts.GetValueOrDefault((date, VisitCounterKeys.ReturnedForAnswer))))
            .ToList();

    private static List<VisitPageTypeRow> BuildVisitPageTypeRows(Dictionary<(DateOnly Date, string SourceKey), long> counts)
    {
        var totals = counts.GroupBy(count => count.Key.SourceKey, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Sum(count => count.Value), StringComparer.Ordinal);
        return Enum.GetValues<VisitPageType>()
            .Select(type => new VisitPageTypeRow(
                type,
                totals.GetValueOrDefault(VisitCounterKeys.EntriesOn(type)),
                totals.GetValueOrDefault(VisitCounterKeys.PagesOf(type)),
                totals.GetValueOrDefault(VisitCounterKeys.OpenedFrom(type))))
            .ToList();
    }

    private static async Task<IReadOnlyList<OutboundClickRow>> ReadOutboundClicksAsync(MySqlConnection connection, DateOnly sinceDate, CancellationToken cancellationToken)
    {
        var rows = new List<OutboundClickRow>();
        await using var command = CreateCommand(connection, OutboundClickStatement);
        command.Parameters.AddWithValue("@sinceDate", sinceDate.ToDateTime(TimeOnly.MinValue));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new OutboundClickRow(
                reader.GetString(0),
                reader.GetInt64(1),
                Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    private static long SumOf(Dictionary<(DateOnly Date, string SourceKey), long> counts, string sourceKey) =>
        counts.Where(count => string.Equals(count.Key.SourceKey, sourceKey, StringComparison.Ordinal)).Sum(count => count.Value);

    private async Task<IReadOnlyList<DataKeyRow>> ReadDataKeysAsync(MySqlConnection connection, DateOnly sinceDate, CancellationToken cancellationToken)
    {
        var rows = new List<DataKeyRow>();
        await using var command = CreateCommand(connection, DataKeyStatement);
        command.Parameters.AddWithValue("@sinceDate", sinceDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@busyRequests", keyOptions.Value.BusyRequestsPerDay);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new DataKeyRow(
                reader.GetString(0),
                ReadUtc(reader, 1)!.Value,
                reader.IsDBNull(2) ? null : DateOnly.FromDateTime(reader.GetDateTime(2)),
                Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture),
                Convert.ToInt64(reader.GetValue(4), CultureInfo.InvariantCulture),
                Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    private static async Task<DatabaseFacts> ReadDatabaseFactsAsync(MySqlConnection connection, CancellationToken cancellationToken)
    {
        string version;
        bool localInfile;
        long maximumConnections;
        long maximumUserConnections;
        await using (var command = CreateCommand(connection, DatabaseFactsStatement))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            version = reader.GetString(0);
            localInfile = Convert.ToInt64(reader.GetValue(1), CultureInfo.InvariantCulture) != 0;
            maximumConnections = Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture);
            maximumUserConnections = Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture);
        }

        var stopwatch = Stopwatch.StartNew();
        await using (var command = CreateCommand(connection, RoundTripStatement))
        {
            await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        }

        stopwatch.Stop();
        return new DatabaseFacts(version, localInfile, maximumConnections, maximumUserConnections, stopwatch.Elapsed.TotalMilliseconds);
    }

    private static ProcessFacts ReadProcessFacts()
    {
        using var process = Process.GetCurrentProcess();
        return new ProcessFacts(process.StartTime.ToUniversalTime(), Environment.WorkingSet);
    }

    private static List<JobStatusRow> BuildJobRows(IReadOnlyList<JobStateReading> states, IReadOnlyDictionary<string, JobRunReading> latestRuns)
    {
        var rows = new List<JobStatusRow>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var state in states.Where(state => !string.Equals(state.JobName, JobRunEndpointName, StringComparison.Ordinal)))
        {
            seen.Add(state.JobName);
            latestRuns.TryGetValue(state.JobName, out var run);
            rows.Add(new JobStatusRow(
                state.JobName,
                run?.StartedAtUtc ?? state.LastStepStartedAtUtc,
                run?.FinishedAtUtc ?? state.LastStepFinishedAtUtc,
                run?.Status,
                run?.ProcessedCount,
                run?.FailedCount,
                run?.Summary ?? state.LastSummary,
                state.LastCompletedAtUtc,
                state.HasPendingWork,
                state.CurrentRunStartedAtUtc,
                state.RemainingCount,
                state.ConsecutiveFailureCount));
        }

        // A job that has run rows but no job_state row (for example one that was removed) is still listed.
        foreach (var (jobName, run) in latestRuns.Where(entry => !seen.Contains(entry.Key)).OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            rows.Add(new JobStatusRow(jobName, run.StartedAtUtc, run.FinishedAtUtc, run.Status, run.ProcessedCount, run.FailedCount, run.Summary, null, false, null, null, 0));
        }

        return rows;
    }

    private static MySqlCommand CreateCommand(MySqlConnection connection, string statement)
    {
        var command = connection.CreateCommand();
#pragma warning disable CA2100 // Every statement is one of the constants of this class; no value is ever concatenated into it.
        command.CommandText = statement;
#pragma warning restore CA2100
        return command;
    }

    /// <summary>The statement results are Coordinated Universal Time (architecture section 2.4); the driver returns them unspecified.</summary>
    private static DateTime? ReadUtc(DbDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);

    private sealed record JobStateReading(
        string JobName,
        bool HasPendingWork,
        DateTime? CurrentRunStartedAtUtc,
        DateTime? LastCompletedAtUtc,
        DateTime? LastStepStartedAtUtc,
        DateTime? LastStepFinishedAtUtc,
        int? RemainingCount,
        int ConsecutiveFailureCount,
        string? LastSummary);

    private sealed record JobRunReading(DateTime StartedAtUtc, DateTime? FinishedAtUtc, string Status, int ProcessedCount, int FailedCount, string? Summary);
}
