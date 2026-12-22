using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>The links found on one crawled page. <paramref name="OwnPath"/> is set only for a page without a <c>page_index_states</c> row.</summary>
public sealed record CrawledPageLinks(int SourceIdentifier, string? OwnPath, IReadOnlyDictionary<string, int> LinkCounts);

/// <summary>
/// The statements of <see cref="LinkGraphJob"/> (rule 4). During a run links go to <c>internal_link_candidates</c> only, under the
/// identifier of the run; <see cref="PublishAsync"/> is the one place that writes <c>internal_links</c>.
/// </summary>
/// <remarks>
/// In the candidates a page without a <c>page_index_states</c> row has a negative source identifier, and one row that names its own
/// path: there <c>target_page_identifier</c> equals the source identifier (<c>link_count</c> 0 unless the page links to itself). In
/// every other row <c>target_page_identifier</c> is null, and <c>target_status</c> is <c>NotFound</c> until a request answers 200;
/// the status of known pages and redirects is read when the graph is published.
/// </remarks>
public sealed class LinkGraphStore(MySqlDataSource dataSource, IOptions<LinkGraphJobOptions> options)
{
    private static readonly string[] MeasureColumns = ["inbound_link_count", "click_depth"];

    private const string MeasureSetClause = """
        page.inbound_link_count = incoming.inbound_link_count, page.click_depth = incoming.click_depth,
        page.links_checked_at_utc = @checkedAtUtc
        """;

    private const string InsertLinksStatement = """
        INSERT INTO internal_links (source_page_identifier, target_url_path, target_page_identifier, target_status, link_count)
        SELECT candidate.source_page_identifier, candidate.target_url_path, target_page.identifier,
            CASE
                WHEN target_page.state = 'Hidden' THEN 'Hidden'
                WHEN target_page.identifier IS NOT NULL THEN 'Available'
                WHEN redirect.identifier IS NOT NULL THEN 'Redirect'
                ELSE candidate.target_status
            END,
            candidate.link_count
        FROM internal_link_candidates AS candidate
        JOIN page_index_states AS source_page ON source_page.identifier = candidate.source_page_identifier
        LEFT JOIN page_index_states AS target_page ON target_page.url_path = candidate.target_url_path
        LEFT JOIN url_redirects AS redirect ON redirect.from_path = candidate.target_url_path
        WHERE candidate.job_run_identifier = @runIdentifier
            AND candidate.source_page_identifier BETWEEN @firstIdentifier AND @lastIdentifier
        """;

    private const string ReportStatement = """
        INSERT INTO link_graph_reports (report_date, crawled_page_count, indexable_page_count, pages_below_minimum_inbound_links_count,
            pages_beyond_maximum_click_depth_count, links_to_hidden_pages_count, links_to_redirects_count, links_to_missing_pages_count,
            unlinked_sitemap_url_count, passes_check, calculated_at_utc)
        VALUES (@reportDate, @crawled, @indexable, @belowMinimum, @beyondMaximum, @hidden, @redirects, @missing, @unlinked, @passes, @calculatedAtUtc)
            AS incoming
        ON DUPLICATE KEY UPDATE crawled_page_count = incoming.crawled_page_count, indexable_page_count = incoming.indexable_page_count,
            pages_below_minimum_inbound_links_count = incoming.pages_below_minimum_inbound_links_count,
            pages_beyond_maximum_click_depth_count = incoming.pages_beyond_maximum_click_depth_count,
            links_to_hidden_pages_count = incoming.links_to_hidden_pages_count,
            links_to_redirects_count = incoming.links_to_redirects_count,
            links_to_missing_pages_count = incoming.links_to_missing_pages_count,
            unlinked_sitemap_url_count = incoming.unlinked_sitemap_url_count,
            passes_check = incoming.passes_check, calculated_at_utc = incoming.calculated_at_utc
        """;

    private int BatchSize => options.Value.WriteBatchSize;

