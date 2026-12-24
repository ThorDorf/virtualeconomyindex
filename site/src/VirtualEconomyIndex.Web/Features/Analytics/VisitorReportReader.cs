using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Reads the visitors of some days from the daily counts.</summary>
public sealed class VisitorReportReader(MySqlDataSource dataSource, VisitedPageNamer pageNamer, IOptions<VisitorOptions> options)
{
    private const string CountStatement =
        "SELECT source_key, CAST(SUM(visit_count) AS SIGNED) FROM visit_counters WHERE visit_date BETWEEN @firstDay AND @lastDay GROUP BY source_key";

    private const string VisitsStatement =
        "SELECT CAST(COALESCE(SUM(visit_count), 0) AS SIGNED) FROM visit_counters WHERE visit_date BETWEEN @firstDay AND @lastDay AND source_key = @sourceKey";

    private const string ClickStatement =
        "SELECT m.name, COUNT(*), CAST(COALESCE(SUM(c.is_affiliate_link), 0) AS SIGNED) FROM affiliate_clicks c JOIN marketplaces m ON m.identifier = c.marketplace_identifier "
        + "WHERE c.clicked_at_utc >= @firstDay AND c.clicked_at_utc < @lastDay + INTERVAL 1 DAY GROUP BY m.name ORDER BY COUNT(*) DESC, m.name";

    private const string DayStatement =
        "SELECT visit_date, visit_count FROM visit_counters WHERE visit_date BETWEEN @firstDay AND @lastDay AND source_key = @sourceKey";

    private const string AccountStatement =
        "SELECT COUNT(*) FROM users WHERE created_at_utc >= @firstDay AND created_at_utc < @lastDay + INTERVAL 1 DAY";

    public async Task<VisitorReport> ReadAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var counts = new Dictionary<string, long>(StringComparer.Ordinal);
        await using (var command = CreateCommand(connection, CountStatement, firstDay, lastDay))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                counts[reader.GetString(0)] = reader.GetInt64(1);
            }
        }

        var dayCount = lastDay.DayNumber - firstDay.DayNumber + 1;
        var firstDayBefore = firstDay.AddDays(-dayCount);
        await using var before = CreateCommand(connection, VisitsStatement, firstDayBefore, firstDay.AddDays(-1));
        before.Parameters.AddWithValue("@sourceKey", VisitCounterKeys.Entries);
        long? visitsBefore = firstDayBefore < options.Value.ComparableFrom ? null : await CountAsync(before, cancellationToken);
        var clicks = new List<MarketplaceClicks>();
        await using (var command = CreateCommand(connection, ClickStatement, firstDay, lastDay))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                clicks.Add(new MarketplaceClicks(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
            }
        }

        await using var accounts = CreateCommand(connection, AccountStatement, firstDay, lastDay);
        var accountCount = await CountAsync(accounts, cancellationToken);

        List<VisitorLanding> landings = [.. counts.Where(count => count.Key.StartsWith(VisitCounterKeys.LandedPrefix, StringComparison.Ordinal)).Select(ReadLanding)];
        List<VisitedPage> nextPages =
        [
            .. counts
                .Where(count => count.Key.StartsWith(VisitCounterKeys.NextPrefix, StringComparison.Ordinal))
                .Select(count => new VisitedPage(count.Key[VisitCounterKeys.NextPrefix.Length..], count.Value)),
        ];
        var pageNames = await pageNamer.NameAsync(landings.Select(landing => landing.Path).Concat(nextPages.Select(page => page.Path)), cancellationToken);
        return new VisitorReport(
            counts.GetValueOrDefault(VisitCounterKeys.Entries),
            visitsBefore,
            counts.GetValueOrDefault(VisitCounterKeys.Pages),
            counts.GetValueOrDefault(VisitCounterKeys.LeftOutPrograms),
            Enum.GetValues<ProgramReason>()
                .Select(reason => (Reason: reason, Count: counts.GetValueOrDefault(VisitCounterKeys.LeftOutProgramsBy(reason))))
                .Where(reason => reason.Count > 0)
                .ToDictionary(reason => reason.Reason, reason => reason.Count),
            counts.GetValueOrDefault(VisitCounterKeys.LeftOutOwn),
            landings,
            nextPages,
            counts.GetValueOrDefault(VisitCounterKeys.GamesStarted),
            counts.GetValueOrDefault(VisitCounterKeys.QuestionsAnswered),
            clicks,
            pageNames,
            accountCount);
    }

    /// <summary>The visits of each day from <paramref name="firstDay"/> on, also of days without any.</summary>
    public async Task<IReadOnlyList<VisitDay>> ReadDaysAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(connection, DayStatement, firstDay, lastDay);
        command.Parameters.AddWithValue("@sourceKey", VisitCounterKeys.Entries);
        var visits = new Dictionary<DateOnly, long>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            visits[DateOnly.FromDateTime(reader.GetDateTime(0))] = reader.GetInt64(1);
        }

        return [.. Enumerable.Range(0, lastDay.DayNumber - firstDay.DayNumber + 1).Select(firstDay.AddDays).Select(day => new VisitDay(day, visits.GetValueOrDefault(day)))];
    }

    private static VisitorLanding ReadLanding(KeyValuePair<string, long> count)
    {
        var value = count.Key[VisitCounterKeys.LandedPrefix.Length..];
        var separator = value.IndexOf(VisitCounterKeys.SourceSeparator, StringComparison.Ordinal);
        return new VisitorLanding(value[..separator], value[(separator + 1)..], count.Value);
    }

    private static MySqlCommand CreateCommand(MySqlConnection connection, string statement, DateOnly firstDay, DateOnly lastDay)
    {
#pragma warning disable CA2100 // One of the constant statements above.
        var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@firstDay", firstDay.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@lastDay", lastDay.ToDateTime(TimeOnly.MinValue));
        return command;
    }

    private static async Task<long> CountAsync(MySqlCommand command, CancellationToken cancellationToken) =>
        Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
}
