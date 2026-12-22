using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>
/// Step 300 of <c>IndexStateEvaluationJob</c> (task ING-050, decision SEO-2): opens cohorts, admits release-day pages and fills the
/// open cohort in the order of <c>release_priority</c>. Its batches are, in order: the opening, one game update each
/// (<c>ReleaseDay:{identifier}</c>), and one fill per cohort (<c>Fill</c>). A cohort
/// that a fill completes is closed and the next one opened, and the fill goes on with that one.
/// <para>Cohort membership never changes once given: every statement here that sets <c>cohort_identifier</c> requires it to be null.</para>
/// </summary>
internal sealed partial class CohortReleaseStep(
    MySqlDataSource dataSource,
    IOptions<CohortReleaseOptions> options,
    IOptions<IndexStateEvaluationJobOptions> gateOptions,
    IndexStateEvaluationSharedThresholds thresholds,
    ILogger<CohortReleaseStep> logger) : IIndexStateEvaluationStep
{
    private const string FillPosition = "Fill";

    private const string ReleaseDayPrefix = "ReleaseDay:";

    /// <summary>The ungated cohort 0 of SEO-2: these pages are <c>Indexable</c> on publication and never take a place in a cohort.</summary>
    private static readonly PageType[] UngatedPageTypes = [PageType.Content, PageType.Tool, PageType.Static, PageType.Update, PageType.Statistics];

    private const string VariantCondition = """
        (page.page_type <> 'Variant'
            OR EXISTS (SELECT 1 FROM item_variants AS variant
                JOIN items AS item ON item.identifier = variant.item_identifier
                JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
                WHERE variant.identifier = page.entity_identifier AND item_class.class_key IN ('Knife', 'Gloves'))
            OR (SELECT AVG(ranked.close_price)
                FROM (
                    SELECT daily.close_price,
                        ROW_NUMBER() OVER (ORDER BY daily.close_price) AS row_position,
                        COUNT(*) OVER () AS row_count
                    FROM reference_price_daily AS daily
                    WHERE daily.variant_identifier = page.entity_identifier AND daily.close_price IS NOT NULL
                        AND daily.price_date > @medianWindowStart AND daily.price_date <= @today
                ) AS ranked
                WHERE ranked.row_position IN (FLOOR((ranked.row_count + 1) / 2), CEIL((ranked.row_count + 1) / 2))) > @variantMinimumMedianPrice)
        """;

    /// <summary>Holds back an item or container page whose reference price rests on too few marketplaces after the outlier rule.</summary>
    private const string AgreeingPriceCondition = """
        NOT EXISTS (SELECT 1 FROM items AS priced_item
            LEFT JOIN reference_prices AS current_price ON current_price.variant_identifier = priced_item.default_variant_identifier AND current_price.price IS NOT NULL
            WHERE priced_item.identifier = CASE page.page_type
                    WHEN 'Item' THEN page.entity_identifier
                    WHEN 'Container' THEN (SELECT container.item_identifier FROM containers AS container WHERE container.identifier = page.entity_identifier)
                END
                AND COALESCE(current_price.marketplace_count, 0) < @minimumAgreeingMarketplaces)
        """;

    /// <summary>A comparison is indexable only beside two indexable profiles, so before that it would hold a place for nothing.</summary>
    private static readonly string ComparisonCondition = $"""
        (page.page_type <> 'MarketplaceComparison'
            OR (SELECT COUNT(*) FROM page_index_states AS profile_page
                WHERE profile_page.page_type = 'Marketplace' AND profile_page.state = 'Indexable'
                    AND profile_page.entity_identifier IN (page.entity_identifier DIV {MarketplacePairIdentifier.Factor}, page.entity_identifier MOD {MarketplacePairIdentifier.Factor})) = 2)
        """;

    public int Order => 300;

    public async Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken)
    {
        if (gateOptions.Value.Paused)
        {
            return new IndexStateStepBatch(0, null);
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (position == FillPosition)
        {
            return await FillAsync(connection, nowUtc, cancellationToken).ConfigureAwait(false);
        }

        if (position is not null && position.StartsWith(ReleaseDayPrefix, StringComparison.Ordinal)
            && int.TryParse(position.AsSpan(ReleaseDayPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var lastUpdateIdentifier))
        {
            return await AdmitReleaseDayPagesAsync(connection, nowUtc, lastUpdateIdentifier, cancellationToken).ConfigureAwait(false);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var changed = await OpenAsync(connection, transaction, nowUtc, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new IndexStateStepBatch(changed, ReleaseDayPosition(0));
    }

    private static string ReleaseDayPosition(int updateIdentifier) =>
        string.Create(CultureInfo.InvariantCulture, $"{ReleaseDayPrefix}{updateIdentifier}");

    /// <summary>
    /// Opens cohort 1 when no cohort was ever opened and <c>OpenFirstCohort</c> is true, or replaces a full open cohort by the next
    /// planned one. Only the next number follows, so a pilot cohort outside the sequence (number 90, data model section 5) never opens
    /// here. The last cohort stays open when it is full, so that release-day pages still have a cohort. Returns the rows changed.
    /// </summary>
    private async Task<int> OpenAsync(MySqlConnection connection, MySqlTransaction transaction, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var cohorts = await ReadCohortsAsync(connection, transaction, cancellationToken).ConfigureAwait(false);
        var open = cohorts.FirstOrDefault(cohort => cohort.Status == ReleaseCohortStatus.Open);
        var next = cohorts.FirstOrDefault(cohort => cohort.Status == ReleaseCohortStatus.Planned && cohort.Number == (open?.Number ?? 0) + 1);
        if (next is null)
        {
            return 0;
        }

        if (open is null)
        {
            var wasEverOpened = cohorts.Any(cohort => cohort.Status != ReleaseCohortStatus.Planned || cohort.OpenedAtUtc is not null);
            if (wasEverOpened || !options.Value.OpenFirstCohort)
            {
                return 0;
            }
        }
        else
        {
            if (open.PageCount < open.SizeLimit
                || (options.Value.Cohorts.RequireIndexationThreshold
                    && !await PassesThresholdAsync(connection, transaction, open, cancellationToken).ConfigureAwait(false)))
            {
                return 0;
            }

            await using var close = CreateCommand(connection, transaction, "UPDATE release_cohorts SET status = 'Closed' WHERE identifier = @cohortIdentifier AND status = 'Open'");
            close.Parameters.AddWithValue("@cohortIdentifier", open.Identifier);
            await close.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            LogClosed(logger, open.Number, open.PageCount);
        }

        await using var command = CreateCommand(connection, transaction, "UPDATE release_cohorts SET status = 'Open', opened_at_utc = @nowUtc WHERE identifier = @cohortIdentifier AND status = 'Planned'");
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        command.Parameters.AddWithValue("@cohortIdentifier", next.Identifier);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        LogOpened(logger, next.Number, next.SizeLimit);
        return open is null ? 1 : 2;
    }

    /// <summary>The newest weekly check of the open cohort and of every closed one says <c>OpenNextCohort</c> and is newer than the opening.</summary>
    private async Task<bool> PassesThresholdAsync(MySqlConnection connection, MySqlTransaction transaction, CohortRow open, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(
            connection,
            transaction,
            """
            SELECT COUNT(*)
            FROM release_cohorts AS cohort
            WHERE (cohort.identifier = @cohortIdentifier OR cohort.status = 'Closed') AND cohort.cohort_number < @firstPilotCohort
                AND NOT EXISTS (SELECT 1 FROM indexation_checks AS newest
                    WHERE newest.cohort_identifier = cohort.identifier
                        AND newest.check_date = (SELECT MAX(other.check_date) FROM indexation_checks AS other WHERE other.cohort_identifier = cohort.identifier)
                        AND newest.decision = 'OpenNextCohort' AND newest.check_date > @openedAtUtc)
            """);
        command.Parameters.AddWithValue("@cohortIdentifier", open.Identifier);
        command.Parameters.AddWithValue("@firstPilotCohort", options.Value.FirstPilotCohort);
        command.Parameters.AddWithValue("@openedAtUtc", open.OpenedAtUtc ?? (object)DBNull.Value);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) == 0;
    }

    /// <summary>Gives the pages of the next recent game update the open cohort, without counting them in <c>page_count</c>.</summary>
    private async Task<IndexStateStepBatch> AdmitReleaseDayPagesAsync(MySqlConnection connection, DateTime nowUtc, int lastUpdateIdentifier, CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var cohort = (await ReadCohortsAsync(connection, transaction, cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(candidate => candidate.Status == ReleaseCohortStatus.Open);
        if (cohort is null)
        {
            return new IndexStateStepBatch(0, null);
        }

        int updateIdentifier;
        int admittedCount;
        await using (var next = CreateCommand(
            connection,
            transaction,
            """
            SELECT game_update.identifier,
                (SELECT COUNT(*) FROM page_index_states AS page WHERE page.game_update_identifier = game_update.identifier)
            FROM game_updates AS game_update
            WHERE game_update.identifier > @lastUpdateIdentifier
                AND game_update.published_at_utc > @windowStart AND game_update.published_at_utc <= @nowUtc
            ORDER BY game_update.identifier
            LIMIT 1
            """))
        {
            next.Parameters.AddWithValue("@lastUpdateIdentifier", lastUpdateIdentifier);
            next.Parameters.AddWithValue("@windowStart", nowUtc.AddDays(-options.Value.ReleaseDayWindowDays));
            next.Parameters.AddWithValue("@nowUtc", nowUtc);
            await using var reader = await next.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return new IndexStateStepBatch(0, FillPosition);
            }

            updateIdentifier = reader.GetInt32(0);
            admittedCount = reader.GetInt32(1);
        }

        var released = 0;
        var remaining = options.Value.MaximumReleaseDayPages - admittedCount;
        if (remaining > 0)
        {
            var pages = new List<CandidatePage>();
            await using (var select = CreateCommand(
                connection,
                transaction,
                """
                SELECT page.identifier, page.page_type
                FROM (
                    SELECT 'Update' AS page_type, @updateIdentifier AS entity_identifier
                    UNION ALL
                    SELECT entity.entity_type, entity.entity_identifier FROM game_update_entities AS entity WHERE entity.game_update_identifier = @updateIdentifier
                ) AS released
                JOIN page_index_states AS page ON page.page_type = released.page_type AND page.entity_identifier = released.entity_identifier
                WHERE page.cohort_identifier IS NULL AND page.pruned_at_utc IS NULL
                ORDER BY page.release_priority DESC, page.identifier
                LIMIT @limit
                """))
            {
                select.Parameters.AddWithValue("@updateIdentifier", updateIdentifier);
                select.Parameters.AddWithValue("@limit", remaining);
                pages = await ReadCandidatesAsync(select, cancellationToken).ConfigureAwait(false);
            }

            released = await ReleaseAsync(connection, transaction, cohort.Identifier, pages, updateIdentifier, nowUtc, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        if (released > 0)
        {
            LogReleaseDay(logger, released, updateIdentifier, cohort.Number);
        }

        return new IndexStateStepBatch(released, ReleaseDayPosition(updateIdentifier));
    }

    /// <summary>
    /// Fills the free places of the open cohort. The candidates are read once per fill, because the median condition of variant pages
    /// reads the daily closes of every waiting variant; they enter in transactions of <c>CohortFillBatchSize</c> pages. A cohort that
    /// is full gives way to the next.
    /// </summary>
    private async Task<IndexStateStepBatch> FillAsync(MySqlConnection connection, DateTime nowUtc, CancellationToken cancellationToken)
    {
        CohortRow? cohort;
        int free;
        List<CandidatePage> candidates;
        List<CandidatePage> pages;
        await using (var reading = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false))
        {
            cohort = (await ReadCohortsAsync(connection, reading, cancellationToken).ConfigureAwait(false))
                .FirstOrDefault(candidate => candidate.Status == ReleaseCohortStatus.Open);
            free = cohort is null ? 0 : cohort.SizeLimit - cohort.PageCount;
            if (cohort is null || free <= 0)
            {
                return new IndexStateStepBatch(0, null);
            }

            var quotas = await ReadRemainingQuotasAsync(connection, reading, cohort, cancellationToken).ConfigureAwait(false);
            candidates = await ReadFillCandidatesAsync(connection, reading, cohort, quotas, free, nowUtc, cancellationToken).ConfigureAwait(false);
            pages = ApplyQuotas(candidates, quotas);
        }

        if (pages.Count == 0)
        {
            return new IndexStateStepBatch(0, null);
        }

        var released = 0;
        foreach (var batch in pages.Chunk(options.Value.CohortFillBatchSize))
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            var added = await ReleaseAsync(connection, transaction, cohort.Identifier, batch, null, nowUtc, cancellationToken).ConfigureAwait(false);
            await using var count = CreateCommand(connection, transaction, "UPDATE release_cohorts SET page_count = page_count + @released WHERE identifier = @cohortIdentifier");
            count.Parameters.AddWithValue("@released", added);
            count.Parameters.AddWithValue("@cohortIdentifier", cohort.Identifier);
            await count.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            released += added;
        }

        await using var opening = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var opened = await OpenAsync(connection, opening, nowUtc, cancellationToken).ConfigureAwait(false);
        await opening.CommitAsync(cancellationToken).ConfigureAwait(false);

        var typeCounts = string.Join(", ", pages
            .GroupBy(page => page.PageType)
            .OrderBy(group => group.Key)
            .Select(group => string.Create(CultureInfo.InvariantCulture, $"{group.Key} {group.Count()}")));
        LogFilled(logger, cohort.Number, cohort.PageCount + released, cohort.SizeLimit, typeCounts);

        // Fewer candidates than free places means that no page is left for this cohort.
        return new IndexStateStepBatch(released + opened, candidates.Count == free ? FillPosition : null);
    }

    /// <summary>
    /// Keeps the order and leaves out the pages above their type's quota. A type whose quota is used up is not read again, so the
    /// first candidate always fits and every batch makes progress.
    /// </summary>
    internal static List<CandidatePage> ApplyQuotas(IReadOnlyList<CandidatePage> candidates, IReadOnlyDictionary<PageType, int> remainingQuotas)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var remaining = new Dictionary<PageType, int>(remainingQuotas);
        var accepted = new List<CandidatePage>(candidates.Count);
        foreach (var candidate in candidates)
        {
            if (remaining.TryGetValue(candidate.PageType, out var left))
            {
                if (left <= 0)
                {
                    continue;
                }

                remaining[candidate.PageType] = left - 1;
            }

            accepted.Add(candidate);
        }

        return accepted;
    }

    /// <summary>What is left of each quota of the cohort. Release-day pages do not count toward a quota, as they do not count toward the size.</summary>
    private async Task<Dictionary<PageType, int>> ReadRemainingQuotasAsync(MySqlConnection connection, MySqlTransaction transaction, CohortRow cohort, CancellationToken cancellationToken)
    {
        if (!options.Value.CohortQuotas.TryGetValue(cohort.Number, out var quotas) || quotas.Count == 0)
        {
            return [];
        }

        var remaining = new Dictionary<PageType, int>(quotas);
        await using var command = CreateCommand(
            connection,
            transaction,
            "SELECT page_type, COUNT(*) FROM page_index_states WHERE cohort_identifier = @cohortIdentifier AND game_update_identifier IS NULL GROUP BY page_type");
        command.Parameters.AddWithValue("@cohortIdentifier", cohort.Identifier);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var pageType = Enum.Parse<PageType>(reader.GetString(0));
            if (remaining.TryGetValue(pageType, out var quota))
            {
                remaining[pageType] = Math.Max(0, quota - reader.GetInt32(1));
            }
        }

        return remaining;
    }

    /// <summary>
    /// The pages that may enter the cohort, highest <c>release_priority</c> first. Priority 0 means that <c>DemandScoreJob</c> has not
    /// ranked the page yet, so nothing enters before its first run.
    /// </summary>
    private async Task<List<CandidatePage>> ReadFillCandidatesAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        CohortRow cohort,
        Dictionary<PageType, int> remainingQuotas,
        int limit,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var takesVariants = cohort.Number >= settings.FirstVariantCohort;
        var needsInboundLinks = cohort.Number >= thresholds.FirstInboundLinkCohort;
        var excludedTypes = UngatedPageTypes.Concat(remainingQuotas.Where(quota => quota.Value == 0).Select(quota => quota.Key)).ToList();
        if (!takesVariants)
        {
            excludedTypes.Add(PageType.Variant);
        }

        await using var command = CreateCommand(connection, transaction, string.Empty);
        var excludedNames = AddListParameters(command, excludedTypes.Select(pageType => (object)pageType.ToString()));
#pragma warning disable CA2100 // Only fixed text and parameter names are concatenated; every value is a parameter.
        command.CommandText = $"""
            SELECT page.identifier, page.page_type
            FROM page_index_states AS page
            WHERE page.cohort_identifier IS NULL AND page.passes_data_quality = 1 AND page.pruned_at_utc IS NULL
                AND page.release_priority > 0
                AND {(needsInboundLinks ? "page.inbound_link_count >= @minimumInboundLinks" : "TRUE")}
                AND page.page_type NOT IN ({excludedNames})
                AND {AgreeingPriceCondition}
                AND NOT EXISTS (SELECT 1 FROM games AS game WHERE game.identifier = page.game_identifier AND game.is_released = 0)
                AND {(takesVariants ? VariantCondition : "TRUE")}
                AND {ComparisonCondition}
            ORDER BY page.release_priority DESC, page.identifier
            LIMIT @limit
            """;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@minimumInboundLinks", thresholds.MinimumInboundLinks);
        command.Parameters.AddWithValue("@minimumAgreeingMarketplaces", settings.MinimumAgreeingMarketplaces);
        command.Parameters.AddWithValue("@limit", limit);
        if (takesVariants)
        {
            command.Parameters.AddWithValue("@today", nowUtc.Date);
            command.Parameters.AddWithValue("@medianWindowStart", nowUtc.Date.AddDays(-settings.VariantMedianPriceDays));
            command.Parameters.AddWithValue("@variantMinimumMedianPrice", settings.VariantMinimumMedianPrice);
        }

        return await ReadCandidatesAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The only statement that gives a page a cohort. It never touches a page that has one.</summary>
    private static async Task<int> ReleaseAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        short cohortIdentifier,
        IReadOnlyList<CandidatePage> pages,
        int? gameUpdateIdentifier,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (pages.Count == 0)
        {
            return 0;
        }

        await using var command = CreateCommand(connection, transaction, string.Empty);
        var names = AddListParameters(command, pages.Select(page => (object)page.Identifier));
#pragma warning disable CA2100 // Only parameter names are concatenated; every value is a parameter.
        command.CommandText = $"""
            UPDATE page_index_states
            SET cohort_identifier = @cohortIdentifier, released_at_utc = @nowUtc,
                game_update_identifier = COALESCE(@gameUpdateIdentifier, game_update_identifier)
            WHERE cohort_identifier IS NULL AND identifier IN ({names})
            """;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@cohortIdentifier", cohortIdentifier);
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        command.Parameters.AddWithValue("@gameUpdateIdentifier", gameUpdateIdentifier ?? (object)DBNull.Value);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The cohorts of the sequence in the order of their number, without the pilot cohorts of single games, locked until the transaction ends.</summary>
    private async Task<List<CohortRow>> ReadCohortsAsync(MySqlConnection connection, MySqlTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(
            connection,
            transaction,
            "SELECT identifier, cohort_number, status, opened_at_utc, page_count, size_limit FROM release_cohorts WHERE cohort_number < @firstPilotCohort ORDER BY cohort_number FOR UPDATE");
        command.Parameters.AddWithValue("@firstPilotCohort", options.Value.FirstPilotCohort);
        var cohorts = new List<CohortRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            cohorts.Add(new CohortRow(
                reader.GetInt16(0),
                reader.GetInt16(1),
                Enum.Parse<ReleaseCohortStatus>(reader.GetString(2)),
                reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                reader.GetInt32(4),
                reader.GetInt32(5)));
        }

        return cohorts;
    }

    private static async Task<List<CandidatePage>> ReadCandidatesAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var pages = new List<CandidatePage>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            pages.Add(new CandidatePage(reader.GetInt32(0), Enum.Parse<PageType>(reader.GetString(1))));
        }

        return pages;
    }

    private static MySqlCommand CreateCommand(MySqlConnection connection, MySqlTransaction transaction, string statement)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
