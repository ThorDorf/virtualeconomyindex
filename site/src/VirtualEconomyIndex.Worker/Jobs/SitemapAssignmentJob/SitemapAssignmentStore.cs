using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>
/// <see cref="ISitemapAssignmentStore"/> on <c>MySqlDataSource</c> with set-based statements (rule 4). The only statement that sets
/// <c>sitemap_file_name</c> carries <c>WHERE sitemap_file_name IS NULL</c>, so an assigned name is never changed or cleared.
/// </summary>
public sealed class SitemapAssignmentStore(MySqlDataSource dataSource) : ISitemapAssignmentStore
{
    private const string UnassignedStatement = """
        SELECT page.identifier, page.page_type, game.slug, cohort.cohort_number, content.content_type
        FROM page_index_states AS page
        LEFT JOIN games AS game ON game.identifier = page.game_identifier
        LEFT JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier
        LEFT JOIN content_pages AS content ON page.page_type = 'Content' AND content.identifier = page.entity_identifier
        WHERE page.state = 'Indexable' AND page.sitemap_file_name IS NULL AND page.identifier > @afterIdentifier
            AND (game.identifier IS NULL OR game.is_released = 1 OR page.page_type = 'Content')
        ORDER BY page.identifier
        LIMIT @limit
        """;

    private const string FilesOfBaseNameStatement = """
        SELECT sitemap_file_name, COUNT(*)
        FROM page_index_states
        WHERE sitemap_file_name LIKE @pattern
        GROUP BY sitemap_file_name
        """;

    private const string PriceWindowStatement = """
        SELECT MAX(window_page.identifier)
        FROM (
            SELECT identifier FROM page_index_states
            WHERE page_type IN ('Item', 'Variant', 'Container') AND identifier > @afterIdentifier
            ORDER BY identifier
            LIMIT @limit
        ) AS window_page
        """;

    private const string PriceChangeStatement = """
        UPDATE page_index_states AS page
        LEFT JOIN containers AS container ON page.page_type = 'Container' AND container.identifier = page.entity_identifier
        LEFT JOIN items AS item ON item.identifier = CASE page.page_type
            WHEN 'Item' THEN page.entity_identifier
            WHEN 'Container' THEN container.item_identifier
        END
        JOIN reference_price_daily AS yesterday_price
            ON yesterday_price.variant_identifier = CASE page.page_type WHEN 'Variant' THEN page.entity_identifier ELSE item.default_variant_identifier END
            AND yesterday_price.price_date = @yesterday
        LEFT JOIN reference_price_daily AS earlier_price
            ON earlier_price.variant_identifier = yesterday_price.variant_identifier AND earlier_price.price_date = @dayBefore
        SET page.content_changed_at_utc = @todayStartUtc
        WHERE page.page_type IN ('Item', 'Variant', 'Container')
            AND page.identifier > @afterIdentifier AND page.identifier <= @upperIdentifier
            AND page.content_changed_at_utc < @todayStartUtc
            AND (NOT (yesterday_price.close_price <=> earlier_price.close_price)
                OR NOT (yesterday_price.marketplace_count <=> earlier_price.marketplace_count))
        """;

    public async Task<IReadOnlyList<UnassignedPage>> ReadUnassignedPagesAsync(int afterIdentifier, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = UnassignedStatement;
        command.Parameters.AddWithValue("@afterIdentifier", afterIdentifier);
        command.Parameters.AddWithValue("@limit", limit);

        var pages = new List<UnassignedPage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            pages.Add(new UnassignedPage(
                reader.GetInt32(0),
                Enum.Parse<PageType>(reader.GetString(1)),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt16(3),
                reader.IsDBNull(4) ? null : reader.GetString(4)));
        }

        return pages;
    }

    public async Task<SitemapFileFill> ReadFileFillAsync(string baseName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseName);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = FilesOfBaseNameStatement;
        command.Parameters.AddWithValue("@pattern", EscapeLikePattern(baseName) + "-%");

        var storedNames = new List<KeyValuePair<string, int>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            storedNames.Add(new KeyValuePair<string, int>(reader.GetString(0), Convert.ToInt32(reader.GetInt64(1))));
        }

        return SitemapFileNamer.FindFill(baseName, storedNames);
    }

    public async Task<int> AssignAsync(IReadOnlyList<SitemapAssignment> assignments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        if (assignments.Count == 0)
        {
            return 0;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var text = new StringBuilder("UPDATE page_index_states AS page JOIN (VALUES ");
        for (var row = 0; row < assignments.Count; row++)
        {
            var identifierName = string.Create(CultureInfo.InvariantCulture, $"@identifier{row}");
            var fileName = string.Create(CultureInfo.InvariantCulture, $"@fileName{row}");
            text.Append(row == 0 ? "ROW(" : ", ROW(").Append(identifierName).Append(", ").Append(fileName).Append(')');
            command.Parameters.AddWithValue(identifierName, assignments[row].Identifier);
            command.Parameters.AddWithValue(fileName, assignments[row].FileName);
        }

        text.Append(") AS incoming (identifier, file_name) ON page.identifier = incoming.identifier ")
            .Append("SET page.sitemap_file_name = incoming.file_name WHERE page.sitemap_file_name IS NULL");
#pragma warning disable CA2100 // Built from fixed text and parameter names; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<PriceChangeBatch> MarkPriceChangesAsync(
        int afterIdentifier,
        int limit,
        DateOnly yesterday,
        DateOnly dayBefore,
        DateTime todayStartUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        int upperIdentifier;
        await using (var windowCommand = connection.CreateCommand())
        {
            windowCommand.CommandText = PriceWindowStatement;
            windowCommand.Parameters.AddWithValue("@afterIdentifier", afterIdentifier);
            windowCommand.Parameters.AddWithValue("@limit", limit);
            var upper = await windowCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (upper is null or DBNull)
            {
                return new PriceChangeBatch(0, null);
            }

            upperIdentifier = Convert.ToInt32(upper, CultureInfo.InvariantCulture);
        }

        await using var command = connection.CreateCommand();
        command.CommandText = PriceChangeStatement;
        command.Parameters.AddWithValue("@afterIdentifier", afterIdentifier);
        command.Parameters.AddWithValue("@upperIdentifier", upperIdentifier);
        command.Parameters.AddWithValue("@yesterday", yesterday.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@dayBefore", dayBefore.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@todayStartUtc", todayStartUtc);
        var changed = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return new PriceChangeBatch(changed, upperIdentifier);
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
