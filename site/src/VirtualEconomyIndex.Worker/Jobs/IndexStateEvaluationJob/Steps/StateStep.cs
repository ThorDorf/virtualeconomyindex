using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>
/// Step 900: recomputes <c>state</c> of every row whose page type has a registered <see cref="IPageDataQualityRule"/> through
/// <see cref="PageStateDecider"/>; rows of other types (<c>Content</c>, <c>Tool</c>, <c>Static</c>, <c>Update</c>,
/// <c>Statistics</c>) are never touched. On a change it sets <c>content_changed_at_utc</c> and writes the page's entity tag with
/// <c>purgesEdge</c> true: <c>item:{id}</c> for item, variant and case pages, <c>index:{id}</c> for index pages, <c>marketplace:{id}</c> for profiles and
/// comparisons, and <c>prices:{game}</c> otherwise, or the game's price tag in place of item tags when more than
/// <c>IndexationGate:MaximumEntityCacheTags</c> item pages changed. Never writes <c>cohort_identifier</c> or <c>released_at_utc</c>.
/// </summary>
internal sealed partial class StateStep(
    MySqlDataSource dataSource,
    IEnumerable<IPageDataQualityRule> rules,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    ILogger<StateStep> logger) : IIndexStateEvaluationStep
{
    private static readonly string FirstOfPair = $"(page.entity_identifier DIV {MarketplacePairIdentifier.Factor})";

    private static readonly string SecondOfPair = $"(page.entity_identifier MOD {MarketplacePairIdentifier.Factor})";

    private static readonly string Statement = BuildStatement();

    private static string BuildStatement() => $"""
        SELECT page.identifier, page.page_type, page.entity_identifier, page.game_identifier, page.state, page.passes_data_quality,
            page.data_quality_failed_since_date, page.cohort_identifier IS NOT NULL OR page.released_at_utc IS NOT NULL, cohort.status,
            page.pruned_at_utc IS NOT NULL, page.inbound_link_count,
            CASE page.page_type
                WHEN 'Item' THEN {ItemHasData("page.entity_identifier")}
                WHEN 'Variant' THEN {VariantHasData("page.entity_identifier")}
                WHEN 'Container' THEN EXISTS (SELECT 1 FROM containers AS data_container
                    WHERE data_container.identifier = page.entity_identifier
                        AND {ItemHasData("data_container.item_identifier")})
                WHEN 'Collection' THEN EXISTS (SELECT 1 FROM collection_items AS data_member
                    WHERE data_member.collection_identifier = page.entity_identifier
                        AND {ItemHasData("data_member.item_identifier")})
                WHEN 'ItemList' THEN EXISTS (SELECT 1 FROM items AS data_item
                        WHERE data_item.category_identifier = page.entity_identifier AND {ItemHasData("data_item.identifier")})
                    OR EXISTS (SELECT 1 FROM item_categories AS data_category
                        JOIN items AS data_item ON data_item.category_identifier = data_category.identifier
                        WHERE data_category.parent_category_identifier = page.entity_identifier AND {ItemHasData("data_item.identifier")})
                WHEN 'MarketplaceComparison' THEN EXISTS (SELECT 1 FROM marketplace_listing_summaries AS first_summary
                    JOIN marketplace_listing_summaries AS second_summary ON second_summary.variant_identifier = first_summary.variant_identifier
                    WHERE first_summary.marketplace_identifier = {FirstOfPair} AND second_summary.marketplace_identifier = {SecondOfPair}
                        AND first_summary.lowest_price IS NOT NULL AND second_summary.lowest_price IS NOT NULL)
                WHEN 'Index' THEN EXISTS (SELECT 1 FROM indexes AS data_index WHERE data_index.identifier = page.entity_identifier AND data_index.status <> 'Retired')
                WHEN 'Movers' THEN EXISTS (SELECT 1 FROM movers_snapshots AS data_snapshot WHERE data_snapshot.game_identifier = page.entity_identifier)
                ELSE 1
            END,
            CASE page.page_type
                WHEN 'Item' THEN page.entity_identifier
                WHEN 'Variant' THEN (SELECT tag_variant.item_identifier FROM item_variants AS tag_variant WHERE tag_variant.identifier = page.entity_identifier)
                WHEN 'Container' THEN (SELECT tag_container.item_identifier FROM containers AS tag_container WHERE tag_container.identifier = page.entity_identifier)
                ELSE NULL
            END,
            CASE page.page_type
                WHEN 'Variant' THEN EXISTS (SELECT 1 FROM item_variants AS parent_variant
                    JOIN page_index_states AS parent_page ON parent_page.page_type = 'Item' AND parent_page.entity_identifier = parent_variant.item_identifier
                    WHERE parent_variant.identifier = page.entity_identifier AND parent_page.state = 'Indexable')
                WHEN 'MarketplaceComparison' THEN (SELECT COUNT(*) FROM page_index_states AS profile_page
                    WHERE profile_page.page_type = 'Marketplace' AND profile_page.state = 'Indexable'
                        AND profile_page.entity_identifier IN ({FirstOfPair}, {SecondOfPair})) = 2
                ELSE 1
            END,
            cohort.cohort_number,
            CASE page.page_type
                WHEN 'Marketplace' THEN EXISTS (SELECT 1 FROM marketplaces AS shown WHERE shown.identifier = page.entity_identifier AND shown.is_displayed = 0)
                WHEN 'MarketplaceComparison' THEN EXISTS (SELECT 1 FROM marketplaces AS shown
                    WHERE shown.identifier IN ({FirstOfPair}, {SecondOfPair}) AND shown.is_displayed = 0)
                WHEN 'Variant' THEN {VariantDataQualityRule.RepeatsItemPage("page.entity_identifier")}
                WHEN 'ItemList' THEN NOT EXISTS (SELECT 1 FROM items AS listed_item WHERE listed_item.category_identifier = page.entity_identifier)
                    AND NOT EXISTS (SELECT 1 FROM item_categories AS listed_category
                        JOIN items AS listed_item ON listed_item.category_identifier = listed_category.identifier
                        WHERE listed_category.parent_category_identifier = page.entity_identifier)
                ELSE 0
            END
        FROM page_index_states AS page
        LEFT JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier
        WHERE page.page_type = @pageType AND page.identifier > @afterPageIdentifier
        ORDER BY page.identifier
        LIMIT @batchSize
        """;

    private static string VariantHasData(string variantColumn) => $"""
        (EXISTS (SELECT 1 FROM reference_prices AS current_price WHERE current_price.variant_identifier = {variantColumn} AND current_price.price IS NOT NULL)
            OR EXISTS (SELECT 1 FROM marketplace_listing_summaries AS data_summary WHERE data_summary.variant_identifier = {variantColumn} AND data_summary.lowest_price IS NOT NULL)
            OR EXISTS (SELECT 1 FROM reference_price_daily AS daily WHERE daily.variant_identifier = {variantColumn} AND daily.close_price IS NOT NULL))
        """;

    private static string ItemHasData(string itemColumn) =>
        $"EXISTS (SELECT 1 FROM item_variants AS data_variant WHERE data_variant.item_identifier = {itemColumn} AND {VariantHasData("data_variant.identifier")})";

    private static readonly string[] Columns = ["state"];

    private const string SetClause = "page.state = incoming.state, page.content_changed_at_utc = @nowUtc";

    public int Order => 900;

    /// <summary>
    /// One batch of <c>IndexationGate:WriteBatchSize</c> rows of one page type, in the order of <see cref="PageType"/>; the position
    /// is <c>{PageType}:{LastPageIdentifier}</c>. Item pages are finished before variant pages, so a variant reads the state this
    /// run gave its parent item page (a variant qualifies only when that page is <c>Indexable</c>, product specification section 3.5).
    /// </summary>
    public async Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken)
    {
        var pageTypes = DataQualityStep.OrderRules(rules).Select(rule => rule.PageType).Distinct(StringComparer.Ordinal).ToList();
        if (pageTypes.Count == 0)
        {
            return new IndexStateStepBatch(0, null);
        }

        var current = StepPosition.Parse(position) ?? new StepPosition(pageTypes[0], 0);
        if (!pageTypes.Contains(current.PageType, StringComparer.Ordinal))
        {
            return new IndexStateStepBatch(0, null);
        }

        var batchSize = options.Value.WriteBatchSize;
        var today = DateOnly.FromDateTime(nowUtc);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rows = await ReadRowsAsync(connection, current, batchSize, cancellationToken).ConfigureAwait(false);

        var changes = new List<(PageStateRow Row, IndexState State)>();
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var state = PageStateDecider.Decide(row, today, thresholds, options.Value.Paused);
            var key = string.Create(CultureInfo.InvariantCulture, $"{row.PageType} {state}");
            counts[key] = counts.GetValueOrDefault(key) + 1;
            if (state != row.State)
            {
                changes.Add((row, state));
            }
        }

        var written = await BatchUpdate.ExecuteAsync(
            connection,
            Columns,
            SetClause,
            [.. changes.Select(change => new object?[] { change.Row.PageIdentifier, change.State.ToString() })],
            batchSize,
            command => command.Parameters.AddWithValue("@nowUtc", nowUtc),
            cancellationToken).ConfigureAwait(false);

        var tags = CacheTagsFor([.. changes.Select(change => change.Row)], options.Value.MaximumEntityCacheTags);
        if (tags.Count > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync(tags, purgesEdge: true, cancellationToken).ConfigureAwait(false);
        }

        var stateCounts = string.Join(", ", counts.Select(pair => string.Create(CultureInfo.InvariantCulture, $"{pair.Key} {pair.Value}")));
        LogStates(logger, stateCounts, changes.Count);

        var lastIdentifier = rows.Count > 0 ? rows[^1].PageIdentifier : current.LastIdentifier;
        return new IndexStateStepBatch(written, StepPosition.Next(pageTypes, current.PageType, lastIdentifier, rows.Count < batchSize));
    }

    /// <summary>The distinct tags to write for the changed rows.</summary>
    internal static List<string> CacheTagsFor(IReadOnlyList<PageStateRow> changedRows, int maximumEntityCacheTags)
    {
        ArgumentNullException.ThrowIfNull(changedRows);
        var itemRows = changedRows.Where(row => row.TagItemIdentifier is not null).ToList();
        var collapseItems = itemRows.Select(row => row.TagItemIdentifier).Distinct().Count() > maximumEntityCacheTags;
        var tags = new List<string>();
        foreach (var row in changedRows)
        {
            if (row.TagItemIdentifier is { } itemIdentifier && !collapseItems)
            {
                tags.Add(CacheTags.Item(itemIdentifier));
            }
            else if (row.PageType == nameof(PageType.Index) && row.EntityIdentifier is { } indexIdentifier)
            {
                tags.Add(CacheTags.Index(checked((short)indexIdentifier)));
            }
            // The pages read the stored states through a cache with the sitemap tag, and link by them.
            else if (row.PageType == nameof(PageType.Marketplace) && row.EntityIdentifier is { } marketplaceIdentifier)
            {
                tags.Add(CacheTags.Marketplace(checked((short)marketplaceIdentifier)));
                tags.Add(CacheTags.Sitemap);
            }
            else if (row.PageType == nameof(PageType.MarketplaceComparison) && row.EntityIdentifier is { } pairIdentifier)
            {
                var (first, second) = MarketplacePairIdentifier.Split(pairIdentifier);
                tags.Add(CacheTags.Marketplace(first));
                tags.Add(CacheTags.Marketplace(second));
                tags.Add(CacheTags.Sitemap);
            }
            else if (row.GameIdentifier is { } gameIdentifier)
            {
                tags.Add(CacheTags.Prices(gameIdentifier));
            }
            else
            {
                tags.Add(CacheTags.PricesAll);
            }
        }

        return [.. tags.Distinct(StringComparer.Ordinal)];
    }

    private static async Task<List<PageStateRow>> ReadRowsAsync(MySqlConnection connection, StepPosition position, int batchSize, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Built once from constant fragments of this class; every value is a parameter.
        command.CommandText = Statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@pageType", position.PageType);
        command.Parameters.AddWithValue("@afterPageIdentifier", position.LastIdentifier);
        command.Parameters.AddWithValue("@batchSize", batchSize);
        var rows = new List<PageStateRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new PageStateRow(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt16(3),
                Enum.Parse<IndexState>(reader.GetString(4)),
                reader.GetBoolean(5),
                RuleReader.ReadDate(reader, 6),
                RuleReader.ReadBoolean(reader, 7),
                reader.IsDBNull(8) ? null : Enum.Parse<ReleaseCohortStatus>(reader.GetString(8)),
                RuleReader.ReadBoolean(reader, 9),
                reader.IsDBNull(10) ? null : reader.GetInt32(10),
                RuleReader.ReadBoolean(reader, 11),
                reader.IsDBNull(12) ? null : RuleReader.ReadInt(reader, 12),
                RuleReader.ReadBoolean(reader, 13),
                reader.IsDBNull(14) ? null : reader.GetInt16(14),
                RuleReader.ReadBoolean(reader, 15)));
        }

        return rows;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index states: batch {StateCounts}; {ChangedCount} states changed.")]
    private static partial void LogStates(ILogger logger, string stateCounts, int changedCount);
}
