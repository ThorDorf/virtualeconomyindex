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

    /// <summary>An item can pay on several routes, one for every pair of markets.</summary>
    private const int RowsPerItem = 10;

    /// <summary>The days in which <see cref="TradeRouteRules.MinimumTradedDays"/> are counted.</summary>
    private const int TradeDays = 30;

    public async Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(
        string gameSlug, decimal saleTaxPercent, int minimumQuantity, TradeRouteRules rules, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(rules);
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
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameSlug}:{saleTaxPercent}:{minimumQuantity}:{rules.SellsByOffer}:{rules.MaximumPriceRatio}:{rules.MinimumTradedDays}:{rules.MaximumReportAgeMinutes}:{count}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, saleTaxPercent, minimumQuantity, rules, count, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<TradeRouteReadModel>?> ReadAsync(
        short gameIdentifier, decimal saleTaxPercent, int minimumQuantity, TradeRouteRules rules, int count, CancellationToken cancellationToken)
    {
        var share = 1m - saleTaxPercent / 100m;
        var oldest = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshness.Value.ExpiredAfterMinutes);
        var oldestReport = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(
            -(rules.MaximumReportAgeMinutes > 0 ? Math.Min(rules.MaximumReportAgeMinutes, freshness.Value.ReportExpiredAfterMinutes) : freshness.Value.ReportExpiredAfterMinutes));
        var firstTradeDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-TradeDays);
        var rows = await context.Database.SqlQuery<TradeRouteReadModel>($"""
            WITH pair AS (
                SELECT buy.variant_identifier AS variant_identifier, item.name AS item_name, state.url_path AS page_path,
                    buy_market.connector_name AS buy_connector_name, buy_market.name AS buy_market_name, buy.lowest_price AS buy_price,
                    sell_market.connector_name AS sell_connector_name, sell_market.name AS sell_market_name,
                    IF({rules.SellsByOffer}, sell.lowest_price, sell.highest_buy_order_price) AS sell_price,
                    reference_price.price AS reference_price
                FROM items AS item
                JOIN page_index_states AS state
                    ON state.page_type = 'Item' AND state.entity_identifier = item.identifier AND state.state <> 'Hidden'
                JOIN marketplace_listing_summaries AS buy ON buy.variant_identifier = item.default_variant_identifier
                JOIN marketplaces AS buy_market ON buy_market.identifier = buy.marketplace_identifier AND buy_market.is_displayed
                JOIN marketplace_listing_summaries AS sell
                    ON sell.variant_identifier = buy.variant_identifier AND sell.marketplace_identifier <> buy.marketplace_identifier
                JOIN marketplaces AS sell_market ON sell_market.identifier = sell.marketplace_identifier AND sell_market.is_displayed
                LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = buy.variant_identifier
                WHERE item.game_identifier = {gameIdentifier}
                    AND buy.lowest_price > 0 AND ({minimumQuantity} = 0 OR buy.quantity >= {minimumQuantity})
                    AND buy.last_seen_at_utc >= {oldest} AND sell.last_seen_at_utc >= {oldest}
                    AND (buy.reported_at_utc IS NULL OR buy.reported_at_utc >= {oldestReport})
                    AND (sell.reported_at_utc IS NULL OR sell.reported_at_utc >= {oldestReport})
            )
            SELECT pair.variant_identifier AS VariantIdentifier, pair.item_name AS ItemName, pair.page_path AS PagePath,
                pair.buy_connector_name AS BuyConnectorName, pair.buy_market_name AS BuyMarketName, pair.buy_price AS BuyPrice,
                pair.sell_connector_name AS SellConnectorName, pair.sell_market_name AS SellMarketName, pair.sell_price AS SellPrice,
                ROUND(pair.sell_price * {share} - pair.buy_price, 4) AS Profit, pair.reference_price AS ReferencePrice
            FROM pair
            WHERE pair.sell_price * {share} > pair.buy_price
                AND ({rules.MaximumPriceRatio} = 0
                    OR (pair.buy_price * {rules.MaximumPriceRatio} >= pair.reference_price AND pair.sell_price <= pair.reference_price * {rules.MaximumPriceRatio}))
                AND ({rules.MinimumTradedDays} = 0
                    OR (SELECT COUNT(DISTINCT daily.price_date) FROM source_price_daily AS daily
                        WHERE daily.variant_identifier = pair.variant_identifier AND daily.price_date >= {firstTradeDate}) >= {rules.MinimumTradedDays})
            ORDER BY Profit DESC, pair.variant_identifier
            LIMIT {count * RowsPerItem}
            """).ToListAsync(cancellationToken);
        return rows.DistinctBy(row => row.VariantIdentifier).Take(count).ToList();
    }
}
