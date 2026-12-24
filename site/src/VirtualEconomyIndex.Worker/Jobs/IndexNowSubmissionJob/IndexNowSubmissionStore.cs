using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

/// <summary><see cref="IIndexNowSubmissionStore"/> on <c>MySqlDataSource</c> with set-based statements (rule 4).</summary>
public sealed class IndexNowSubmissionStore(MySqlDataSource dataSource) : IIndexNowSubmissionStore
{
    private const string PendingStatement = """
        SELECT identifier, url_path
        FROM page_index_states
        WHERE (index_now_submitted_at_utc IS NULL OR (content_changed_at_utc > index_now_submitted_at_utc AND index_now_submitted_at_utc < @todayStartUtc))
            AND (state = 'Indexable' OR (state = 'NoIndex' AND released_at_utc IS NOT NULL))
            AND (page_type = 'Content' OR game_identifier IS NULL OR game_identifier IN (SELECT identifier FROM games WHERE is_released = 1))
        ORDER BY content_changed_at_utc, identifier
        LIMIT @limit
        """;

    public string DatabaseName { get; } = new MySqlConnectionStringBuilder(dataSource.ConnectionString).Database;

    public async Task<IReadOnlyList<IndexNowPage>> ReadPendingPagesAsync(DateTime todayStartUtc, int limit, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = PendingStatement;
        command.Parameters.AddWithValue("@todayStartUtc", todayStartUtc);
        command.Parameters.AddWithValue("@limit", limit);
        var pages = new List<IndexNowPage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            pages.Add(new IndexNowPage(reader.GetInt32(0), reader.GetString(1)));
        }

        return pages;
    }

    public async Task<int> MarkSubmittedAsync(IReadOnlyList<int> identifiers, DateTime submittedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identifiers);
        if (identifiers.Count == 0)
        {
            return 0;
        }

        var statement = new StringBuilder("UPDATE page_index_states SET index_now_submitted_at_utc = @submittedAtUtc WHERE identifier IN (");
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@submittedAtUtc", submittedAtUtc);
        for (var index = 0; index < identifiers.Count; index++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@page{index}");
            statement.Append(index == 0 ? string.Empty : ", ").Append(name);
            command.Parameters.AddWithValue(name, identifiers[index]);
        }

        statement.Append(')');
#pragma warning disable CA2100 // Only parameter names are concatenated; every value is a parameter.
        command.CommandText = statement.ToString();
#pragma warning restore CA2100
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
