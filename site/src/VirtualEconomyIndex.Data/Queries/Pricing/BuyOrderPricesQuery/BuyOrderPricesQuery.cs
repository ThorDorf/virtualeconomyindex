using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Reads the prices in one statement. The key names the game only: every caller of a game asks for the same configured items.</summary>
internal sealed class BuyOrderPricesQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IBuyOrderPricesQuery
{
    private const string CacheKeyPrefix = "BuyOrderPrices";
    private const string GameCacheKeyPrefix = "BuyOrderPricesGame";

    public async Task<IReadOnlyList<BuyOrderPriceReadModel>> GetAsync(string gameSlug, IReadOnlyCollection<string> itemNames, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(itemNames);

        // The tags of the prices need the identifier of the game.
        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new GameKey(candidate.Identifier))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        if (game is null)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, itemNames, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<BuyOrderPriceReadModel>?> ReadAsync(short gameIdentifier, IReadOnlyCollection<string> itemNames, CancellationToken cancellationToken) =>
        await (
            from item in context.Set<Item>().AsNoTracking()
            join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
            join listing in context.Set<MarketplaceListingSummary>().AsNoTracking()
                on referencePrice.VariantIdentifier equals listing.VariantIdentifier
            join page in context.Set<PageIndexState>().AsNoTracking()
                on item.Identifier equals page.EntityIdentifier
            where item.GameIdentifier == gameIdentifier
                && itemNames.Contains(item.Name)
                && referencePrice.Price != null
                && listing.HighestBuyOrderPrice != null
                && listing.LowestPrice > listing.HighestBuyOrderPrice
                && page.PageType == PageType.Item
                && page.State != IndexState.Hidden
            select new BuyOrderPriceReadModel(item.Name, page.UrlPath, listing.LowestPrice!.Value, listing.HighestBuyOrderPrice!.Value))
            .ToListAsync(cancellationToken);

    private sealed record GameKey(short Identifier);
}
