using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Reads the visitors of some days from the daily counts.</summary>
public sealed class VisitorReportReader(MySqlDataSource dataSource, VisitedPageNamer pageNamer, IOptions<VisitorOptions> options)
{
    private const string CountStatement =
        "SELECT source_key, CAST(SUM(visit_count) AS SIGNED) FROM visit_counters WHERE visit_date BETWEEN @firstDay AND @lastDay GROUP BY source_key";

    private const string LandingStatement =
        "SELECT visit_date, source_key, visit_count FROM visit_counters WHERE visit_date BETWEEN @firstDay AND @lastDay AND source_key LIKE '" + VisitCounterKeys.LandedPrefix + "%'";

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
        long? visitsBefore = firstDayBefore < options.Value.ComparableFrom
            ? null
            : (await ReadDaysAsync(connection, firstDayBefore, firstDay.AddDays(-1), cancellationToken)).Sum(day => day.Visits);
        var clicks = new List<MarketplaceClicks>();
        await using (var command = CreateCommand(connection, ClickStatement, firstDay, lastDay))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                clicks.Add(new MarketplaceClicks(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
            }
        }

        if (counts.GetValueOrDefault(VisitCounterKeys.EbayPresses) is > 0 and var ebayPresses)
        {
            clicks.Add(new MarketplaceClicks("eBay", ebayPresses, ebayPresses));
            clicks.Sort((left, right) => right.Clicks.CompareTo(left.Clicks));
        }

        await using var accounts = CreateCommand(connection, AccountStatement, firstDay, lastDay);
        var accountCount = await CountAsync(accounts, cancellationToken);

        // Day by day, because a program that reads page after page shows in one day and fades in a week.
        var landingsOfDays = await ReadLandingsAsync(connection, firstDay, lastDay, cancellationToken);
        var pageListCount = landingsOfDays.SelectMany(day => PageListReading.Find(day.Key, day.Value, options.Value)).Sum(landing => landing.Count);
        List<VisitorLanding> landings =
        [
            .. landingsOfDays.SelectMany(day => day.Value.Except(PageListReading.Find(day.Key, day.Value, options.Value)))
                .GroupBy(landing => (landing.Source, landing.Path))
                .Select(landing => new VisitorLanding(landing.Key.Source, landing.Key.Path, landing.Sum(visited => visited.Count))),
        ];
        List<VisitedPage> nextPages =
        [
            .. counts
                .Where(count => count.Key.StartsWith(VisitCounterKeys.NextPrefix, StringComparison.Ordinal))
                .Select(count => new VisitedPage(count.Key[VisitCounterKeys.NextPrefix.Length..], count.Value)),
        ];
        var pageNames = await pageNamer.NameAsync(landings.Select(landing => landing.Path).Concat(nextPages.Select(page => page.Path)), cancellationToken);
        return new VisitorReport(
            counts.GetValueOrDefault(VisitCounterKeys.Entries) - pageListCount,
            visitsBefore,
            counts.GetValueOrDefault(VisitCounterKeys.Pages) - pageListCount,
            counts.GetValueOrDefault(VisitCounterKeys.LeftOutPrograms),
            Enum.GetValues<ProgramReason>()
                .Select(reason => (Reason: reason, Count: counts.GetValueOrDefault(VisitCounterKeys.LeftOutProgramsBy(reason))))
                .Where(reason => reason.Count > 0)
                .ToDictionary(reason => reason.Reason, reason => reason.Count),
            counts.GetValueOrDefault(VisitCounterKeys.LeftOutOwn),
            pageListCount,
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
        return await ReadDaysAsync(connection, firstDay, lastDay, cancellationToken);
    }

    private async Task<IReadOnlyList<VisitDay>> ReadDaysAsync(MySqlConnection connection, DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        var landingsOfDays = await ReadLandingsAsync(connection, firstDay, lastDay, cancellationToken);
        await using var command = CreateCommand(connection, DayStatement, firstDay, lastDay);
        command.Parameters.AddWithValue("@sourceKey", VisitCounterKeys.Entries);
        var visits = new Dictionary<DateOnly, long>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            visits[DateOnly.FromDateTime(reader.GetDateTime(0))] = reader.GetInt64(1);
        }

        return [.. Enumerable.Range(0, lastDay.DayNumber - firstDay.DayNumber + 1).Select(firstDay.AddDays).Select(day => new VisitDay(day, visits.GetValueOrDefault(day) - PageListCount(day)))];

        long PageListCount(DateOnly day) => landingsOfDays.TryGetValue(day, out var landings) ? PageListReading.Find(day, landings, options.Value).Sum(landing => landing.Count) : 0;
    }

    private static async Task<Dictionary<DateOnly, List<VisitorLanding>>> ReadLandingsAsync(MySqlConnection connection, DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken)
    {
        var landingsOfDays = new Dictionary<DateOnly, List<VisitorLanding>>();
        await using var command = CreateCommand(connection, LandingStatement, firstDay, lastDay);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var day = DateOnly.FromDateTime(reader.GetDateTime(0));
            if (!landingsOfDays.TryGetValue(day, out var landings))
            {
                landingsOfDays[day] = landings = [];
            }

            landings.Add(ReadLanding(reader.GetString(1), reader.GetInt64(2)));
        }

        return landingsOfDays;
    }

    private static VisitorLanding ReadLanding(string key, long count)
    {
        var value = key[VisitCounterKeys.LandedPrefix.Length..];
        var separator = value.IndexOf(VisitCounterKeys.SourceSeparator, StringComparison.Ordinal);
        var address = value[(separator + 1)..].Split(VisitCounterKeys.ChoiceSeparator, 2);
        return new VisitorLanding(value[..separator], address[0], count, address.Length > 1 ? address[1] : string.Empty);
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
