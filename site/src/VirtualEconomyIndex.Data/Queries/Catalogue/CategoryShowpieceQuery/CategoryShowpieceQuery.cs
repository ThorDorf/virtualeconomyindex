using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the showpieces in at most 2 statements: the game (cached on its own, because the tags need its identifier) and the items.</summary>
internal sealed class CategoryShowpieceQuery(
    VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, TimeProvider timeProvider) : ICategoryShowpieceQuery
{
    private const string CacheKeyPrefix = "CategoryShowpiece";
    private const string GameCacheKeyPrefix = "CategoryShowpieceGame";
    private const int TradeWindowDays = 30;

    /// <summary>The trades of only this many items per category are read, so that a large game stays one short statement.</summary>
    private const int CandidatesPerCategory = 200;

    /// <summary>An offer above this many times the average paid price is not a price.</summary>
    private const int MaximumTimesTradedPrice = 2;

    public async Task<IReadOnlyList<CategoryShowpieceReadModel>> GetAsync(string gameSlug, int? minimumTradedDays, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new ItemListGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name, candidate.ShortName))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        if (game is null)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{minimumTradedDays}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, minimumTradedDays, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<CategoryShowpieceReadModel>?> ReadAsync(short gameIdentifier, int? minimumTradedDays, CancellationToken cancellationToken)
    {
        var firstDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-TradeWindowDays).ToDateTime(TimeOnly.MinValue);
        return await context.Database.SqlQuery<CategoryShowpieceReadModel>($"""
            SELECT ranked.category_path AS CategoryPath, ranked.name AS Name, ranked.url_path AS PagePath,
                ranked.image_source_url AS ImageSourceUrl, ranked.price AS Price
            FROM (
                SELECT traded.*, ROW_NUMBER() OVER (PARTITION BY traded.category_path ORDER BY traded.price DESC, traded.identifier) AS position
                FROM (
                    SELECT candidate.*
                    FROM (
                        SELECT item.identifier, item.name, item.image_source_url, item.default_variant_identifier, reference_price.price, state.url_path,
                            SUBSTRING_INDEX(category.path, '/', 1) AS category_path,
                            ROW_NUMBER() OVER (PARTITION BY SUBSTRING_INDEX(category.path, '/', 1) ORDER BY reference_price.price DESC) AS candidate_position
                        FROM items AS item
                        JOIN item_categories AS category ON category.identifier = item.category_identifier
                        JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
                        JOIN page_index_states AS state
                            ON state.page_type = 'Item' AND state.entity_identifier = item.identifier AND state.state <> 'Hidden'
                        WHERE item.game_identifier = {gameIdentifier} AND reference_price.price > 0
                    ) AS candidate
                    WHERE candidate.candidate_position <= {CandidatesPerCategory}
                        AND ({minimumTradedDays} IS NULL OR EXISTS (
                            SELECT 1
                            FROM source_price_daily AS daily
                            WHERE daily.variant_identifier = candidate.default_variant_identifier AND daily.price_date >= {firstDate} AND daily.volume > 0
                            HAVING COUNT(DISTINCT daily.price_date) >= {minimumTradedDays}
                                AND candidate.price <= {MaximumTimesTradedPrice} * AVG(daily.price_amount)))
                ) AS traded
            ) AS ranked
            WHERE ranked.position = 1
            ORDER BY ranked.price DESC, ranked.identifier
            """).ToListAsync(cancellationToken);
    }
}
