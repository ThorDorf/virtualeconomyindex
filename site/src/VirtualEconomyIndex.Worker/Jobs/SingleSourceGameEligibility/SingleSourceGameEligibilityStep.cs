using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

namespace VirtualEconomyIndex.Worker.Jobs.SingleSourceGameEligibility;

/// <summary>
/// Step 250 of <c>IndexStateEvaluationJob</c> (task EXP-045): judges the item pages of the games in
/// <c>IndexationGate:SingleSourceGames</c> again, after the three-marketplace rule of step 200, by the rule of product specification
/// section 2.7: a current price from one displayed source, the days of history, a known category and, when required, an image.
/// Passing pages without a cohort then enter the game's own cohort up to its size. Cohort membership never changes once given and
/// the cohort's status is never written. The item lists of the game are judged again as well, because they count passing items. Pages of other types and games are not touched.
/// </summary>
internal sealed partial class SingleSourceGameEligibilityStep(
    MySqlDataSource dataSource,
    IOptions<SingleSourceGameEligibilityOptions> options,
    IOptions<IndexStateEvaluationJobOptions> gateOptions,
    IndexStateEvaluationSharedThresholds thresholds,
    ILogger<SingleSourceGameEligibilityStep> logger) : IIndexStateEvaluationStep
{
    private static readonly string Statement = $"""
        SELECT page.identifier, page.entity_identifier, page.passes_data_quality, page.data_quality_reason, page.data_quality_failed_since_date,
            COALESCE(item.image_source_url NOT LIKE '{ItemDrawing.Prefix}%', FALSE) OR item.image_file_name IS NOT NULL,
            item.category_identifier IS NOT NULL,
            {DataQualitySql.CurrentMarketplaces("item.default_variant_identifier")},
            {DataQualitySql.HistoryDays("item.default_variant_identifier")}
        FROM page_index_states AS page
        JOIN items AS item ON item.identifier = page.entity_identifier
        JOIN games AS game ON game.identifier = item.game_identifier AND game.slug = @gameSlug
        WHERE page.page_type = 'Item' AND page.entity_identifier > @afterEntityIdentifier
        ORDER BY page.entity_identifier
        LIMIT @batchSize
        """;

    private static readonly string[] Columns = ["passes", "reason", "failed_since"];

    private const string SetClause = """
        page.passes_data_quality = incoming.passes, page.data_quality_reason = incoming.reason,
        page.data_quality_failed_since_date = incoming.failed_since
        """;

    public int Order => 250;

    /// <summary>One batch of pages of one game; the position is <c>{game slug}:{last item identifier}</c>. A game's last batch also fills its cohort.</summary>
    public async Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken)
    {
        var gameSlugs = options.Value.SingleSourceGames.Keys.Order(StringComparer.Ordinal).ToList();
        if (gateOptions.Value.Paused || gameSlugs.Count == 0)
        {
            return new IndexStateStepBatch(0, null);
        }

        var current = position?.Split(':') ?? [gameSlugs[0], "0"];
        var gameSlug = current[0];
        if (!options.Value.SingleSourceGames.TryGetValue(gameSlug, out var rule))
        {
            return new IndexStateStepBatch(0, null);
        }

        var batchSize = gateOptions.Value.WriteBatchSize;
        var parameters = RuleParameters.Create(
            nowUtc, thresholds, gateOptions.Value, rule.MinimumHistoryDays, int.Parse(current[1], CultureInfo.InvariantCulture), batchSize);
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            command =>
            {
                parameters.AddTo(command);
                command.Parameters.AddWithValue("@gameSlug", gameSlug);
            },
            reader => (
                Stored: new StoredDataQuality(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetBoolean(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    RuleReader.ReadDate(reader, 4)),
                Result: Evaluate(
                    reader.GetInt32(1),
                    rule,
                    hasImage: RuleReader.ReadBoolean(reader, 5),
                    hasCategory: RuleReader.ReadBoolean(reader, 6),
                    currentMarketplaces: RuleReader.ReadInt(reader, 7),
                    historyDays: RuleReader.ReadInt(reader, 8),
                    parameters.Today)),
            cancellationToken).ConfigureAwait(false);

        var changes = DataQualityStep.ComputeChanges([.. rows.Select(row => row.Result)], [.. rows.Select(row => row.Stored)], parameters.Today);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var written = await BatchUpdate.ExecuteAsync(
            connection,
            Columns,
            SetClause,
            [.. changes.Select(change => new object?[] { change.PageIdentifier, change.Passes, change.Reason, change.FailedSinceDate?.ToDateTime(TimeOnly.MinValue) })],
            batchSize,
            null,
            cancellationToken).ConfigureAwait(false);
        var passingCount = rows.Count(row => row.Result.Passes);
        LogEvaluated(logger, gameSlug, rows.Count, passingCount);

        if (rows.Count == batchSize)
        {
            return new IndexStateStepBatch(written, Position(gameSlug, rows[^1].Stored.EntityIdentifier));
        }

        written += await PassItemListsAsync(connection, gameSlug, cancellationToken).ConfigureAwait(false);
        if (rule.CohortNumber is { } cohortNumber)
        {
            written += await FillCohortAsync(connection, gameSlug, cohortNumber, nowUtc, cancellationToken).ConfigureAwait(false);
        }

        var next = gameSlugs.IndexOf(gameSlug) + 1;
        return new IndexStateStepBatch(written, next < gameSlugs.Count ? Position(gameSlugs[next], 0) : null);
    }

    private static string Position(string gameSlug, int lastEntityIdentifier) =>
        string.Create(CultureInfo.InvariantCulture, $"{gameSlug}:{lastEntityIdentifier}");

    private static PageDataQualityResult Evaluate(
        int itemIdentifier, SingleSourceGameRule rule, bool hasImage, bool hasCategory, int currentMarketplaces, int historyDays, DateOnly today)
    {
        var failures = DataQualityCriteria.MarketplaceAndHistoryFailures(
            currentMarketplaces, minimumMarketplaces: 1, historyDays, rule.MinimumHistoryDays, releasePublishedOn: null, closesSinceRelease: 0, today);
        if (rule.RequiresImage && !hasImage)
        {
            failures.Add("no image");
        }

        if (!hasCategory)
        {
            failures.Add("no known category");
        }

        return DataQualityCriteria.ToResult(itemIdentifier, failures);
    }

    /// <summary>
    /// The item lists were judged before this step, when no item of the game passed yet, so those with enough passing items pass here.
    /// </summary>
    private async Task<int> PassItemListsAsync(MySqlConnection connection, string gameSlug, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE page_index_states AS page
            JOIN (
                SELECT list.identifier, LOCATE('/', list.path) > 0 AS is_second_level, COUNT(*) AS passing_count
                FROM item_categories AS list
                JOIN games AS game ON game.identifier = list.game_identifier AND game.slug = @gameSlug
                JOIN item_categories AS member ON member.identifier = list.identifier OR member.parent_category_identifier = list.identifier
                JOIN items AS item ON item.category_identifier = member.identifier
                JOIN page_index_states AS item_page ON item_page.page_type = 'Item' AND item_page.entity_identifier = item.identifier
                    AND item_page.passes_data_quality = 1
                GROUP BY list.identifier, list.path
            ) AS counted ON counted.identifier = page.entity_identifier
            SET page.passes_data_quality = 1, page.data_quality_reason = NULL, page.data_quality_failed_since_date = NULL
            WHERE page.page_type = 'ItemList' AND page.passes_data_quality = 0
                AND counted.passing_count >= IF(counted.is_second_level, @minimumSecondLevel, @minimumFirstLevel)
            """;
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.Parameters.AddWithValue("@minimumSecondLevel", gateOptions.Value.Rules.ItemList.MinimumItemsWeapon);
        command.Parameters.AddWithValue("@minimumFirstLevel", gateOptions.Value.Rules.ItemList.MinimumItemsCategory);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gives the passing item lists and then the item pages without a cohort the game's cohort, highest priority first, until the cohort is full.</summary>
    private async Task<int> FillCohortAsync(MySqlConnection connection, string gameSlug, short cohortNumber, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("@cohortNumber", cohortNumber);
        command.CommandText = "SELECT size_limit - page_count FROM release_cohorts WHERE cohort_number = @cohortNumber FOR UPDATE";
        var free = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"IndexationGate:SingleSourceGames:{gameSlug}:CohortNumber names cohort {cohortNumber}, which does not exist.");

        command.Parameters.AddWithValue("@free", Math.Max(0L, Convert.ToInt64(free, CultureInfo.InvariantCulture)));
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.CommandText = """
            UPDATE page_index_states
            SET cohort_identifier = (SELECT identifier FROM release_cohorts WHERE cohort_number = @cohortNumber), released_at_utc = @nowUtc
            WHERE page_type IN ('Item', 'ItemList') AND game_identifier = (SELECT identifier FROM games WHERE slug = @gameSlug)
                AND cohort_identifier IS NULL AND passes_data_quality = 1 AND pruned_at_utc IS NULL
            ORDER BY page_type = 'ItemList' DESC, release_priority DESC, identifier
            LIMIT @free
            """;
        var released = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        command.Parameters.AddWithValue("@released", released);
        command.CommandText = "UPDATE release_cohorts SET page_count = page_count + @released WHERE cohort_number = @cohortNumber";
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        LogFilled(logger, released, gameSlug, cohortNumber);
        return released;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index states: {PageCount} item pages of the single-source game {GameSlug} evaluated, {PassingCount} pass.")]
    private static partial void LogEvaluated(ILogger logger, string gameSlug, int pageCount, int passingCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Index states: {PageCount} pages of {GameSlug} entered cohort {CohortNumber}.")]
    private static partial void LogFilled(ILogger logger, int pageCount, string gameSlug, short cohortNumber);
}