#pragma warning disable CA2100 // Fixed statements of this class; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        return command;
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

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Cohort release: cohort {CohortNumber} opened with a size limit of {SizeLimit} pages.")]
    private static partial void LogOpened(ILogger logger, short cohortNumber, int sizeLimit);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Cohort release: cohort {CohortNumber} is full with {PageCount} pages and closed.")]
    private static partial void LogClosed(ILogger logger, short cohortNumber, int pageCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Cohort release: {PageCount} release-day pages of game update {GameUpdateIdentifier} joined cohort {CohortNumber}.")]
    private static partial void LogReleaseDay(ILogger logger, int pageCount, int gameUpdateIdentifier, short cohortNumber);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "Cohort release: cohort {CohortNumber} holds {PageCount} of {SizeLimit} pages after admitting {TypeCounts}.")]
    private static partial void LogFilled(ILogger logger, short cohortNumber, int pageCount, int sizeLimit, string typeCounts);

    /// <summary>One <c>release_cohorts</c> row.</summary>
    private sealed record CohortRow(short Identifier, short Number, ReleaseCohortStatus Status, DateTime? OpenedAtUtc, int PageCount, int SizeLimit);
}

/// <summary>One page that may enter a cohort.</summary>
internal sealed record CandidatePage(int Identifier, PageType PageType);
