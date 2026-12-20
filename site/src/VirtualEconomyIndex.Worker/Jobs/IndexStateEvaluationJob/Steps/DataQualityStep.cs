using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>
/// Step 200: runs every registered <see cref="IPageDataQualityRule"/> in the order of <see cref="Domain.Site.PageType"/> and writes
/// <c>passes_data_quality</c>, <c>data_quality_reason</c> (cut to 200) and <c>data_quality_failed_since_date</c> (today when a pass
/// turns into a fail, kept while the page keeps failing, null on a pass). Only rows whose values change are written. Rows of page
/// types without a rule are never touched.
/// </summary>
internal sealed partial class DataQualityStep(
    MySqlDataSource dataSource,
    IEnumerable<IPageDataQualityRule> rules,
    IOptions<IndexStateEvaluationJobOptions> options,
    ILogger<DataQualityStep> logger) : IIndexStateEvaluationStep
{
    private const string StoredStatement = """
        SELECT page.identifier, page.entity_identifier, page.passes_data_quality, page.data_quality_reason, page.data_quality_failed_since_date
        FROM page_index_states AS page
        WHERE page.page_type = @pageType AND page.entity_identifier IS NOT NULL
        """;

    private static readonly string[] Columns = ["passes", "reason", "failed_since"];

    private const string SetClause = """
        page.passes_data_quality = incoming.passes, page.data_quality_reason = incoming.reason,
        page.data_quality_failed_since_date = incoming.failed_since
        """;

    public int Order => 200;

    public async Task<int> ExecuteAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(nowUtc);
        var total = 0;
        foreach (var rule in OrderRules(rules))
        {
            var results = await rule.EvaluateAsync(nowUtc, cancellationToken).ConfigureAwait(false);
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            var stored = await ReadStoredAsync(connection, rule.PageType, cancellationToken).ConfigureAwait(false);
            var changes = ComputeChanges(results, stored, today);
            var written = await BatchUpdate.ExecuteAsync(
                connection,
                Columns,
                SetClause,
                [.. changes.Select(change => new object?[] { change.PageIdentifier, change.Passes, change.Reason, change.FailedSinceDate?.ToDateTime(TimeOnly.MinValue) })],
                options.Value.WriteBatchSize,
                null,
                cancellationToken).ConfigureAwait(false);
            var passingCount = results.Count(result => result.Passes);
            LogRule(logger, rule.PageType, results.Count, passingCount, changes.Count);
            total += written;
        }

        return total;
    }

    /// <summary>Rules in the order of <see cref="Domain.Site.PageType"/>; a rule for an unknown type runs last, by name.</summary>
    internal static List<IPageDataQualityRule> OrderRules(IEnumerable<IPageDataQualityRule> rules) =>
        [.. rules
            .OrderBy(rule => Enum.TryParse<Domain.Site.PageType>(rule.PageType, out var pageType) ? (int)pageType : int.MaxValue)
            .ThenBy(rule => rule.PageType, StringComparer.Ordinal)];

    /// <summary>The rows whose stored values differ from the result. Several rows may share one entity (the two movers pages).</summary>
    internal static List<DataQualityChange> ComputeChanges(
        IReadOnlyList<PageDataQualityResult> results,
        IReadOnlyList<StoredDataQuality> stored,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(stored);
        var resultsByEntity = new Dictionary<int, PageDataQualityResult>();
        foreach (var result in results)
        {
            resultsByEntity[result.EntityIdentifier] = result;
        }

        var changes = new List<DataQualityChange>();
        foreach (var row in stored)
        {
            if (!resultsByEntity.TryGetValue(row.EntityIdentifier, out var result))
            {
                continue;
            }

            var reason = result.Passes ? null : DataQualityCriteria.CutReason(result.Reason ?? string.Empty);
            DateOnly? failedSince = result.Passes ? null : row.Passes ? today : row.FailedSinceDate;
            if (row.Passes != result.Passes || !string.Equals(row.Reason, reason, StringComparison.Ordinal) || row.FailedSinceDate != failedSince)
            {
                changes.Add(new DataQualityChange(row.PageIdentifier, result.Passes, reason, failedSince));
            }
        }

        return changes;
    }

    private static async Task<List<StoredDataQuality>> ReadStoredAsync(MySqlConnection connection, string pageType, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = StoredStatement;
        command.Parameters.AddWithValue("@pageType", pageType);
        var rows = new List<StoredDataQuality>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new StoredDataQuality(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetBoolean(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                RuleReader.ReadDate(reader, 4)));
        }

        return rows;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index states: {PageType} data quality of {EvaluatedCount} entities, {PassingCount} pass, {ChangedCount} rows changed.")]
    private static partial void LogRule(ILogger logger, string pageType, int evaluatedCount, int passingCount, int changedCount);
}

/// <summary>The stored data-quality values of one page row.</summary>
internal sealed record StoredDataQuality(int PageIdentifier, int EntityIdentifier, bool Passes, string? Reason, DateOnly? FailedSinceDate);

/// <summary>New data-quality values for one page row.</summary>
internal sealed record DataQualityChange(int PageIdentifier, bool Passes, string? Reason, DateOnly? FailedSinceDate);
