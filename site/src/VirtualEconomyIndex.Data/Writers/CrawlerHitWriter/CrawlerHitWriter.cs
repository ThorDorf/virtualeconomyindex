using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Raw-SQL implementation through <see cref="MySqlDataSource"/> (architecture section 2.4). It reads no clock and never
/// receives or logs an address, a user agent or a query string.
/// </summary>
internal sealed partial class CrawlerHitWriter(
    MySqlDataSource dataSource,
    IOptions<CrawlerHitWriterOptions> options,
    ILogger<CrawlerHitWriter> logger) : ICrawlerHitWriter
{
    /// <summary>The column <c>crawler_hits_daily.crawler_name</c> is <c>VARCHAR(50)</c>.</summary>
    internal const int CrawlerNameMaximumLength = 50;

    /// <summary>The column <c>crawler_hits_daily.page_type</c> is <c>VARCHAR(32)</c>.</summary>
    internal const int PageTypeMaximumLength = 32;

    private const int ParametersPerAggregate = 8;

    private const string InsertPrefix =
        "INSERT INTO crawler_hits_daily (hit_date, crawler_name, page_type, status_code, request_count, "
        + "median_response_milliseconds, percentile_95_response_milliseconds, response_bytes) VALUES ";

    // MySQL applies the assignments from left to right, so request_count is assigned last: the median still sees the old count.
    internal const string InsertSuffix =
        " AS incoming ON DUPLICATE KEY UPDATE "
        + "median_response_milliseconds = ROUND((crawler_hits_daily.median_response_milliseconds * crawler_hits_daily.request_count "
        + "+ incoming.median_response_milliseconds * incoming.request_count) / (crawler_hits_daily.request_count + incoming.request_count)), "
        + "percentile_95_response_milliseconds = GREATEST(crawler_hits_daily.percentile_95_response_milliseconds, incoming.percentile_95_response_milliseconds), "
        + "response_bytes = crawler_hits_daily.response_bytes + incoming.response_bytes, "
        + "request_count = crawler_hits_daily.request_count + incoming.request_count";

    private const string UpdatePrefix =
        "UPDATE page_index_states AS page JOIN (VALUES ";

    private const string UpdateSuffix =
        ") AS crawled (url_path, crawled_at_utc) ON page.url_path = crawled.url_path "
        + "SET page.last_crawled_at_utc = GREATEST(COALESCE(page.last_crawled_at_utc, crawled.crawled_at_utc), crawled.crawled_at_utc)";

    public async Task<IReadOnlyDictionary<string, string>> GetPageTypesAsync(IReadOnlyCollection<string> urlPaths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(urlPaths);
        var pageTypes = new Dictionary<string, string>(StringComparer.Ordinal);
        if (urlPaths.Count == 0)
        {
            return pageTypes;
        }

        var distinctPaths = urlPaths.Distinct(StringComparer.Ordinal).ToArray();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in distinctPaths.Chunk(options.Value.BulkInsertRowsPerStatement))
        {
            await using var command = connection.CreateCommand();
            var builder = new StringBuilder("SELECT url_path, page_type FROM page_index_states WHERE url_path IN (");
            for (var index = 0; index < batch.Length; index++)
            {
                var name = string.Create(CultureInfo.InvariantCulture, $"@path{index}");
                builder.Append(index == 0 ? string.Empty : ", ").Append(name);
                command.Parameters.AddWithValue(name, batch[index]);
            }

#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = builder.Append(')').ToString();
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                pageTypes[reader.GetString(0)] = reader.GetString(1);
            }
        }

        LogPageTypesFound(distinctPaths.Length, pageTypes.Count);
        return pageTypes;
    }

    public async Task AddAsync(IReadOnlyList<CrawlerHitAggregate> aggregates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(aggregates);
        foreach (var aggregate in aggregates)
        {
            Validate(aggregate);
        }

        var written = aggregates.Where(aggregate => aggregate.RequestCount >= 1).ToArray();
        if (written.Length == 0)
        {
            return;
        }

        var statementCount = 0;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in written.Chunk(options.Value.BulkInsertRowsPerStatement))
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = BuildInsertStatement(batch.Length);
#pragma warning restore CA2100
            AddInsertParameters(command, batch);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            statementCount++;
        }

        LogAdded(written.Length, statementCount);
    }

    public async Task AdvanceLastCrawledAsync(IReadOnlyCollection<CrawledPage> pages, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (pages.Count == 0)
        {
            return;
        }

        // One row per path with the newest time, so the join never meets a path twice.
        var newestPerPath = pages
            .GroupBy(page => page.UrlPath, StringComparer.Ordinal)
            .Select(group => new CrawledPage(group.Key, CutToWholeSeconds(group.Max(page => page.CrawledAtUtc))))
            .ToArray();

        var statementCount = 0;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in newestPerPath.Chunk(options.Value.BulkInsertRowsPerStatement))
        {
            await using var command = connection.CreateCommand();
            var builder = new StringBuilder(UpdatePrefix);
            for (var index = 0; index < batch.Length; index++)
            {
                builder.Append(index == 0 ? string.Empty : ", ")
                    .Append(string.Create(CultureInfo.InvariantCulture, $"ROW(@path{index}, @time{index})"));
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@path{index}"), batch[index].UrlPath);
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@time{index}"), batch[index].CrawledAtUtc);
            }

#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = builder.Append(UpdateSuffix).ToString();
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            statementCount++;
        }

        LogAdvanced(newestPerPath.Length, statementCount);
    }

    private static DateTime CutToWholeSeconds(DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Unspecified);

    private static void Validate(CrawlerHitAggregate aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(aggregate.CrawlerName);
        ArgumentNullException.ThrowIfNull(aggregate.PageType);
        if (aggregate.CrawlerName.Length > CrawlerNameMaximumLength)
        {
            throw new ArgumentException(
                $"A crawler name must not be longer than {CrawlerNameMaximumLength} characters.",
                nameof(aggregate));
        }

        if (aggregate.PageType.Length > PageTypeMaximumLength)
        {
            throw new ArgumentException(
                $"A page type must not be longer than {PageTypeMaximumLength} characters.",
                nameof(aggregate));
        }
    }

    private static string BuildInsertStatement(int rowCount)
    {
        var builder = new StringBuilder(InsertPrefix, InsertPrefix.Length + InsertSuffix.Length + (rowCount * 90));
        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            builder.Append(rowIndex == 0 ? string.Empty : ", ").Append("(@p").Append(rowIndex.ToString(CultureInfo.InvariantCulture)).Append("_0");
            for (var parameterIndex = 1; parameterIndex < ParametersPerAggregate; parameterIndex++)
            {
                builder.Append(string.Create(CultureInfo.InvariantCulture, $", @p{rowIndex}_{parameterIndex}"));
            }

            builder.Append(')');
        }

        return builder.Append(InsertSuffix).ToString();
    }

    private static void AddInsertParameters(MySqlCommand command, CrawlerHitAggregate[] batch)
    {
        for (var rowIndex = 0; rowIndex < batch.Length; rowIndex++)
        {
            var aggregate = batch[rowIndex];
            var prefix = string.Create(CultureInfo.InvariantCulture, $"@p{rowIndex}_");
            command.Parameters.AddWithValue(prefix + "0", aggregate.HitDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue(prefix + "1", aggregate.CrawlerName);
            command.Parameters.AddWithValue(prefix + "2", aggregate.PageType);
            command.Parameters.AddWithValue(prefix + "3", aggregate.StatusCode);
            command.Parameters.AddWithValue(prefix + "4", aggregate.RequestCount);
            command.Parameters.AddWithValue(prefix + "5", aggregate.MedianResponseMilliseconds);
            command.Parameters.AddWithValue(prefix + "6", aggregate.Percentile95ResponseMilliseconds);
            command.Parameters.AddWithValue(prefix + "7", aggregate.ResponseBytes);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Found the page type of {FoundCount} of {PathCount} crawled paths.")]
    private partial void LogPageTypesFound(int pathCount, int foundCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Added {AggregateCount} crawler hit aggregates in {StatementCount} statements.")]
    private partial void LogAdded(int aggregateCount, int statementCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Debug, Message = "Advanced the last crawl time of up to {PageCount} pages in {StatementCount} statements.")]
    private partial void LogAdvanced(int pageCount, int statementCount);
}
