using System.Data;
using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>The <see cref="IIndexationCheckStore"/> on raw SQL through <see cref="VirtualEconomyIndexDbContext"/> (rule S7 exception for SEO-033).</summary>
public sealed class IndexationCheckStore(VirtualEconomyIndexDbContext context) : IIndexationCheckStore
{
    private const string SelectColumns = """
        cohort_identifier, check_date, source_name, submitted_page_count, indexed_page_count,
        crawled_not_indexed_page_count, discovered_not_indexed_page_count, indexed_share, crawled_not_indexed_share,
        spot_check_page_count, spot_check_indexed_page_count, cohort_age_days, crawler_error_share,
        median_crawler_response_milliseconds, passes_link_graph_check, passes_core_web_vitals,
        passes_search_engine_update_check, passes_all_checks, decision, note
        """;

    public async Task<IndexationCohortInfo?> GetCohortAsync(short cohortNumber, CancellationToken cancellationToken)
    {
        return await context.Set<ReleaseCohort>()
            .AsNoTracking()
            .Where(cohort => cohort.CohortNumber == cohortNumber)
            .Select(cohort => new IndexationCohortInfo(cohort.Identifier, cohort.CohortNumber, cohort.Status, cohort.OpenedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IndexationCheckEntry?> GetAsync(short cohortIdentifier, DateOnly checkDate, CancellationToken cancellationToken)
    {
        return await ReadSingleAsync(
            $"SELECT {SelectColumns} FROM indexation_checks WHERE cohort_identifier = @cohort AND check_date = @date",
            cohortIdentifier,
            checkDate,
            cancellationToken);
    }

    public async Task<IndexationCheckEntry?> GetNewestAsync(short cohortIdentifier, CancellationToken cancellationToken)
    {
        return await ReadSingleAsync(
            $"SELECT {SelectColumns} FROM indexation_checks WHERE cohort_identifier = @cohort ORDER BY check_date DESC LIMIT 1",
            cohortIdentifier,
            null,
            cancellationToken);
    }

    public async Task UpsertManualEntryAsync(IndexationCheckEntry entry, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var source = IndexationCheckSourceName.ManualEntry.ToString();
        var decision = entry.Decision.ToString();
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO indexation_checks (
                created_at_utc, cohort_identifier, check_date, source_name, submitted_page_count, indexed_page_count,
                crawled_not_indexed_page_count, discovered_not_indexed_page_count, indexed_share, crawled_not_indexed_share,
                spot_check_page_count, spot_check_indexed_page_count, cohort_age_days, crawler_error_share,
                median_crawler_response_milliseconds, passes_link_graph_check, passes_core_web_vitals,
                passes_search_engine_update_check, passes_all_checks, decision, note)
            VALUES (
                {nowUtc}, {entry.CohortIdentifier}, {entry.CheckDate}, {source}, {entry.SubmittedPageCount}, {entry.IndexedPageCount},
                {entry.CrawledNotIndexedPageCount}, {entry.DiscoveredNotIndexedPageCount}, {entry.IndexedShare}, {entry.CrawledNotIndexedShare},
                {entry.SpotCheckPageCount}, {entry.SpotCheckIndexedPageCount}, {entry.CohortAgeDays}, {entry.CrawlerErrorShare},
                {entry.MedianCrawlerResponseMilliseconds}, {entry.PassesLinkGraphCheck}, {entry.PassesCoreWebVitals},
                {entry.PassesSearchEngineUpdateCheck}, {entry.PassesAllChecks}, {decision}, {entry.Note})
            ON DUPLICATE KEY UPDATE
                source_name = VALUES(source_name),
                submitted_page_count = VALUES(submitted_page_count),
                indexed_page_count = VALUES(indexed_page_count),
                crawled_not_indexed_page_count = VALUES(crawled_not_indexed_page_count),
                discovered_not_indexed_page_count = VALUES(discovered_not_indexed_page_count),
                indexed_share = VALUES(indexed_share),
                crawled_not_indexed_share = VALUES(crawled_not_indexed_share),
                spot_check_page_count = VALUES(spot_check_page_count),
                spot_check_indexed_page_count = VALUES(spot_check_indexed_page_count),
                cohort_age_days = VALUES(cohort_age_days),
                crawler_error_share = VALUES(crawler_error_share),
                median_crawler_response_milliseconds = VALUES(median_crawler_response_milliseconds),
                passes_link_graph_check = VALUES(passes_link_graph_check),
                passes_core_web_vitals = VALUES(passes_core_web_vitals),
                passes_search_engine_update_check = VALUES(passes_search_engine_update_check),
                passes_all_checks = VALUES(passes_all_checks),
                decision = VALUES(decision),
                note = VALUES(note)
            """,
            cancellationToken);
    }

    private async Task<IndexationCheckEntry?> ReadSingleAsync(string commandText, short cohortIdentifier, DateOnly? checkDate, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The statement is built only from constants.
            command.CommandText = commandText;
#pragma warning restore CA2100
            AddParameter(command, "@cohort", cohortIdentifier);
            if (checkDate is { } date)
            {
                AddParameter(command, "@date", date);
            }

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value is DateOnly date ? date.ToDateTime(TimeOnly.MinValue) : value;
        command.Parameters.Add(parameter);
    }

    private static IndexationCheckEntry Map(DbDataReader reader)
    {
        return new IndexationCheckEntry(
            reader.GetInt16(0),
            DateOnly.FromDateTime(reader.GetDateTime(1)),
            Enum.Parse<IndexationCheckSourceName>(reader.GetString(2)),
            reader.GetInt32(3),
            reader.GetInt32(4),
            reader.GetInt32(5),
            reader.GetInt32(6),
            reader.GetDecimal(7),
            reader.GetDecimal(8),
            NullableInt(reader, 9),
            NullableInt(reader, 10),
            reader.GetInt32(11),
            reader.IsDBNull(12) ? null : reader.GetDecimal(12),
            NullableInt(reader, 13),
            NullableBoolean(reader, 14),
            NullableBoolean(reader, 15),
            NullableBoolean(reader, 16),
            Convert.ToBoolean(reader.GetValue(17), CultureInfo.InvariantCulture),
            Enum.Parse<IndexationCheckDecision>(reader.GetString(18)),
            reader.IsDBNull(19) ? null : reader.GetString(19));
    }

    private static int? NullableInt(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    private static bool? NullableBoolean(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : Convert.ToBoolean(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    }
}
