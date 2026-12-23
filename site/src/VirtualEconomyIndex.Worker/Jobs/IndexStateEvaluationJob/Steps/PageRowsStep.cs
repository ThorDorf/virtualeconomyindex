using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>
/// Step 100: inserts the missing <c>page_index_states</c> row of every item, variant, container (case), collection, category
/// (<c>ItemList</c>), displayed marketplace, pair of displayed marketplaces, index and the two movers pages of each game, with the path of decisions section 5 built from the stored
/// slugs, <c>state</c> <c>Hidden</c>, <c>release_priority</c> 0 and <c>content_changed_at_utc</c> now. A page that already has a row
/// (by page type and entity, or by path) is left alone, so an existing row keeps its path. Items that are containers have a case
/// page instead of an item page. The movers pages carry the game identifier as their entity.
/// </summary>
internal sealed partial class PageRowsStep(MySqlDataSource dataSource, ILogger<PageRowsStep> logger) : IIndexStateEvaluationStep
{
    private const string Collate = "COLLATE utf8mb4_0900_bin";

    private const string InsertPrefix = """
        INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state,
            passes_data_quality, release_priority, content_changed_at_utc)
        SELECT @nowUtc, candidate.page_type, candidate.game_identifier, candidate.entity_identifier, candidate.url_path, 'Hidden', 0, 0, @nowUtc
        FROM (
        """;

    private const string InsertSuffix = """
        ) AS candidate
        WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS existing
                WHERE existing.page_type = candidate.page_type AND existing.entity_identifier = candidate.entity_identifier)
            AND NOT EXISTS (SELECT 1 FROM page_index_states AS existing WHERE existing.url_path = candidate.url_path)
        """;

    private const string MoversSuffix = """
        ) AS candidate
        WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS existing WHERE existing.url_path = candidate.url_path)
        """;

    /// <summary>One statement per page type, in this order.</summary>
    internal static readonly IReadOnlyList<(string PageType, string Statement)> Statements =
    [
        ("Item", InsertPrefix + $"""
            SELECT 'Item' AS page_type, item.game_identifier, item.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/items/', item.slug, '/') {Collate} AS url_path
            FROM items AS item
            JOIN games AS game ON game.identifier = item.game_identifier
            WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier)
            """ + InsertSuffix),
        ("Variant", InsertPrefix + $"""
            SELECT 'Variant' AS page_type, item.game_identifier, variant.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/items/', item.slug, '/', variant.slug, '/') {Collate} AS url_path
            FROM item_variants AS variant
            JOIN items AS item ON item.identifier = variant.item_identifier
            JOIN games AS game ON game.identifier = item.game_identifier
            WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier)
            """ + InsertSuffix),
        ("Container", InsertPrefix + $"""
            SELECT 'Container' AS page_type, item.game_identifier, container.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/cases/', item.slug, '/') {Collate} AS url_path
            FROM containers AS container
            JOIN items AS item ON item.identifier = container.item_identifier
            JOIN games AS game ON game.identifier = item.game_identifier
            """ + InsertSuffix),
        ("Collection", InsertPrefix + $"""
            SELECT 'Collection' AS page_type, collection.game_identifier, collection.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/collections/', collection.slug, '/') {Collate} AS url_path
            FROM collections AS collection
            JOIN games AS game ON game.identifier = collection.game_identifier
            """ + InsertSuffix),
        ("ItemList", InsertPrefix + $"""
            SELECT 'ItemList' AS page_type, category.game_identifier, category.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/', category.path, '/') {Collate} AS url_path
            FROM item_categories AS category
            JOIN games AS game ON game.identifier = category.game_identifier
            """ + InsertSuffix),
        ("Marketplace", InsertPrefix + $"""
            SELECT 'Marketplace' AS page_type, NULL AS game_identifier, marketplace.identifier AS entity_identifier,
                CONCAT('/marketplaces/', marketplace.slug, '/') {Collate} AS url_path
            FROM marketplaces AS marketplace
            WHERE marketplace.is_displayed = 1
            """ + InsertSuffix),
        ("MarketplaceComparison", InsertPrefix + $"""
            SELECT 'MarketplaceComparison' AS page_type, NULL AS game_identifier,
                first_marketplace.identifier * {MarketplacePairIdentifier.Factor} + second_marketplace.identifier AS entity_identifier,
                CONCAT('/marketplaces/', first_marketplace.slug, '-vs-', second_marketplace.slug, '/') {Collate} AS url_path
            FROM marketplaces AS first_marketplace
            JOIN marketplaces AS second_marketplace ON first_marketplace.slug < second_marketplace.slug
            WHERE first_marketplace.is_displayed = 1 AND second_marketplace.is_displayed = 1
            """ + InsertSuffix),
        ("Index", InsertPrefix + $"""
            SELECT 'Index' AS page_type, market_index.game_identifier, market_index.identifier AS entity_identifier,
                CONCAT('/indexes/', market_index.slug, '/') {Collate} AS url_path
            FROM indexes AS market_index
            """ + InsertSuffix),
        // The gainers of a card game are a list of cards, which needs no snapshot and no row.
        ("Movers", InsertPrefix + $"""
            SELECT 'Movers' AS page_type, game.identifier AS game_identifier, game.identifier AS entity_identifier,
                CONCAT('/', game.slug, '/movers/', direction.path_segment, '/') {Collate} AS url_path
            FROM games AS game
            CROSS JOIN (SELECT 'gainers' AS path_segment UNION ALL SELECT 'losers') AS direction
            WHERE game.economy_type <> '{nameof(EconomyType.TradingCards)}'
            """ + MoversSuffix),
    ];

    public int Order => 100;

    /// <summary>One page type per batch; the position is the index of the next statement.</summary>
    public async Task<IndexStateStepBatch> ExecuteBatchAsync(DateTime nowUtc, string? position, CancellationToken cancellationToken)
    {
        var statementIndex = int.TryParse(position, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
        if (statementIndex >= Statements.Count)
        {
            return new IndexStateStepBatch(0, null);
        }

        var (pageType, statement) = Statements[statementIndex];
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed statements of this class; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        var inserted = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        LogInserted(logger, inserted, pageType);

        var next = statementIndex + 1;
        return new IndexStateStepBatch(inserted, next < Statements.Count ? next.ToString(System.Globalization.CultureInfo.InvariantCulture) : null);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index states: {InsertedCount} new {PageType} page rows.")]
    private static partial void LogInserted(ILogger logger, int insertedCount, string pageType);
}