    /// <summary>Removes the candidates of a run whose saved state was lost; only one run exists at a time.</summary>
    public async Task DeleteAllCandidatesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        int deleted;
        do
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM internal_link_candidates LIMIT @limit";
            command.Parameters.AddWithValue("@limit", BatchSize);
            deleted = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        while (deleted > 0);
    }

    /// <summary>The next <c>Indexable</c> and <c>NoIndex</c> pages, in identifier order.</summary>
    public async Task<IReadOnlyList<LinkGraphPage>> ReadServedPagesAsync(int afterIdentifier, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT identifier, url_path, state
            FROM page_index_states
            WHERE state IN ('Indexable', 'NoIndex') AND identifier > @afterIdentifier
            ORDER BY identifier
            LIMIT @limit
            """;
        command.Parameters.AddWithValue("@afterIdentifier", afterIdentifier);
        command.Parameters.AddWithValue("@limit", limit);
        return await ReadPagesAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Every row of <c>page_index_states</c>, in identifier order.</summary>
    public async Task<IReadOnlyList<LinkGraphPage>> ReadAllPagesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT identifier, url_path, state FROM page_index_states ORDER BY identifier";
        return await ReadPagesAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Stores the links of the pages, replacing what an interrupted step may have stored for them.</summary>
    public async Task WriteCandidatesAsync(long runIdentifier, IReadOnlyList<CrawledPageLinks> crawledPages, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(crawledPages);
        if (crawledPages.Count == 0)
        {
            return;
        }

        var rows = new List<object?[]>();
        foreach (var page in crawledPages)
        {
            foreach (var (path, count) in page.LinkCounts)
            {
                if (path != page.OwnPath)
                {
                    rows.Add([page.SourceIdentifier, path, null, nameof(InternalLinkTargetStatus.NotFound), Math.Min(count, short.MaxValue)]);
                }
            }

            if (page.OwnPath is not null)
            {
                rows.Add([page.SourceIdentifier, page.OwnPath, page.SourceIdentifier, nameof(InternalLinkTargetStatus.Available), Math.Min(page.LinkCounts.GetValueOrDefault(page.OwnPath), short.MaxValue)]);
            }
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            var names = AddListParameters(delete, crawledPages.Select(page => (object)page.SourceIdentifier));
            delete.Parameters.AddWithValue("@runIdentifier", runIdentifier);
#pragma warning disable CA2100 // Only parameter names are concatenated; every value is a parameter.
            delete.CommandText = $"DELETE FROM internal_link_candidates WHERE job_run_identifier = @runIdentifier AND source_page_identifier IN ({names})";
#pragma warning restore CA2100
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var batch in rows.Chunk(BatchSize))
        {
            await using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.Parameters.AddWithValue("@runIdentifier", runIdentifier);
            var text = new StringBuilder("INSERT INTO internal_link_candidates (job_run_identifier, source_page_identifier, target_url_path, target_page_identifier, target_status, link_count) VALUES ");
            for (var row = 0; row < batch.Length; row++)
            {
                text.Append(row == 0 ? "(@runIdentifier" : ", (@runIdentifier");
                for (var column = 0; column < batch[row].Length; column++)
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"@value{row}x{column}");
                    text.Append(", ").Append(name);
                    insert.Parameters.AddWithValue(name, batch[row][column] ?? DBNull.Value);
                }

                text.Append(')');
            }

#pragma warning disable CA2100 // Only parameter names are concatenated; every value is a parameter.
            insert.CommandText = text.ToString();
#pragma warning restore CA2100
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The next link targets, in path order, that are neither a page nor a redirect and that no crawled page has as its own path.</summary>
    public async Task<IReadOnlyList<string>> ReadUnknownTargetsAsync(long runIdentifier, string afterPath, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT candidate.target_url_path
            FROM internal_link_candidates AS candidate
            WHERE candidate.job_run_identifier = @runIdentifier AND candidate.target_url_path > @afterPath
                AND NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.url_path = candidate.target_url_path)
                AND NOT EXISTS (SELECT 1 FROM url_redirects AS redirect WHERE redirect.from_path = candidate.target_url_path)
                AND NOT EXISTS (SELECT 1 FROM internal_link_candidates AS crawled
                    WHERE crawled.job_run_identifier = @runIdentifier AND crawled.source_page_identifier < 0
                        AND crawled.target_page_identifier = crawled.source_page_identifier
                        AND crawled.target_url_path = candidate.target_url_path)
            ORDER BY candidate.target_url_path
            LIMIT @limit
            """;
        command.Parameters.AddWithValue("@runIdentifier", runIdentifier);
        command.Parameters.AddWithValue("@afterPath", afterPath);
        command.Parameters.AddWithValue("@limit", limit);
        return await ReadPathsAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Marks every link of the run to one of the paths as <c>Available</c>.</summary>
    public async Task MarkTargetsAvailableAsync(long runIdentifier, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in paths.Chunk(BatchSize))
        {
            await using var command = connection.CreateCommand();
            var names = AddListParameters(command, batch);
            command.Parameters.AddWithValue("@runIdentifier", runIdentifier);
#pragma warning disable CA2100 // Only parameter names are concatenated; every value is a parameter.
            command.CommandText = $"UPDATE internal_link_candidates SET target_status = 'Available' WHERE job_run_identifier = @runIdentifier AND target_url_path IN ({names})";
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The crawled pages without a <c>page_index_states</c> row: their path and negative source identifier.</summary>
    public async Task<IReadOnlyDictionary<string, int>> ReadPagesWithoutRowAsync(long runIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT target_url_path, source_page_identifier
            FROM internal_link_candidates
            WHERE job_run_identifier = @runIdentifier AND source_page_identifier < 0 AND target_page_identifier = source_page_identifier
            """;
        command.Parameters.AddWithValue("@runIdentifier", runIdentifier);
        var identifiers = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            identifiers[reader.GetString(0)] = reader.GetInt32(1);
        }

        return identifiers;
    }

    public async Task<IReadOnlySet<string>> ReadRedirectPathsAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT from_path FROM url_redirects";
        return new HashSet<string>(await ReadPathsAsync(command, cancellationToken).ConfigureAwait(false), StringComparer.Ordinal);
    }

    /// <summary>Streams the links of the run into <paramref name="builder"/>, so they are never all in memory as rows.</summary>
    public async Task AddLinksAsync(long runIdentifier, LinkGraphBuilder builder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(builder);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT source_page_identifier, target_url_path, target_status
            FROM internal_link_candidates
            WHERE job_run_identifier = @runIdentifier AND link_count > 0
            """;
        command.Parameters.AddWithValue("@runIdentifier", runIdentifier);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.AddLink(reader.GetInt32(0), reader.GetString(1), Enum.Parse<InternalLinkTargetStatus>(reader.GetString(2)));
        }
    }

    /// <summary>
    /// The final step in one transaction: <c>internal_links</c> becomes the run's links, every page gets its measures, the report of
    /// the day is written and the run's candidates are removed. Each statement covers at most <c>LinkGraph:WriteBatchSize</c> pages.
    /// </summary>
    public async Task PublishAsync(long runIdentifier, IReadOnlyList<LinkGraphPage> pages, LinkGraphResult result, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(result);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        // Read committed, so that INSERT … SELECT takes no shared locks on the page rows it joins.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
        foreach (var batch in pages.Chunk(BatchSize))
        {
            foreach (var statement in (string[])
                [
                    "DELETE FROM internal_links WHERE source_page_identifier BETWEEN @firstIdentifier AND @lastIdentifier",
                    InsertLinksStatement,
                    "DELETE FROM internal_link_candidates WHERE job_run_identifier = @runIdentifier AND source_page_identifier BETWEEN @firstIdentifier AND @lastIdentifier",
                ])
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
#pragma warning disable CA2100 // Fixed statements of this class; every value is a parameter.
                command.CommandText = statement;
#pragma warning restore CA2100
                command.Parameters.AddWithValue("@runIdentifier", runIdentifier);
                command.Parameters.AddWithValue("@firstIdentifier", batch[0].Identifier);
                command.Parameters.AddWithValue("@lastIdentifier", batch[^1].Identifier);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        // What is left belongs to pages without a row, or to rows that disappeared during the run.
        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM internal_link_candidates WHERE job_run_identifier = @runIdentifier";
            delete.Parameters.AddWithValue("@runIdentifier", runIdentifier);
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await BatchUpdate.ExecuteAsync(
            connection,
            MeasureColumns,
            MeasureSetClause,
            [.. result.Measures.Select(measure => new object?[] { measure.PageIdentifier, measure.InboundLinkCount, measure.ClickDepth })],
            BatchSize,
            command =>
            {
                command.Transaction = transaction;
                command.Parameters.AddWithValue("@checkedAtUtc", result.Report.CalculatedAtUtc);
            },
            cancellationToken).ConfigureAwait(false);

        await WriteReportAsync(connection, transaction, result.Report, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteReportAsync(MySqlConnection connection, MySqlTransaction transaction, LinkGraphReport report, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = ReportStatement;
        command.Parameters.AddWithValue("@reportDate", report.ReportDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@crawled", report.CrawledPageCount);
        command.Parameters.AddWithValue("@indexable", report.IndexablePageCount);
        command.Parameters.AddWithValue("@belowMinimum", report.PagesBelowMinimumInboundLinksCount);
        command.Parameters.AddWithValue("@beyondMaximum", report.PagesBeyondMaximumClickDepthCount);
        command.Parameters.AddWithValue("@hidden", report.LinksToHiddenPagesCount);
        command.Parameters.AddWithValue("@redirects", report.LinksToRedirectsCount);
        command.Parameters.AddWithValue("@missing", report.LinksToMissingPagesCount);
        command.Parameters.AddWithValue("@unlinked", report.UnlinkedSitemapUrlCount);
        command.Parameters.AddWithValue("@passes", report.PassesCheck);
        command.Parameters.AddWithValue("@calculatedAtUtc", report.CalculatedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string AddListParameters(MySqlCommand command, IEnumerable<object> values)
    {
        var names = new List<string>();
        foreach (var value in values)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@item{names.Count}");
            names.Add(name);
            command.Parameters.AddWithValue(name, value);
        }

        return string.Join(", ", names);
    }

    private static async Task<List<string>> ReadPathsAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var paths = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            paths.Add(reader.GetString(0));
        }

        return paths;
    }

    private static async Task<List<LinkGraphPage>> ReadPagesAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var pages = new List<LinkGraphPage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            pages.Add(new LinkGraphPage(reader.GetInt32(0), reader.GetString(1), Enum.Parse<IndexState>(reader.GetString(2))));
        }

        return pages;
    }
}
