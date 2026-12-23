using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>One statement. The order is that of equally good titles in the search: liquidity, then the number of digits of the price.</summary>
internal sealed class SearchNeighbourQuery(VirtualEconomyIndexDbContext context, IOptions<SearchQueryOptions> options) : ISearchNeighbourQuery
{
    private const string Select = """
        SELECT category.name AS CategoryName,
               item.name AS Title,
               page.url_path AS UrlPath,
               item.image_source_url AS ImageSourceUrl,
               reference_price.price AS Price,
               native_currency.code AS NativeCurrencyCode
        FROM items AS item
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        INNER JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
        LEFT JOIN containers AS container ON container.item_identifier = item.identifier
        INNER JOIN page_index_states AS page
            ON page.url_path = CONCAT('/', game.slug, IF(container.identifier IS NULL, '/items/', '/cases/'), item.slug, '/') AND page.state <> 'Hidden'
        LEFT JOIN item_categories AS category ON category.identifier = item.category_identifier
        LEFT JOIN currencies AS native_currency ON native_currency.identifier = game.native_currency_identifier
        """;

    private const string SameKind = """
        INNER JOIN items AS found
            ON found.game_identifier = item.game_identifier
            AND found.item_class_identifier = item.item_class_identifier
            AND found.category_identifier <=> item.category_identifier
            AND found.identifier <> item.identifier
        """;

    private const string Order = """
        AND item.image_source_url IS NOT NULL
        AND reference_price.price IS NOT NULL
        ORDER BY COALESCE(reference_price.liquidity_score, 0)
                + IF(native_currency.code IS NULL, {1}, {2}) * LOG10(1 + reference_price.price) DESC,
            item.identifier
        LIMIT {3}
        """;

    public async Task<SearchNeighboursReadModel> GetAsync(SearchResultReadModel result, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);

        // The list of all cases of a game has the negative identifier of the game (SearchDocumentBuilder).
        var condition = result.DocumentType switch
        {
            SearchDocumentType.Item => SameKind + " WHERE found.identifier = {0}",
            SearchDocumentType.Container => SameKind + " WHERE found.identifier = (SELECT own.item_identifier FROM containers AS own WHERE own.identifier = {0})",
            SearchDocumentType.ItemList when result.EntityIdentifier < 0 => "WHERE container.identifier IS NOT NULL AND item.game_identifier = -{0}",
            SearchDocumentType.ItemList => "WHERE (category.identifier = {0} OR category.parent_category_identifier = {0})",
            SearchDocumentType.Game => "WHERE item.game_identifier = {0}",
            _ => null,
        };
        if (condition is null)
        {
            return SearchNeighboursReadModel.Empty;
        }

        var weights = options.Value.Weights;
        var items = await context.Database
            .SqlQueryRaw<SearchNeighbourReadModel>(
                string.Join('\n', Select, condition, Order), result.EntityIdentifier, weights.DollarPrice, weights.GameCurrencyPrice, limit)
            .ToListAsync(cancellationToken);
        return items.Count == 0 ? SearchNeighboursReadModel.Empty : new SearchNeighboursReadModel(items[0].CategoryName, items);
    }
}
