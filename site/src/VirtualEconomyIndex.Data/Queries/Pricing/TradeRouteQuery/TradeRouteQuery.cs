#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the routes in at most 2 statements: the game (cached on its own, because the tags need its identifier) and the pairs of
/// markets of every item. Prices that the item page no longer shows are not used.
/// </summary>
internal sealed class TradeRouteQuery(
    VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, TimeProvider timeProvider, IOptions<FreshnessOptions> freshness) : ITradeRouteQuery
{
    private const string CacheKeyPrefix = "TradeRoute";
    private const string GameCacheKeyPrefix = "TradeRouteGame";

    /// <summary>An item can pay on several routes, at most one for every pair of markets.</summary>
    private const int RowsPerItem = 10;

    public async Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(
        string gameSlug, decimal saleTaxPercent, int minimumQuantity, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentOutOfRangeException.ThrowIfNegative(saleTaxPercent);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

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
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{saleTaxPercent}:{minimumQuantity}:{count}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, saleTaxPercent, minimumQuantity, count, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<TradeRouteReadModel>?> ReadAsync(
        short gameIdentifier, decimal saleTaxPercent, int minimumQuantity, int count, CancellationToken cancellationToken)
    {
        var share = 1m - saleTaxPercent / 100m;
        var oldest = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshness.Value.ExpiredAfterMinutes);
        var rows = await context.Database.SqlQuery<TradeRouteReadModel>($"""
            SELECT buy.variant_identifier AS VariantIdentifier, item.name AS ItemName, state.url_path AS PagePath,
                buy_market.connector_name AS BuyConnectorName, buy_market.name AS BuyMarketName, buy.lowest_price AS BuyPrice,
                sell_market.connector_name AS SellConnectorName, sell_market.name AS SellMarketName, sell.highest_buy_order_price AS SellPrice,
                ROUND(sell.highest_buy_order_price * {share} - buy.lowest_price, 4) AS Profit
            FROM items AS item
            JOIN page_index_states AS state
                ON state.page_type = 'Item' AND state.entity_identifier = item.identifier AND state.state <> 'Hidden'
            JOIN marketplace_listing_summaries AS buy ON buy.variant_identifier = item.default_variant_identifier
            JOIN marketplaces AS buy_market ON buy_market.identifier = buy.marketplace_identifier AND buy_market.is_displayed
            JOIN marketplace_listing_summaries AS sell
                ON sell.variant_identifier = buy.variant_identifier AND sell.marketplace_identifier <> buy.marketplace_identifier
            JOIN marketplaces AS sell_market ON sell_market.identifier = sell.marketplace_identifier AND sell_market.is_displayed
            WHERE item.game_identifier = {gameIdentifier}
                AND buy.lowest_price > 0 AND buy.quantity >= {minimumQuantity}
                AND buy.last_seen_at_utc >= {oldest} AND sell.last_seen_at_utc >= {oldest}
                AND sell.highest_buy_order_price * {share} > buy.lowest_price
            ORDER BY Profit DESC, buy.variant_identifier
            LIMIT {count * RowsPerItem}
            """).ToListAsync(cancellationToken);
        return rows.DistinctBy(row => row.VariantIdentifier).Take(count).ToList();
    }
}
