using System.Text;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.CacheInvalidation;

/// <summary>
/// <see cref="ICacheInvalidationEventWriter"/> with one multi-row <c>INSERT</c> per call. Every value is a parameter; the
/// statement text holds only column names and parameter names.
/// </summary>
internal sealed partial class CacheInvalidationEventWriter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<CacheInvalidationEventWriter> logger) : ICacheInvalidationEventWriter
{
    /// <summary>The length of the <c>tag</c> column of <c>cache_invalidation_events</c> (data model section 2.6).</summary>
    internal const int MaximumTagLength = 100;

    private const string InsertPrefix = "INSERT INTO cache_invalidation_events (tag, purges_edge, created_at_utc) VALUES ";

    public async Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tags);

        var distinctTags = DistinctValidTags(tags);
        if (distinctTags.Count == 0)
        {
            return;
        }

        var createdAtUtc = CurrentSecondUtc(timeProvider);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildCommand(connection, distinctTags, purgesEdge, createdAtUtc);
        var insertedCount = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        LogWritten(logger, insertedCount, purgesEdge);
    }

    /// <summary>Removes duplicates, keeps the first occurrence of each tag in order, and rejects an invalid tag.</summary>
    internal static List<string> DistinctValidTags(IEnumerable<string> tags)
    {
        var distinct = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in tags)
        {
            if (string.IsNullOrEmpty(tag))
            {
                throw new ArgumentException("A cache tag must not be empty.", nameof(tags));
            }

            if (tag.Length > MaximumTagLength)
            {
                throw new ArgumentException($"A cache tag must not be longer than {MaximumTagLength} characters.", nameof(tags));
            }

            if (seen.Add(tag))
            {
                distinct.Add(tag);
            }
        }

        return distinct;
    }

    /// <summary>The single <c>INSERT</c> statement for <paramref name="tags"/>, with one parameter per tag and shared parameters for the rest.</summary>
    internal static MySqlCommand BuildCommand(MySqlConnection connection, IReadOnlyList<string> tags, bool purgesEdge, DateTime createdAtUtc)
    {
        var text = new StringBuilder(InsertPrefix, InsertPrefix.Length + (tags.Count * 24));
        var command = new MySqlCommand { Connection = connection };

        for (var position = 0; position < tags.Count; position++)
        {
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append("(@tag").Append(position).Append(", @purgesEdge, @createdAtUtc)");
            command.Parameters.Add(new MySqlParameter("@tag" + position, MySqlDbType.VarChar) { Value = tags[position] });
        }

        command.Parameters.Add(new MySqlParameter("@purgesEdge", MySqlDbType.Bool) { Value = purgesEdge });
        command.Parameters.Add(new MySqlParameter("@createdAtUtc", MySqlDbType.DateTime) { Value = createdAtUtc });

#pragma warning disable CA2100 // Only parameter names and a constant are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    /// <summary>The current moment in Coordinated Universal Time without a fraction of a second (the column is DATETIME(0)).</summary>
    internal static DateTime CurrentSecondUtc(TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache invalidation: {InsertedCount} tag events written, purges edge {PurgesEdge}.")]
    private static partial void LogWritten(ILogger logger, int insertedCount, bool purgesEdge);
}
