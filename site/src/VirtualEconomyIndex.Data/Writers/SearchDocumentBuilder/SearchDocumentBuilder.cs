using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Rebuilds one document type of <c>search_documents</c> with two statements: one set-based
/// <c>INSERT ... SELECT ... ON DUPLICATE KEY UPDATE</c> keyed by <c>(document_type, entity_identifier)</c> that touches
/// only rows that are new or different, and one <c>DELETE</c> of the documents whose entity no longer qualifies.
/// Each type has one <c>SELECT</c> that produces the columns <c>entity_identifier</c>, <c>game_identifier</c>,
/// <c>title</c>, <c>search_text</c>, <c>url_path</c>, <c>image_file_name</c> and <c>popularity_score</c>.
/// </summary>
internal sealed partial class SearchDocumentBuilder(
    VirtualEconomyIndexDbContext context,
    TimeProvider timeProvider,
    ILogger<SearchDocumentBuilder> logger) : ISearchDocumentBuilder
{
    /// <summary>The width of the <c>search_text</c> column.</summary>
    internal const int SearchTextLength = 1000;

    private const string BinaryCollation = "utf8mb4_0900_bin";

    internal const string ItemSelect = """
        SELECT item.identifier AS entity_identifier,
               item.game_identifier AS game_identifier,
               item.name AS title,
               LEFT(CONCAT_WS(' ',
                   game.short_name,
                   item_class.name,
                   category.name,
                   parent_category.name,
                   rarity.name,
                   (SELECT GROUP_CONCAT(variant.label ORDER BY variant.sort_order, variant.identifier SEPARATOR ' ')
                    FROM item_variants AS variant
                    WHERE variant.item_identifier = item.identifier)), 1000) AS search_text,
               CONCAT('/', game.slug, '/items/', item.slug, '/') AS url_path,
               item.image_file_name AS image_file_name,
               COALESCE(reference_price.liquidity_score, 0) AS popularity_score
        FROM items AS item
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        INNER JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
        LEFT JOIN item_categories AS category ON category.identifier = item.category_identifier
        LEFT JOIN item_categories AS parent_category ON parent_category.identifier = category.parent_category_identifier
        LEFT JOIN rarities AS rarity ON rarity.identifier = item.rarity_identifier
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
        WHERE item_class.template_name = 'Item'
        """;

    internal const string ContainerSelect = """
        SELECT container.identifier AS entity_identifier,
               item.game_identifier AS game_identifier,
               item.name AS title,
               LEFT(CONCAT_WS(' ', container.container_type, item_class.name), 1000) AS search_text,
               CONCAT('/', game.slug, '/cases/', item.slug, '/') AS url_path,
               item.image_file_name AS image_file_name,
               COALESCE(reference_price.liquidity_score, 0) AS popularity_score
        FROM containers AS container
        INNER JOIN items AS item ON item.identifier = container.item_identifier
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        INNER JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
        """;

    internal const string CollectionSelect = """
        SELECT collection.identifier AS entity_identifier,
               collection.game_identifier AS game_identifier,
               collection.name AS title,
               '' AS search_text,
               CONCAT('/', game.slug, '/collections/', collection.slug, '/') AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               (SELECT COUNT(*) FROM collection_items AS collection_item
                WHERE collection_item.collection_identifier = collection.identifier) AS popularity_score
        FROM collections AS collection
        INNER JOIN games AS game ON game.identifier = collection.game_identifier
        """;

    internal const string MarketplaceSelect = """
        SELECT marketplace.identifier AS entity_identifier,
               NULL AS game_identifier,
               marketplace.name AS title,
               '' AS search_text,
               CONCAT('/marketplaces/', marketplace.slug, '/') AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               1000 AS popularity_score
        FROM marketplaces AS marketplace
        WHERE marketplace.is_displayed = 1 AND marketplace.marketplace_type NOT IN ('InGameExchange', 'PriceAggregator')
        """;

    internal const string IndexSelect = """
        SELECT market_index.identifier AS entity_identifier,
               market_index.game_identifier AS game_identifier,
               market_index.name AS title,
               '' AS search_text,
               CONCAT('/indexes/', market_index.slug, '/') AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               1000 AS popularity_score
        FROM indexes AS market_index
        WHERE market_index.status = 'Live'
        """;

    internal const string ContentSelect = """
        SELECT content_page.identifier AS entity_identifier,
               content_page.game_identifier AS game_identifier,
               content_page.title AS title,
               content_page.description AS search_text,
               content_page.url_path AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               0 AS popularity_score
        FROM content_pages AS content_page
        WHERE content_page.is_draft = 0
        """;

    internal const string GameSelect = """
        SELECT game.identifier AS entity_identifier,
               game.identifier AS game_identifier,
               game.name AS title,
               CONCAT_WS(' ', game.short_name, game.slug) AS search_text,
               CONCAT('/', game.slug, '/') AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               1000 AS popularity_score
        FROM games AS game
        """;

    /// <summary>
    /// The page of every category, and the page of all cases of a game. The latter has no category and no index state; it
    /// has the negative identifier of its game.
    /// </summary>
    internal const string ItemListSelect = """
        SELECT category.identifier AS entity_identifier,
               category.game_identifier AS game_identifier,
               CONCAT(game.short_name, ' ', category.name) AS title,
               '' AS search_text,
               CONCAT('/', game.slug, '/', category.path, '/') AS url_path,
               CAST(NULL AS CHAR(120)) AS image_file_name,
               category.item_count AS popularity_score
        FROM item_categories AS category
        INNER JOIN games AS game ON game.identifier = category.game_identifier
        UNION ALL
        SELECT -game.identifier, game.identifier, CONCAT(game.short_name, ' Cases'), '',
               CONCAT('/', game.slug, '/cases/'), CAST(NULL AS CHAR(120)), 0
        FROM games AS game
        WHERE EXISTS (SELECT 1 FROM containers AS container
                      INNER JOIN items AS item ON item.identifier = container.item_identifier
                      WHERE item.game_identifier = game.identifier)
        """;

    internal static string UpsertStatement(string select)
    {
        return $$"""
            INSERT INTO search_documents
                (created_at_utc, document_type, entity_identifier, game_identifier, title, search_text, url_path, image_file_name, popularity_score)
            SELECT {0}, {1}, computed.entity_identifier, computed.game_identifier, computed.title, computed.search_text,
                   computed.url_path, computed.image_file_name, computed.popularity_score
            FROM (
                {{WithNormalizedSearchText(select)}}
            ) AS computed
            LEFT JOIN search_documents AS existing
                ON existing.document_type = {1} AND existing.entity_identifier = computed.entity_identifier
            WHERE existing.identifier IS NULL
               OR NOT (existing.game_identifier <=> computed.game_identifier
                   AND existing.title COLLATE {{BinaryCollation}} <=> computed.title COLLATE {{BinaryCollation}}
                   AND existing.search_text COLLATE {{BinaryCollation}} <=> computed.search_text COLLATE {{BinaryCollation}}
                   AND existing.url_path COLLATE {{BinaryCollation}} <=> computed.url_path COLLATE {{BinaryCollation}}
                   AND existing.image_file_name COLLATE {{BinaryCollation}} <=> computed.image_file_name COLLATE {{BinaryCollation}}
                   AND existing.popularity_score <=> computed.popularity_score)
            ON DUPLICATE KEY UPDATE
                game_identifier = computed.game_identifier,
                title = computed.title,
                search_text = computed.search_text,
                url_path = computed.url_path,
                image_file_name = computed.image_file_name,
                popularity_score = computed.popularity_score
            """;
    }

    /// <summary>
    /// Puts the title in front of the search text and leaves out the punctuation of both, as the search does with what a
    /// visitor types: "ak47" is then part of the text of "AK-47 | Redline".
    /// </summary>
    private static string WithNormalizedSearchText(string select)
    {
        var searchText = SearchText.NormalizedColumn("CONCAT_WS(' ', document.title, document.search_text)");
        return $"""
            SELECT document.entity_identifier, document.game_identifier, document.title,
                   LEFT({searchText}, {SearchTextLength}) AS search_text,
                   document.url_path, document.image_file_name, document.popularity_score
            FROM (
                {select}
            ) AS document
            """;
    }

    internal static string DeleteStatement(string select)
    {
        return $$"""
            DELETE document
            FROM search_documents AS document
            LEFT JOIN (
                {{select}}
            ) AS computed ON computed.entity_identifier = document.entity_identifier
            WHERE document.document_type = {0} AND computed.entity_identifier IS NULL
            """;
    }

    internal static string SelectFor(SearchDocumentType documentType)
    {
        return documentType switch
        {
            SearchDocumentType.Item => ItemSelect,
            SearchDocumentType.Container => ContainerSelect,
            SearchDocumentType.Collection => CollectionSelect,
            SearchDocumentType.Marketplace => MarketplaceSelect,
            SearchDocumentType.Index => IndexSelect,
            SearchDocumentType.Content => ContentSelect,
            SearchDocumentType.Game => GameSelect,
            SearchDocumentType.ItemList => ItemListSelect,
            _ => throw new ArgumentOutOfRangeException(nameof(documentType), documentType, "Unknown search document type."),
        };
    }

    public async Task<int> RebuildAsync(SearchDocumentType documentType, CancellationToken cancellationToken)
    {
        var select = SelectFor(documentType);
        var typeName = documentType.ToString();
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var startedAt = timeProvider.GetTimestamp();
        var upserted = await context.Database
            .ExecuteSqlRawAsync(UpsertStatement(select), [nowUtc, typeName], cancellationToken)
            .ConfigureAwait(false);
        var deleted = await context.Database
            .ExecuteSqlRawAsync(DeleteStatement(select), [typeName], cancellationToken)
            .ConfigureAwait(false);

        var elapsed = timeProvider.GetElapsedTime(startedAt);
        LogRebuilt(logger, typeName, upserted, deleted, elapsed);
        return upserted + deleted;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Search documents of type {DocumentType} rebuilt: {UpsertedRows} rows upserted, {DeletedRows} deleted in {Elapsed}.")]
    private static partial void LogRebuilt(ILogger logger, string documentType, int upsertedRows, int deletedRows, TimeSpan elapsed);
}
